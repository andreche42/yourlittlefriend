using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using YourLittleFriend;
namespace H;

static partial class Program
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static string outDir, shots;
    static readonly List<object> results = new();
    static readonly ConcurrentQueue<string> swallowed = new();
    static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "yourlittlefriend");

    [STAThread]
    static int Main(string[] a)
    {
        if (a[0] == "helper") return Helpers.Run(a[1..]);
        outDir = Path.GetFullPath(a[1]); shots = Path.Combine(outDir, "shots"); Directory.CreateDirectory(shots);
        Environment.CurrentDirectory = outDir;
        AppDomain.CurrentDomain.FirstChanceException += (_, e) => { var m = e.Exception.Message.Split('\n')[0]; swallowed.Enqueue(e.Exception.GetType().Name + ": " + (m.Length > 160 ? m[..160] : m)); };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { File.AppendAllText("crash.txt", e.ExceptionObject + "\n"); };
        if (a[0] == "seed") { Seed(); return 0; }
        if (a[0] == "schermo") { File.WriteAllText("schermo.txt", Display.Set(1920, 1080, int.Parse(a[2]))); return 0; }
        mode = a[0];
        var app = new App();
        new Thread(() => Watch(app)) { IsBackground = true }.Start();
        app.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        app.DispatcherUnhandledException += (_, e) => { File.AppendAllText("crash.txt", "UI " + e.Exception + "\n"); e.Handled = true; };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
        app.Dispatcher.InvokeAsync(async () =>
        {
            try { await (a[0] switch { "all" => Tests(), "read" => ReadBack(a[2]), "ollama" => OllamaTests(), "geo" => GeoTest(), "salva" => Salva(), "scala" => Scala(), "voceit" => VoceIt(), "batteria" => Batteria(), "energia" => Energia(), _ => Task.CompletedTask }); }
            catch (Exception ex) { File.AppendAllText("crash.txt", "TESTS " + ex + "\n"); }
            Flush();
            Environment.Exit(0);
        });
        Dispatcher.Run();
        return 0;
    }

    static void Seed()
    {
        Directory.CreateDirectory(Data);
        File.WriteAllText(Path.Combine(Data, "settings.json"), """
        {"Name":"Prova è","City":"Roma","Lat":41.89193,"Lon":12.51133,"Language":"it","LastVersion":"3.2.0","Onboarded":true,"CountMe":false,"Theme":"dark","AutoUpdate":false,"ApiKey":"segreta","CampoSconosciuto":1}
        """);
    }

    static object Call(object o, string m, params object[] args)
    {
        var t = o as Type ?? o.GetType();
        var mi = t.GetMethods(All).First(x => x.Name == m && x.GetParameters().Length == args.Length);
        try { return mi.Invoke(o is Type ? null : o, args); } catch (TargetInvocationException e) { throw e.InnerException; }
    }
    static T Get<T>(object o, string f) { var t = o as Type ?? o.GetType(); return (T)(t.GetField(f, All)?.GetValue(o is Type ? null : o) ?? t.GetProperty(f, All)?.GetValue(o is Type ? null : o)); }

    static async Task T(string name, Func<Task<string>> f, int sec = 45)
    {
        swallowed.Clear(); current = name; since = Environment.TickCount64;
        var sw = Stopwatch.StartNew();
        string r; bool ok = true;
        try { var t = f(); if (await Task.WhenAny(t, Task.Delay(sec * 1000)) != t) { ok = false; r = "TIMEOUT"; } else r = await t; }
        catch (Exception ex) { ok = false; r = ex.GetType().Name + ": " + ex.Message; }
        results.Add(new { name, ok, result = r, ms = sw.ElapsedMilliseconds, swallowed = swallowed.GroupBy(x => x).Select(g => g.Key + (g.Count() > 1 ? " x" + g.Count() : "")).ToArray() });
        current = null; Flush();
        File.AppendAllText("progress.txt", $"{name} ok={ok} {sw.ElapsedMilliseconds}ms {r}\n");
    }
    static string mode; static volatile string current; static long since;
    static void Flush() => File.WriteAllText(mode + ".json", JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    // una finestra di domanda rimasta aperta fermerebbe tutto: dopo 75 secondi si scrive cosa c'era e si chiude
    static void Watch(Application app)
    {
        while (true)
        {
            Thread.Sleep(1000); if (current == null || Environment.TickCount64 - since < 75000) continue; since = Environment.TickCount64; var c = current;
            app.Dispatcher.BeginInvoke(() =>
            {
                foreach (Window x in app.Windows.Cast<Window>().ToArray()) { if (x is MainWindow || !x.IsVisible) continue; File.AppendAllText("bloccate.txt", $"{c}: {x.GetType().Name} {x.Title} | {Texts(x)[..Math.Min(300, Texts(x).Length)]}\n"); }
                Desk("bloccata-" + c); App.Quitting.ToString(); foreach (Window x in app.Windows.Cast<Window>().ToArray()) if (x is not MainWindow && x.IsVisible) try { if (x is SettingsWindow z) z.DialogResult = false; else x.Close(); } catch { }
            });
        }
    }
    static Task T(string name, Func<string> f) => T(name, () => Task.FromResult(f()));
    static Task Wait(int ms) => Task.Delay(ms);
    static async Task<bool> Until(Func<bool> f, int ms) { var s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < ms) { if (f()) return true; await Task.Delay(100); } return f(); }

    static void Shot(FrameworkElement e, string name)
    {
        e.UpdateLayout();
        int w = (int)Math.Ceiling(e.ActualWidth), h = (int)Math.Ceiling(e.ActualHeight);
        if (w < 1 || h < 1) return;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(60, 60, 60)), null, new Rect(0, 0, w, h)); dc.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, w, h)); }
        var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(dv);
        using var s = File.Create(Path.Combine(shots, name + ".png"));
        new PngBitmapEncoder { Frames = { BitmapFrame.Create(b) } }.Save(s);
    }
    static void Desk(string name)
    {
        using var b = new System.Drawing.Bitmap(Display.GetSystemMetrics(0), Display.GetSystemMetrics(1));
        using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(0, 0, 0, 0, b.Size);
        b.Save(Path.Combine(shots, "desk-" + name + ".png"));
    }
    static Process Helper(string kind, string arg) => Process.Start(new ProcessStartInfo(Environment.ProcessPath) { ArgumentList = { "helper", kind, arg }, UseShellExecute = false });
    static string Texts(DependencyObject d)
    {
        if (d is TextBlock t) return t.Text + " ";
        var s = ""; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) s += Texts(VisualTreeHelper.GetChild(d, i)); return s;
    }
    static Point Mid(FrameworkElement e) => e.PointToScreen(new Point(e.ActualWidth / 2, e.ActualHeight / 2));
    static async Task Click(FrameworkElement e, int n = 1) { var p = Mid(e); Win.SetCursorPos((int)p.X, (int)p.Y); Win.Jog(); await Wait(120); for (int i = 0; i < n; i++) { Win.Down(); await Wait(30); Win.Up(); await Wait(40); } await Wait(150); }
    static void Press(FrameworkElement e) => e.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, e));
    static async Task Open(MainWindow w) { w.Activate(); Call(w, "SetOpen", true); await Wait(900); }

    static string Fmt(DateTime d) => d.ToString("s");
    static async Task Tests()
    {
        var st = Settings.Current;
        await T("ambiente", () => $"{RuntimeInformation.FrameworkDescription} schermo {SystemParameters.PrimaryScreenWidth}x{SystemParameters.PrimaryScreenHeight} tier {RenderCapability.Tier >> 16}");
        await T("impostazioni.lette", () => $"{st.Name}|{st.City}|{st.Lat}|{st.Onboarded}|{st.CountMe}|{st.ApiKey}");
        await T("impostazioni.salvate", () => { st.Save(); return File.ReadAllText(Path.Combine(Data, "settings.json")); });
        await T("calcolatrice", () =>
        {
            var o = "";
            foreach (var e in "1+2*3|(2+3)^2|2^-1|√(16)|√2|5!|20!|171!|10%|200+10%|sin(30)|cos(60)|tan(45)|tan(90)|ln(e)|log(1000)|π*2|1/3|0,1+0,2|1.5e3|1/0|ans+1|--3|2(3+4)|7÷2|7×2−1|abc|(|1e400|0.1*3|123456789*987654321|1/7*7".Split('|'))
                foreach (var deg in new[] { true, false })
                    try { o += $"{e}={Calc.Format(Calc.Eval(e, 41, deg))}; "; } catch (Exception x) { o += $"{e}!{x.GetType().Name}; "; }
            return o;
        });
        await T("promemoria.ore", () =>
        {
            var o = ""; var now = DateTime.Now;
            foreach (var s in new[] { "chiamare mamma alle 18", "alle 18:30", "domani alle 9", "per le 7.15", "ore 23", "23:59", "at 8", "at 8:30 pm", "tomorrow at 9", "at 12 am", "niente" })
                o += s + "=>" + (Reminders.ParseWhen(s, out var d) ? $"{(d > now)} {d:HH:mm}" : "no") + "; ";
            foreach (var s in new[] { "fra 20 minuti", "tra 2 ore", "fra mezz'ora", "fra mezz’ora", "tra un'ora", "in 20 minutes", "in 2 hours", "in half an hour", "in an hour" })
                o += s + "=>" + (Reminders.ParseWhen(s, out var d) ? Math.Round((d - now).TotalMinutes) + "m" : "no") + "; ";
            return o + Reminders.When(new DateTime(2030, 3, 5, 9, 7, 0));
        });
        await T("versioni.e.note", async () =>
        {
            var notes = await Update.Notes("3.2.0");
            var it = Update.Pick(notes, false); var en = Update.Pick(notes, true);
            return $"{Update.IsNewer("3.3.0", "3.2.0")}{Update.IsNewer("3.2.0", "3.2.0")}{Update.IsNewer("3.2.0", "3.2.0-beta")}{Update.IsNewer("v10.0", "9.9.9")} it={it.Length}:{it[..Math.Min(60, it.Length)]} en={en.Length}:{en[..Math.Min(60, en.Length)]}".Replace("\n", " / ");
        });
        await T("aggiornamento.scarica", async () =>
        {
            const string b = "https://github.com/andreche42/yourlittlefriend/releases/download/3.2.0/YourLittleFriend-setup-3.2.0.exe";
            double last = 0; var f = await Update.Download(new Update.Info("3.2.0", "", b, b + ".sha256"), (t, _) => last = t);
            var r = $"{Path.GetFileName(f)} {new FileInfo(f).Length} {last}"; File.Delete(f); return r;
        });
        await T("meteo.citta", async () => (await Geo.Find("Milano"))?.ToString() + (await Geo.Find("xqzzwq"))?.ToString());
        await T("web.cerca", async () => { var r = await Web.Search("Colosseo Roma"); return (r.Contains("http") ? "risultati " : "VUOTO ") + Regex.Matches(r, @"^\d\.", RegexOptions.Multiline).Count; });
        await T("wikipedia", async () => { var p = await Wiki.Lookup("Colosseo"); return $"{p.Title}|{p.Description}|{p.Summary.Length}|{p.Rest.Length}|foto {p.Photo?.PixelWidth}x{p.Photo?.PixelHeight}|galleria {p.Gallery.Count}|{p.Url}"; });
        await T("avvio.automatico", () => { Startup.Set(true); var on = Startup.Enabled; Startup.Repair(); Startup.Set(false); return $"{on} {Startup.Enabled}"; });
        await T("screenshot", () =>
        {
            var p = YourLittleFriend.Screen.Shoot(); using var b = new System.Drawing.Bitmap(p); var c = new HashSet<int>(); for (int x = 0; x < b.Width; x += 9) for (int y = 0; y < b.Height; y += 9) c.Add(b.GetPixel(x, y).ToArgb());
            return $"{b.Width}x{b.Height} vario={c.Count > 1}";
        });
        await T("sensori", async () =>
        {
            var r = await Task.Run(SystemWatch.Next); await Task.Run(SystemWatch.Next); var w = typeof(SystemWatch);
            return $"libreria spenta={Get<bool>(w, "noSensors")} acpi spento={Get<bool>(w, "acpiOff")} cpu={Get<object>(w, "pc") != null} hw={string.Join(",", Get<LibreHardwareMonitor.Hardware.Computer>(w, "pc")?.Hardware.Select(h => h.HardwareType + ":" + h.Sensors.Length) ?? new string[0])} carico letto={Convert.ToDouble(Call(w, "ReadLoad")) >= 0}";
        });
        await T("app.e.cartelle", async () =>
        {
            var o = $"{Call(typeof(Actions), "FindApp", "blocco note")} {Path.GetFileName((string)Call(typeof(Actions), "FindApp", "msedge") ?? "-")} {Call(typeof(Actions), "FindApp", "nonesiste123") ?? "null"} {Path.GetFileName(Recent.Resolve("documenti"))} {Recent.Resolve("%windir%")}";
            foreach (var p in Process.GetProcessesByName("notepad")) p.Kill();
            var say = await Actions.Make("open_app", JsonNode.Parse("""{"name":"blocco note"}""")).Run();
            var up = await Until(() => Process.GetProcessesByName("notepad").Length > 0, 8000);
            await Wait(800); foreach (var p in Process.GetProcessesByName("notepad")) try { p.Kill(); } catch { }
            return o + $" | {say} aperto={up}";
        });
        await T("strumenti.piani", () =>
        {
            var o = "";
            foreach (var (n, j) in new[] { ("set_volume", "{\"level\":150}"), ("change_volume", "{\"delta\":-10}"), ("toggle_mute", "{}"), ("media_control", "{\"action\":\"next\"}"), ("play_on_spotify", "{\"query\":\"x\"}"), ("search_web", "{\"query\":\"a b&c\"}"), ("pc_power", "{\"action\":\"lock\"}"), ("pc_power", "{\"action\":\"sleep\"}"), ("pc_power", "{\"action\":\"hibernate\"}"), ("pc_power", "{\"action\":\"shutdown\"}"), ("system_switch", "{\"action\":\"wifi_off\"}"), ("system_switch", "{\"action\":\"bluetooth\"}"), ("list_reminders", "{}"), ("forget_reminder", "{\"all\":true}"), ("boh", "{}") })
            { var p = Actions.Make(n, JsonNode.Parse(j)); o += p == null ? n + "=null; " : $"{p.Title}/{p.Sensitive}/{string.Join("+", p.Steps)}; "; }
            return o;
        });
        await T("wifi.stato", async () => (await Actions.Make("system_switch", JsonNode.Parse("{\"action\":\"wifi_status\"}")).Run()).Split('\n')[0].Trim());

        // ---- finti server: ia online, traduttore, contatore ----
        Fake.Start();
        await T("ia.online", async () =>
        {
            st.ApiProvider = "custom"; st.ApiBase = "http://localhost:9911/v1"; st.ApiKey = "chiave"; st.ApiModel = "alfa";
            var o = string.Join(",", await Llm.ApiModels()) + "|" + await Llm.Test();
            st.ApiKey = "sbagliata"; try { await Llm.Test(); } catch (Exception ex) { o += "|" + ex.Message.Replace("\n", "/"); }
            st.ApiKey = "chiave"; st.ApiBase = "http://localhost:9912/v1"; try { await Llm.Test(); } catch (Exception ex) { o += "|" + ex.Message; }
            st.ApiBase = "http://localhost:9911/v1"; return o;
        });
        await T("traduttore", async () =>
        {
            st.LibreUrl = "localhost:9911".Insert(0, "http://"); var r = await Translator.Translate("ciao è\nqui", "auto", "en"); var o = r.ToString();
            st.DeepLKey = "finta:fx"; st.LibreUrl = ""; try { await Translator.Translate("ciao", "it", "en"); } catch (Exception ex) { o += "|" + ex.Message; }
            st.DeepLKey = ""; st.LibreUrl = "http://localhost:9911"; return o;
        });
        await T("contatore", async () =>
        {
            Fake.Log.Clear(); st.CountMe = true; Count.Sync(); await Until(() => st.Counted, 5000); var o = $"{st.Counted} {st.CountId.Length}";
            st.CountMe = false; Count.Sync(); await Until(() => st.CountId == "", 5000); return o + $" -> {st.Counted} {st.CountId.Length} | " + string.Join(" ; ", Fake.Log);
        });

        // ---- finestra ----
        Theme.Apply();
        MainWindow w = null;
        await T("finestra.avvio", async () => { w = new MainWindow(); Application.Current.MainWindow = w; w.Show(); await Wait(1500); Desk("chiuso"); return $"{w.Left},{w.Top} {w.Width}x{w.Height}"; });
        await T("finestra.mouse.apre", async () =>
        {
            Win.Move(new(300, 300), new(SystemParameters.PrimaryScreenWidth / 2, 12), 12, 15); var o = await Until(() => Get<bool>(w, "isOpen"), 3000); await Wait(1200); Desk("aperto");
            Win.Move(new(512, 12), new(100, 700), 10, 10); return $"aperto={o} richiuso={await Until(() => !Get<bool>(w, "isOpen"), 5000)}";
        });
        await T("meteo.home", async () => { await (Task)Call(w, "LoadWeather"); return $"{w.WeatherBox.Visibility} gradi={Regex.IsMatch(w.WTemp.Text, @"^-?\d+°$")} dettaglio={Regex.Replace(w.WDetail.Text, @"-?\d+", "N")} suggerimento={Regex.Replace((string)w.WeatherBox.ToolTip, @"-?\d+", "N")}"; });
        await Open(w); Win.SetCursorPos((int)Mid(w.Root).X, (int)Mid(w.Root).Y); Win.Jog();
        await T("schede", async () => { for (int i = 0; i < 7; i++) { Call(w, "ShowTab", i); await Wait(700); Shot(w.Root, "scheda-" + i); } return "7"; });
        await T("calcolatrice.tasti.veri", async () =>
        {
            Call(w, "ShowTab", 4); await Wait(800); await Click(w.CalcBox.Input);
            foreach (var k in "12") Win.Key((byte)k); Win.Key(0x6B); foreach (var k in "30") Win.Key((byte)k); await Wait(300); var pre = w.CalcBox.Result.Text; Win.Key(13); await Wait(400);
            var h = File.Exists(Path.Combine(Data, "calc.json")) ? File.ReadAllText(Path.Combine(Data, "calc.json")) : "-"; Shot(w.Root, "calc-fatto"); return $"{pre} -> {w.CalcBox.Result.Text} {h}";
        });
        await T("wikipedia.pannello", async () => { Call(w, "ShowTab", 6); await Wait(300); w.WikiBox.Input.Text = "Colosseo"; await (Task)Call(w.WikiBox, "Search"); await Wait(900); Shot(w.Root, "wiki"); return $"{w.WikiBox.Article.Visibility} {w.WikiBox.Title.Text} {w.WikiBox.Gallery.Children.Count}"; });
        await T("traduttore.pannello", async () =>
        {
            Call(w, "ShowTab", 5); await Wait(300); w.TranslateBox.Input.Text = "ciao mondo"; Press(w.TranslateBox.BGo); await Until(() => w.TranslateBox.Info.Text != "", 5000); await Wait(700); Shot(w.Root, "traduttore");
            Press(w.TranslateBox.BCopy); await Wait(500); return $"{w.TranslateBox.Info.Text} | copiato: {Clipboard.GetText()}";
        });
        await T("chat.con.promemoria", async () =>
        {
            Fake.Log.Clear(); Call(w, "ShowTab", 1); await Wait(300); await Click(w.ChatIn); w.ChatIn.Text = "ricordami fra 45 minuti di chiamare mamma"; Win.Key(13);
            await Until(() => Fake.Log.Count >= 2 && Get<int>(w, "busy") == 0, 10000); await Wait(900); Shot(w.Root, "chat");
            return $"{Texts(w.ChatOut)} | promemoria={Reminders.All.Count}:{Reminders.All.FirstOrDefault()?.Text} | {string.Join(" ; ", Fake.Log)}";
        });
        await T("chiedi.su.immagine", async () =>
        {
            Fake.Log.Clear(); Call(w, "SetFile", Path.GetFullPath("cover.png")); await Wait(700); w.FileIn.Text = "cos'è?"; await Click(w.FileIn); Win.Key(13); await Until(() => Fake.Log.Count >= 1 && Get<int>(w, "busy") == 0, 8000); await Wait(700); Shot(w.Root, "file");
            return Texts(w.Bubble) + "|" + string.Join(";", Fake.Log);
        });

        // ---- appunti e portafile ----
        List<HolderItem> Items() => Get<List<HolderItem>>(w.Holder, "items");
        async Task Ps(string s) { using var p = Process.Start(new ProcessStartInfo("powershell", "-NoProfile -STA -Command \"Add-Type -A System.Windows.Forms,System.Drawing; " + s + "\"") { UseShellExecute = false, CreateNoWindow = true }); await p.WaitForExitAsync(); await Wait(700); }
        Call(w, "ShowTab", 3);
        await T("appunti.testo.da.altra.app", async () => { await Ps("[Windows.Forms.Clipboard]::SetDataObject('testo dà fuori', $true, 10, 100)"); return $"{Items().Count(i => i.Value == "testo dà fuori")}"; });
        await T("appunti.immagine.da.altra.app", async () =>
        {
            int n = Items().Count; await Ps("$b=New-Object Drawing.Bitmap 40,30; [Drawing.Graphics]::FromImage($b).Clear([Drawing.Color]::Red); $d=New-Object Windows.Forms.DataObject; $d.SetImage($b); [Windows.Forms.Clipboard]::SetDataObject($d, $true, 10, 100)");
            var i = Items().FirstOrDefault(); using var b = i?.Kind == "file" ? new System.Drawing.Bitmap(i.Value) : null; return $"+{Items().Count - n} {b?.Width}x{b?.Height} {b?.GetPixel(5, 5)}";
        });
        foreach (var fmt in new[] { "Clipboard Viewer Ignore", "ExcludeClipboardContentFromMonitorProcessing" })
            await T("appunti.password.escluse." + fmt.Split(' ')[0], async () => { var tx = "segreto " + fmt; await Ps($"$d=New-Object Windows.Forms.DataObject; $d.SetText('{tx}'); $m=New-Object IO.MemoryStream(,[byte[]](1,0,0,0)); $d.SetData('{fmt}',$m); [Windows.Forms.Clipboard]::SetDataObject($d, $true, 10, 100)"); return $"negli appunti={Clipboard.GetText() == tx} nel portafile={Items().Any(i => i.Value == tx)}"; });
        await T("appunti.file.copiati", async () => { int n = Items().Count; await Ps("$c=New-Object Collections.Specialized.StringCollection; [void]$c.Add('C:\\Windows\\win.ini'); [Windows.Forms.Clipboard]::SetFileDropList($c)"); return $"+{Items().Count - n}"; });
        await T("appunti.portafile.spento", async () => { st.HolderOn = false; int n = Items().Count; await Ps("[Windows.Forms.Clipboard]::SetDataObject('a portafile spento', $true, 10, 100)"); st.HolderOn = true; return $"+{Items().Count - n}"; });
        await T("portafile.doppio.clic.copia", async () => { Call(w.Holder, "AddText", "da ricopiare"); await Wait(400); await Open(w); Call(w, "ShowTab", 3); await Wait(700); await Click((FrameworkElement)w.Holder.Items.Children[0], 2); await Wait(500); return Clipboard.GetText(); });
        async Task<string> DragIn(string kind, string arg)
        {
            Call(w, "SetOpen", false); Win.SetCursorPos(180, 600); await Wait(1200); var n = Items().Count; File.Delete("drag.txt");
            using var p = Helper(kind, arg); await Wait(4000);
            await Task.Run(() => { Win.SetCursorPos(180, 600); Win.Jog(); Thread.Sleep(200); Win.Down(); Thread.Sleep(150); Win.Move(new(180, 600), new(512, 200), 15, 25); Win.Move(new(512, 200), new(512, 15), 15, 25); Thread.Sleep(1200); Win.Move(new(512, 15), new(512, 90), 8, 40); Thread.Sleep(500); });
            Desk("trascina-" + kind); Win.Up(); await Until(() => File.Exists("drag.txt"), 4000); await Wait(500);
            var i = Items().FirstOrDefault(); try { p.Kill(); } catch { }
            return $"+{Items().Count - n} {i?.Kind} {i?.Value} esito={(File.Exists("drag.txt") ? File.ReadAllText("drag.txt") : "-")}";
        }
        await T("trascina.file.dentro", () => DragIn("dragfile", @"C:\Windows\win.ini"));
        await T("trascina.testo.dentro", () => DragIn("dragtext", "testo trascinato è"));
        async Task<string> DragOut(Func<HolderItem, bool> which)
        {
            var got = Path.GetFullPath("dropped.txt"); File.Delete(got); using var p = Helper("drop", got); await Wait(4000);
            await Open(w); Call(w, "ShowTab", 3); await Wait(800); int ix = Items().FindIndex(i => which(i)); var tile = (FrameworkElement)w.Holder.Items.Children[ix]; tile.BringIntoView(); await Wait(400); var m = Mid(tile);
            await Task.Run(() => { Win.SetCursorPos((int)m.X, (int)m.Y); Win.Jog(); Thread.Sleep(250); Win.Down(); Thread.Sleep(150); Win.Move(m, new(180, 600), 30, 25); Thread.Sleep(400); Win.Up(); });
            await Until(() => File.Exists(got), 4000); try { p.Kill(); } catch { }
            return File.Exists(got) ? File.ReadAllText(got) : "NIENTE";
        }
        await T("trascina.file.fuori", () => DragOut(i => i.Value.EndsWith("win.ini")));
        await T("trascina.testo.fuori", () => DragOut(i => i.Value == "testo trascinato è"));
        await T("portafile.disegno", async () => { await Open(w); Call(w, "ShowTab", 3); await Wait(800); Shot(w.Root, "portafile"); return $"{w.Holder.Items.Children.Count}"; });

        // ---- musica (sessione multimediale di windows) ----
        await T("musica", async () =>
        {
            File.Delete("media.txt"); using var p = Helper("media", Path.GetFullPath("media.txt"));
            var on = await Until(() => w.SongText.Text.Contains("Canzone di prova") && Get<bool>(w, "musicUp"), 20000);
            await Open(w); Call(w, "ShowTab", 0); await Wait(900); Shot(w.Root, "musica");
            var o = $"{on} {w.SongText.Text} copertina={Get<BitmapSource>(w, "cover")?.PixelWidth} balla={Get<bool>(w, "playing")}";
            foreach (var b in new[] { w.BPlay, w.BNext, w.BPrev }) { Press(b); await Wait(1200); }
            o += " tasti=" + (File.Exists("media.txt") ? File.ReadAllText("media.txt") : "-") + $" dopo pausa balla={Get<bool>(w, "playing")}";
            try { p.Kill(); } catch { }
            return o + $" finita={await Until(() => !Get<bool>(w, "musicUp"), 12000)}";
        }, 70);

        // ---- audio (serve una scheda, qui virtuale) ----
        await T("audio.volume", async () =>
        {
            var o = await Actions.Make("set_volume", JsonNode.Parse("{\"level\":40}")).Run() + "; " + await Actions.Make("change_volume", JsonNode.Parse("{\"delta\":15}")).Run() + "; ";
            return o + await Actions.Make("toggle_mute", null).Run() + "; " + await Actions.Make("toggle_mute", null).Run();
        });
        await T("audio.battito", async () =>
        {
            const int R = 44100; var pcm = new MemoryStream(); var bw = new BinaryWriter(pcm); int n = R * 12;
            bw.Write("RIFF"u8); bw.Write(36 + n * 2); bw.Write("WAVEfmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(R); bw.Write(R * 2); bw.Write((short)2); bw.Write((short)16); bw.Write("data"u8); bw.Write(n * 2);
            for (int i = 0; i < n; i++) { double t = i / (double)R % .5; bw.Write((short)(t < .08 ? 26000 * Math.Sin(2 * Math.PI * 110 * t) * Math.Exp(-t * 20) : 0)); }
            await Actions.Make("set_volume", JsonNode.Parse("{\"level\":100}")).Run();
            using var beat = new Beat(); int beats = 0; double bpm = 0; beat.OnBeat += b => { beats++; bpm = b; }; var ok = beat.Start(); pcm.Position = 0; using var sp = new System.Media.SoundPlayer(pcm); sp.Play(); await Wait(9000); sp.Stop();
            return $"ascolta={ok} battiti={(beats > 5 ? "sì" : beats)} bpm={(Math.Abs(bpm - 120) < 6 ? "circa 120" : bpm.ToString("0"))}";
        });
        await T("audio.suonerie", async () => { var o = ""; var al = new Alarm(); foreach (var t in Alarm.Tunes) { al.Start(t.Id); await Wait(250); o += $"{t.Id}:{al.Ringing}:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData((byte[])Call(typeof(Alarm), "Wav", t)))[..10]} "; } al.Stop(); return o + al.Ringing; });
        await T("voce", async () =>
        {
            var rec = System.Speech.Recognition.SpeechRecognitionEngine.InstalledRecognizers().Select(r => r.Culture.Name).ToArray(); var o = $"riconoscitori=[{string.Join(",", rec)}] ";
            st.Language = "en"; string heard = ""; var ok = Voice.Start(t => heard += t + " "); o += $"parte={ok} errore={Voice.Error} ";
            if (ok) { using var sy = new System.Speech.Synthesis.SpeechSynthesizer(); await Task.Run(() => sy.Speak("please open the window and close the door")); await Wait(3500); }
            Voice.Stop(); st.Language = "it"; return o + $"sentito=[{heard.Trim()}] ascolta ancora={Voice.Listening}";
        });

        // ---- promemoria che suona, notifiche ----
        await T("promemoria.suona", async () =>
        {
            Call(w, "SetOpen", false); Win.SetCursorPos(100, 700); await Wait(1500);
            Reminders.Add("prova suoneria", DateTime.Now.AddSeconds(-1)); Reminders.Tick(); await Wait(900); var ring = Get<Alarm>(w, "alarm").Ringing; var bell = Get<Viewbox>(w, "bell") != null; Desk("campanellina");
            await Open(w); return $"suona={ring} campanellina={bell} dopo apertura suona={Get<Alarm>(w, "alarm").Ringing} chat={Texts(w.ChatOut)} da leggere={Reminders.Rung.Count}";
        });
        await T("notifica.windows", async () =>
        {
            bool ok = Toast.Show("🏆 Trofeo", "Titolo è", "testo", Trophies.BadgeFile(Trophies.All[0]), () => { }); await Wait(1500); Desk("notifica");
            var h = Windows.UI.Notifications.ToastNotificationManager.History.GetHistory("andreche42.YourLittleFriend"); return $"presa={ok} nel centro notifiche={h.Count > 0} testo={(h.Count > 0 ? h.Last().Content.GetXml().Contains("Titolo è") : false)} icona={new FileInfo(Path.Combine(Data, "toast", "app.png")).Length}";
        });

        // ---- lente ----
        await T("lente", async () =>
        {
            Call(w, "SetOpen", false); await Wait(800); Win.SetCursorPos(500, 420); Call(w, "ToggleLens"); await Wait(1200);
            var l = Get<Window>(w, "lens"); Win.Wheel(120); await Wait(300); await Task.Run(() => { Win.Down(); Win.Move(new(500, 420), new(600, 420), 10, 20); Win.Up(); }); await Wait(300);
            var o = $"fotogramma={Get<bool>(l, "hasFrame")} zoom={Get<double>(l, "zoom"):0.###} scatto fisso={Get<bool>(l, "useSnap")}"; Shot((FrameworkElement)l.Content, "lente"); Call(w, "ToggleLens"); await Wait(400); return o + $" chiusa={Get<Window>(w, "lens") == null}";
        });

        // ---- bolla: trascinata, ingrandita ----
        await T("bolla", async () =>
        {
            st.Style = "bubble"; Theme.Apply(); Call(w, "ApplyStyle"); await Wait(900); Desk("bolla"); var c = Mid(w.MiniMascot);
            await Task.Run(() => { Win.SetCursorPos((int)c.X, (int)c.Y); Win.Jog(); Thread.Sleep(200); Win.Down(); Thread.Sleep(100); Win.Move(c, new(c.X - 300, c.Y + 150), 20, 15); Win.Up(); }); await Wait(700);
            var o = $"spostata {st.BubbleX - (c.X):0} {st.BubbleY - (c.Y):0} "; await Wait(700); await Click(w.MiniMascot); var op = await Until(() => Get<bool>(w, "isOpen"), 3000); await Wait(900); Desk("bolla-aperta"); o += $"clic apre={op}";
            st.Style = "notch"; st.BubbleX = st.BubbleY = null; Theme.Apply(); Call(w, "ApplyStyle"); await Wait(500); return o;
        });

        // ---- tutte le finestre ----
        await T("impostazioni.pagine", async () =>
        {
            var s = new SettingsWindow(); s.Show(); await Wait(600); for (int i = 0; i < s.Pages.Children.Count; i++) { s.Nav.SelectedIndex = i; await Wait(350); Shot((FrameworkElement)s.Content, "imp-" + i); }
            var o = $"{s.Pages.Children.Count} modificate={Get<bool>(s, "Edited")}"; s.NameIn.Text = "Altro"; o += $"->{Get<bool>(s, "Edited")}"; s.NameIn.Text = st.Name; s.Close(); return o;
        });
        await T("impostazioni.salva", async () =>
        {
            var s = new SettingsWindow(); _ = Application.Current.Dispatcher.BeginInvoke(async () => { await Wait(600); s.CityIn.Text = "Torino"; s.FWiki.IsChecked = false; s.BubbleSl.Value = 100; s.LensZoomSl.Value = 3.5; Press(s.BSave); await Wait(12000); if (s.IsVisible) { File.AppendAllText("bloccate.txt", $"salva: attivo={s.BSave.IsEnabled} città=[{s.CityStatus.Text}]\n"); s.DialogResult = false; } });
            var r = s.ShowDialog(); var j = JsonNode.Parse(File.ReadAllText(Path.Combine(Data, "settings.json"))); st.WikiOn = true; await Wait(1); return $"{r} {j["City"]} {j["Lat"]} {j["WikiOn"]} {j["BubbleSize"]} {j["LensZoom"]}";
        });
        await T("temi", async () => { var o = ""; await Open(w); Call(w, "ShowTab", 0); foreach (var p in Theme.Presets) { st.Theme = p.Id; Theme.Apply(); await Wait(250); Shot(w.Root, "tema-" + p.Id); o += p.Id + " "; } st.Theme = "dark"; Theme.Apply(); return o; });
        await T("mascotte", async () =>
        {
            var m = w.BigMascot; foreach (WeatherMood x in Enum.GetValues<WeatherMood>()) { m.Weather = x; await Wait(200); }
            foreach (var x in Enum.GetValues<MascotMode>()) { m.Mode = x; await Wait(300); }
            foreach (var g in Trophies.All.Where(t => t.Gear != "").Select(t => t.Gear)) { st.Gear = g; m.RefreshLook(); await Wait(200); Shot(m, "omino-" + g); }
            st.Gear = ""; m.RefreshLook(); m.Cheer(); m.Cool(); m.Celebrate(); m.Party(); m.Wave(); m.Poke(); m.Hungry(1); await Wait(200); m.Chew(); m.React(MascotReaction.Hot); m.React(MascotReaction.Battery); m.Windy = true; m.Alert = true; await Wait(1200); m.Windy = m.Alert = false; return "ok";
        });
        await T("altre.finestre", async () =>
        {
            foreach (var t in Trophies.All.Take(6)) Trophies.Add(t.Id, 1000);
            var tw = new TrophiesWindow(); tw.Show(); await Wait(900); Shot((FrameworkElement)tw.Content, "trofei"); tw.Close();
            var n = new WhatsNewWindow("3.2.0", Update.Pick(await Update.Notes("3.2.0"), false)); n.Show(); await Wait(500); Shot((FrameworkElement)n.Content, "novita"); n.Close();
            var ob = new OnboardingWindow(); ob.Show(); for (int i = 0; i < 6; i++) { Call(ob, "GoTo", i); await Wait(300); Shot((FrameworkElement)ob.Content, "primo-avvio-" + i); } ob.Close();
            var mw = Missed.Window(new() { new("trophy", Trophies.All[0].Id, DateTime.Today.AddHours(9)), new("reminder", "chiamare mamma", DateTime.Today.AddHours(10)) }); mw.Show(); await Wait(400); Shot((FrameworkElement)mw.Content, "perse"); mw.Close();
            var up = new UpdateProgress(); up.Show(); up.Report(.4); await Wait(300); Shot((FrameworkElement)Get<Window>(up, "w").Content, "scarico"); up.Report(-1); await Wait(300); up.Close();
            return "ok";
        });
        async Task<string> Dialog(Func<object> show, string button)
        {
            _ = Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await Wait(700); var d = Application.Current.Windows.Cast<Window>().Last(x => x.IsVisible && x != w && x.Content is StackPanel); Shot((FrameworkElement)d.Content, "domanda-" + button.Replace(",", "")[..2]);
                Button F(DependencyObject o) { if (o is Button b && (string)b.Content == button) return b; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) if (F(VisualTreeHelper.GetChild(o, i)) is { } r) return r; return null; }
                Press(F(d));
            });
            var res = show(); await Wait(200); return $"{res}";
        }
        await T("domande", async () => await Dialog(() => Ask.Show(null, "t", "Testa", "testo", "Avanti", "Indietro"), "Avanti") + await Dialog(() => Confirm.Ask(Actions.Make("pc_power", JsonNode.Parse("{\"action\":\"restart\"}"))), "No") + await Dialog(() => Confirm.Ask(Actions.Make("pc_power", JsonNode.Parse("{\"action\":\"restart\"}"))), "Sì, fai"));
        await T("menu", async () => { await Open(w); var m = (ContextMenu)w.Resources["Menu"]; m.PlacementTarget = w.Root; m.IsOpen = true; await Wait(700); Desk("menu"); var o = string.Join(",", m.Items.OfType<MenuItem>().Where(i => i.Visibility == Visibility.Visible).Select(i => i.Header)); m.IsOpen = false; return o; });
        await T("non.disturbare", async () => { Call(w, "ApplyQuiet", true); await Wait(300); Reminders.Add("zitto", DateTime.Now.AddSeconds(-1)); Reminders.Tick(); await Wait(500); var o = $"suona={Get<Alarm>(w, "alarm").Ringing} perse={Missed.List().Count}"; Missed.Clear(); Call(w, "ApplyQuiet", false); await Wait(300); return o; });

        // ---- dati: esporta, rileggi. resta su disco tutto per l'altra versione ----
        st.LibreUrl = "https://libre.esempio"; st.DeepLKey = "k:fx"; st.CountMe = false; st.CountId = ""; st.Save();
        await T("dati.esporta", () => { DataFile.Export("dati.zip", false); DataFile.Export("dati-chiavi.zip", true); using var z = System.IO.Compression.ZipFile.OpenRead("dati.zip"); return string.Join(",", z.Entries.Select(e => Regex.Replace(e.FullName, @"\d{6,}", "N")).OrderBy(x => x)) + " chiavi=" + new StreamReader(z.GetEntry("settings.json").Open()).ReadToEnd().Contains("DeepLKey"); });
        await T("dati.file.rovinato", () => { File.WriteAllText("rotto.zip", "xx"); try { DataFile.Read("rotto.zip"); return "letto?!"; } catch (Exception ex) { return ex.Message; } });
        await T("memoria", () => { GC.Collect(); var p = Process.GetCurrentProcess(); return "misurata"; });
        await T("finestra.chiusura.errori", () => File.Exists("crash.txt") ? File.ReadAllText("crash.txt") : "nessuno");
    }

    // legge i dati lasciati (o esportati) dall'altra versione
    static async Task ReadBack(string zip)
    {
        await T("dati.trovati", () => $"{Settings.Current.Name}|{Settings.Current.City}|{Settings.Current.DeepLKey}|{Settings.Current.LensZoom}|portafile {JsonSerializer.Deserialize<List<HolderItem>>(File.ReadAllText(Path.Combine(Data, "holder.json"))).Count}|trofei {Trophies.WonCount}|promemoria {string.Join(",", Reminders.All.Select(r => r.Text + " " + (r.At > DateTime.Now)))}");
        await T("dati.importa.zip.altra.versione", () =>
        {
            Theme.Apply(); var c = DataFile.Read(zip); var n = c.Files.Count; var s = DataFile.Apply(c); var h = JsonSerializer.Deserialize<List<HolderItem>>(File.ReadAllText(Path.Combine(Data, "holder.json")));
            var t = JsonSerializer.Deserialize<TrophyState>(File.ReadAllText(Path.Combine(Data, "trophies.json")));
            return $"{s.Name}|{s.City}|{s.DeepLKey}|immagini {n}|portafile {h.Count}|esistono {h.Where(i => i.Kind == "file").All(i => File.Exists(i.Value))}|trofei {t.Won.Count}|copia {File.Exists(DataFile.BackupPath)}";
        });
    }

    // la ricerca della città, a connessione nuova, con gli errori per esteso
    static async Task GeoTest()
    {
        var o = "";
        for (int i = 0; i < 4; i++)
        {
            if (i == 0) o += await Geo.Find("Milano") == null ? "F" : ".";
            else try { using var c = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(10) }; o += (await c.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?name=Milano&count=1&language=it")).Contains("Milano") ? "." : "?"; } catch (Exception ex) { o += ex.GetBaseException() is OperationCanceledException ? "T" : "R"; }
            await Wait(300);
        }
        File.AppendAllText("geo.txt", o + " ");
    }

    static async Task Salva()
    {
        Theme.Apply(); var st = Settings.Current;
        await T("impostazioni.salva", async () =>
        {
            var s = new SettingsWindow(); int tries = 0;
            _ = Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                await Wait(600); s.NameIn.Text = "Nuovo è"; s.CityIn.Text = "Torino"; s.FWiki.IsChecked = false; s.RBubble.IsChecked = true; s.BubbleSl.Value = 100; s.LensZoomSl.Value = 3.5; s.AutoStart.IsChecked = true;
                while (s.IsVisible && tries < 15) { tries++; Press(s.BSave); await Until(() => !s.IsVisible || s.BSave.IsEnabled, 12000); await Wait(500); }
                if (s.IsVisible) s.DialogResult = false;
            });
            var r = s.ShowDialog(); await Wait(1); var j = JsonNode.Parse(File.ReadAllText(Path.Combine(Data, "settings.json"))); var on = Startup.Enabled; Startup.Set(false);
            return $"{r} {j["Name"]} {j["City"]} {j["Lat"]} {j["WikiOn"]} {j["Style"]} {j["BubbleSize"]} {j["LensZoom"]} avvio={on}";
        }, 70);
    }

    static async Task OllamaTests()
    {
        Theme.Apply(); var st = Settings.Current; st.ApiProvider = Providers.Local; const string M = "qwen2.5:0.5b"; st.Model = M;
        await T("ollama.installa", async () => { var seen = new HashSet<string>(); await Ollama.EnsureInstalled((s, _) => seen.Add(s), default); return $"acceso={await Ollama.IsUp()} installato={Ollama.IsInstalled} passi={string.Join(",", seen)}"; }, 420);
        await T("ollama.scarica.modello", async () => { double max = 0; await Ollama.Pull(M, (_, p) => max = Math.Max(max, p), default); return $"max={max} modelli={string.Join(",", (await Ollama.ListModels()).Select(m => m.Name))}"; }, 300);
        await T("ollama.carica", async () => { await Ollama.Load(M); return string.Join(",", (await Ollama.Running()).Select(m => m.Name)); }, 120);
        await T("ollama.chat", async () => { int n = 0; var r = await Llm.Chat(new JsonArray { new JsonObject { ["role"] = "user", ["content"] = "di' ciao" } }, null, _ => n++); return $"pezzi={n > 0} testo={r["content"].ToString().Length > 0}"; }, 120);
        await T("ollama.chat.strumenti", async () => { var r = await Llm.Chat(new JsonArray { new JsonObject { ["role"] = "user", ["content"] = "metti il volume a 30" } }, JsonNode.Parse(Actions.ToolsJson), _ => { }); return $"risponde={r["content"] != null} "; }, 120);
        await T("ollama.controllo.pc", () => string.Join(",", new[] { "a:4b", "a:70b", "boh" }.Select(m => Ollama.Check(m).Fit)));
        await T("ollama.scarica.memoria", async () => { await Ollama.Unload(M); await Wait(1500); return $"in memoria {(await Ollama.Running()).Count}"; });
        await T("ollama.ferma.e.riavvia", async () => { await Ollama.Stop(); var off = !await Ollama.IsUp(); var on = await Ollama.StartIfInstalled(); return $"spento={off} riacceso={on}"; }, 90);
    }
}
