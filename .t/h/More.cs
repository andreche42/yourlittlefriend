using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;
using YourLittleFriend;
namespace H;

// schermo: risoluzione e ingrandimento cambiati come dalle impostazioni di windows
static class Display
{
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out uint p, out uint m);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref uint np, byte[] p, ref uint nm, byte[] m, IntPtr t);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(int[] p);
    [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(int[] p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string d, int n, byte[] m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsW(byte[] m, uint f);
    public static string Set(int w, int h, int scaleIndex)
    {
        var o = ""; var dm = new byte[220]; BitConverter.GetBytes((ushort)220).CopyTo(dm, 68); int res = -99;
        for (int i = 0; EnumDisplaySettingsW(null, i, dm); i++)
            if (BitConverter.ToInt32(dm, 172) == w && BitConverter.ToInt32(dm, 176) == h && BitConverter.ToInt32(dm, 168) == 32) { res = ChangeDisplaySettingsW(dm, 1); break; }
        o += $"risoluzione={res} "; Thread.Sleep(1500);
        o += $"size={GetDisplayConfigBufferSizes(2, out var np, out var nm)} "; var p = new byte[72 * np]; var m = new byte[64 * nm];
        o += $"query={QueryDisplayConfig(2, ref np, p, ref nm, m, IntPtr.Zero)} ";
        int lo = BitConverter.ToInt32(p, 0), hi = BitConverter.ToInt32(p, 4), id = BitConverter.ToInt32(p, 8);
        var g = new[] { -3, 32, lo, hi, id, 0, 0, 0 }; o += $"get={DisplayConfigGetDeviceInfo(g)} min={g[5]} ora={g[6]} max={g[7]} ";
        o += $"set={DisplayConfigSetDeviceInfo(new[] { -4, 24, lo, hi, id, scaleIndex + g[5] })}"; Thread.Sleep(2500); return o;
    }
}

static partial class Program
{
    static async Task Scala()
    {
        var st = Settings.Current; Theme.Apply(); MainWindow w = null; double s = 1; int W = Display.GetSystemMetrics(0), H = Display.GetSystemMetrics(1);
        await T("scala.avvio", async () => { w = new MainWindow(); Application.Current.MainWindow = w; w.Show(); await Wait(1500); s = VisualTreeHelper.GetDpi(w).DpiScaleX; Desk("chiuso"); return $"{W}x{H} scala={s} finestra {w.Left:0.#},{w.Top:0.#} {w.Width}x{w.Height} schermo {SystemParameters.PrimaryScreenWidth:0}x{SystemParameters.PrimaryScreenHeight:0} mini={Mid(w.MiniMascot).X / W:0.00}"; });
        if (Environment.GetEnvironmentVariable("YLF_SCALA") is { } want) await T("scala.attesa", () => s.ToString(System.Globalization.CultureInfo.InvariantCulture) == want ? "ok" : throw new Exception($"scala {s} invece di {want}"));
        await T("scala.mouse.apre", async () => { await Task.Run(() => Win.Move(new(W / 4, H / 2), new(W / 2, 12), 12, 15)); var o = await Until(() => Get<bool>(w, "isOpen"), 3000); await Wait(1200); Desk("aperto"); await Task.Run(() => Win.Move(new(W / 2, 12), new(60, H - 200), 10, 10)); return $"aperto={o} richiuso={await Until(() => !Get<bool>(w, "isOpen"), 5000)}"; });
        await Open(w); Win.SetCursorPos((int)Mid(w.Root).X, (int)Mid(w.Root).Y); Win.Jog();
        await T("scala.schede", async () => { for (int i = 0; i < 7; i++) { Call(w, "ShowTab", i); await Wait(700); Desk("scheda-" + i); Shot(w.Root, "scheda-" + i); } return $"{w.Root.ActualWidth:0}x{w.Root.ActualHeight:0}"; });
        await T("scala.clic.e.tasti", async () => { Call(w, "ShowTab", 4); await Wait(800); await Click(w.CalcBox.Input); foreach (var k in "12") Win.Key((byte)k); Win.Key(0x6B); foreach (var k in "30") Win.Key((byte)k); Win.Key(13); await Wait(400); return w.CalcBox.Result.Text + "|" + w.CalcBox.Input.Text; });
        await T("scala.trascina.dentro", async () =>
        {
            Call(w, "SetOpen", false); Win.SetCursorPos(20, H - 200); await Wait(1200); var it = () => Get<List<HolderItem>>(w.Holder, "items"); int n = it().Count; File.Delete("drag.txt");
            using var p = Helper("dragfile", @"C:\Windows\win.ini"); await Wait(4000); Point a = new(180 * s, 600 * s);
            await Task.Run(() => { Win.SetCursorPos((int)a.X, (int)a.Y); Win.Jog(); Thread.Sleep(200); Win.Down(); Thread.Sleep(150); Win.Move(a, new(W / 2, 200 * s), 15, 25); Win.Move(new(W / 2, 200 * s), new(W / 2, 15), 15, 25); Thread.Sleep(1200); Win.Move(new(W / 2, 15), new(W / 2, 90 * s), 8, 40); Thread.Sleep(500); });
            Win.Up(); await Until(() => File.Exists("drag.txt"), 4000); await Wait(500); try { p.Kill(); } catch { }
            return $"+{it().Count - n} {it().FirstOrDefault()?.Value}";
        });
        await T("scala.lente", async () => { Call(w, "SetOpen", false); await Wait(800); Win.SetCursorPos(W / 2, H / 2); Call(w, "ToggleLens"); await Wait(1200); var l = Get<Window>(w, "lens"); var c = Mid((FrameworkElement)l.Content); Desk("lente"); var o = $"fotogramma={Get<bool>(l, "hasFrame")} centro={(c.X - W / 2):0},{(c.Y - H / 2):0}"; Call(w, "ToggleLens"); await Wait(400); return o; });
        await T("scala.bolla", async () =>
        {
            st.Style = "bubble"; Theme.Apply(); Call(w, "ApplyStyle"); await Wait(900); Desk("bolla"); var c = Mid(w.MiniMascot); double dx = -300, dy = 150;
            await Task.Run(() => { Win.SetCursorPos((int)c.X, (int)c.Y); Win.Jog(); Thread.Sleep(200); Win.Down(); Thread.Sleep(100); Win.Move(c, new(c.X + dx, c.Y + dy), 20, 15); Win.Up(); }); await Wait(1400); var q = Mid(w.MiniMascot);
            var o = $"spostata di {(q.X - c.X) / 10:0},{(q.Y - c.Y) / 10:0} (x10) "; await Click(w.MiniMascot); o += $"apre={await Until(() => Get<bool>(w, "isOpen"), 3000)}"; await Wait(900); Desk("bolla-aperta"); st.Style = "notch"; st.BubbleX = st.BubbleY = null; Theme.Apply(); Call(w, "ApplyStyle"); await Wait(500); return o;
        });
        await T("scala.finestre", async () =>
        {
            var se = new SettingsWindow(); se.Show(); await Wait(700); Desk("impostazioni"); var o = $"imp {se.ActualWidth:0}x{se.ActualHeight:0} "; se.Close();
            var tw = new TrophiesWindow(); tw.Show(); await Wait(700); Desk("trofei"); o += $"trofei {tw.ActualWidth:0}x{tw.ActualHeight:0} "; tw.Close();
            var ob = new OnboardingWindow(); ob.Show(); await Wait(700); Desk("primo-avvio"); o += $"avvio {ob.ActualWidth:0}x{ob.ActualHeight:0}"; ob.Close(); return o;
        });
        await T("scala.screenshot", () => { using var b = new System.Drawing.Bitmap(YourLittleFriend.Screen.Shoot()); return $"{b.Width}x{b.Height}"; });
        await T("scala.errori", () => File.Exists("crash.txt") ? throw new Exception(File.ReadAllText("crash.txt")) : "nessuno");
    }

    // dettatura in italiano: prima cosa c'è in windows, poi la prova con una voce italiana
    static async Task VoceIt()
    {
        Settings.Current.Language = "it";
        await T("voce.it", async () =>
        {
            var rec = System.Speech.Recognition.SpeechRecognitionEngine.InstalledRecognizers().Select(r => r.Culture.Name); using var sy = new System.Speech.Synthesis.SpeechSynthesizer();
            var o = $"riconoscitori=[{string.Join(",", rec)}] voci=[{string.Join(",", sy.GetInstalledVoices().Select(v => v.VoiceInfo.Culture.Name))}] nuovi=[{string.Join(",", Windows.Media.SpeechRecognition.SpeechRecognizer.SupportedTopicLanguages.Select(l => l.LanguageTag))}] ";
            var heard = ""; var ok = Voice.Start(t => heard += t + " "); o += $"parte={ok} errore={Voice.Error} ";
            if (ok) { await Task.Run(() => { try { sy.SelectVoiceByHints(0, 0, 0, new System.Globalization.CultureInfo("it-IT")); } catch { } sy.Speak("apri la finestra e chiudi la porta"); }); await Wait(3500); }
            Voice.Stop(); return o + $"sentito=[{heard.Trim()}]";
        }, 60);
    }

    static async Task Batteria()
    {
        void B(string v) => Environment.SetEnvironmentVariable("YLF_BATT", v);
        await T("batteria", async () =>
        {
            var o = ""; foreach (var v in new[] { "80", "15+", "15", "15", "80" }) { B(v); o += $"{v}={await Task.Run(SystemWatch.Next)} "; }
            return o.Contains("80=Battery") || o.Contains("15+=Battery") || !o.Contains("15=Battery") ? throw new Exception(o) : string.Join(" ", o.Split(' ').Where(x => x.Contains("Battery")));
        }, 60);
        await T("cpu.sotto.sforzo", async () =>
        {
            B("80"); await Task.Run(SystemWatch.Next); using var stop = new CancellationTokenSource(); for (int i = 0; i < Environment.ProcessorCount * 2; i++) new Thread(() => { while (!stop.IsCancellationRequested) { } }) { IsBackground = true }.Start();
            var hot = false; for (int i = 0; i < 6 && !hot; i++) { await Wait(2500); hot = await Task.Run(SystemWatch.Next) == MascotReaction.Hot; } stop.Cancel(); return $"suda={hot}";
        }, 60);
    }

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint f, bool i, uint a);
    static async Task Energia()
    {
        async Task<string> Run(string a) => await Actions.Make("pc_power", JsonNode.Parse($"{{\"action\":\"{a}\"}}")).Run();
        async Task<int> Annulla() { using var p = Process.Start(new ProcessStartInfo("shutdown", "/a") { UseShellExecute = false, CreateNoWindow = true }); await p.WaitForExitAsync(); return p.ExitCode; }
        await T("spegni", async () => { var before = await Annulla(); var r = await Run("shutdown"); await Wait(3000); var after = await Annulla(); return after != 0 ? throw new Exception($"non programmato: {before} {after}") : $"{r} prima={before != 0} programmato e annullato"; });
        await T("riavvia", async () => { var r = await Run("restart"); await Wait(3000); return await Annulla() != 0 ? throw new Exception("non programmato") : $"{r} programmato e annullato"; });
        // si chiama davvero solo se il pc di prova non sa andare in sospensione: così non si ferma
        await T("sospendi", async () =>
        {
            async Task<string> Cfg(string a) { using var p = Process.Start(new ProcessStartInfo("powercfg", a) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }); var x = await p.StandardOutput.ReadToEndAsync(); await p.WaitForExitAsync(); return x; }
            await Cfg("/h off"); [DllImport("powrprof.dll")] static extern bool IsPwrSuspendAllowed();
            if (IsPwrSuspendAllowed()) return "saltata: il pc di prova si fermerebbe";
            return await Run("sleep") + " (il pc di prova non sa sospendersi, ma windows ha ricevuto la richiesta)";
        });
        await T("blocca", async () => { var r = await Run("lock"); var ok = await Until(() => OpenInputDesktop(0, false, 0x100) == IntPtr.Zero || Process.GetProcessesByName("LogonUI").Length > 0, 8000); return $"{r} bloccato={ok}"; });
    }
}
