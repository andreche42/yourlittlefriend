using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using YourLittleFriend;

static class P
{
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string dir = "", tag = "";
    static int fails; static bool a_veloce => tag.StartsWith("v");
    static void Log(string s) { Console.WriteLine(s); File.AppendAllText(Path.Combine(dir, "log.txt"), $"[{tag}] {s}\n"); }
    static void Check(string n, bool ok) { if (!ok) fails++; Log((ok ? "OK   " : "FAIL ") + n); }

    [STAThread]
    static int Main(string[] a)   // cartella, etichetta, lingua, shots|ram
    {
        dir = a[0]; tag = a[1]; Directory.CreateDirectory(dir);
        var s = Settings.Current;
        s.Onboarded = true; s.LastVersion = App.Version; s.Language = a[2]; s.Name = "Andre"; s.Theme = "dark"; s.Quiet = false; s.City = "";
        s.AutoUpdate = false; s.Save();
        var app = new App();
        app.InitializeComponent();
        app.DispatcherUnhandledException += (_, e) => { Check("nessun errore: " + e.Exception, false); e.Handled = true; };
        app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(async () =>
        {
            try { if (a[3] == "ram") await Ram(app); else await Shots(app); }
            catch (Exception ex) { Check("script: " + ex, false); Environment.Exit(1); }
        }));
        app.Run();
        Log("uscita, errori: " + fails);
        return fails;
    }

    static async Task Move(int x, int y) { SetCursorPos(x - 3, y); await Task.Delay(60); SetCursorPos(x, y); await Task.Delay(250); }
    static async Task Click(int x, int y, bool right = false)
    {
        await Move(x, y);
        mouse_event(right ? 8u : 2u, 0, 0, 0, 0); await Task.Delay(60); mouse_event(right ? 16u : 4u, 0, 0, 0, 0); await Task.Delay(500);
    }
    static (int, int) Mid(FrameworkElement e) { var p = e.PointToScreen(new Point(e.ActualWidth / 2, e.ActualHeight / 2)); return ((int)p.X, (int)p.Y); }
    static T Get<T>(object o, string n) => (T)o.GetType().GetField(n, F)!.GetValue(o)!;
    static IEnumerable<DependencyObject> All(DependencyObject d)
    {
        yield return d;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) foreach (var x in All(VisualTreeHelper.GetChild(d, i))) yield return x;
    }
    static Button Gear(MainWindow w) => All(w).OfType<Button>().First(b => b.Content as string == "⚙");

    static void Screen(string name)
    {
        using var b = new System.Drawing.Bitmap((int)SystemParameters.PrimaryScreenWidth, 640);
        using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(0, 0, 0, 0, b.Size);
        b.Save(Path.Combine(dir, $"{tag}-{name}.png"));
    }
    static void Big(FrameworkElement e, string name)
    {
        var r = new RenderTargetBitmap((int)(e.ActualWidth * 2), (int)(e.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        r.Render(e);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(r));
        using var f = File.Create(Path.Combine(dir, $"{tag}-{name}.png")); enc.Save(f);
    }

    static async Task<ContextMenu> OpenGear(MainWindow w)
    {
        await Move((int)SystemParameters.PrimaryScreenWidth / 2, 8);
        await Task.Delay(1500);
        var (x, y) = Mid(Gear(w)); await Click(x, y);
        return (ContextMenu)w.Resources["Menu"];
    }

    static byte[] Wav(int sec)
    {
        int n = 8000 * sec * 2; var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + n); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(8000); w.Write(16000); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(n); w.Write(new byte[n]); return ms.ToArray();
    }
    static BitmapSource Cover(Color c)
    {
        var v = new DrawingVisual();
        using (var d = v.RenderOpen()) { d.DrawRectangle(new SolidColorBrush(c), null, new Rect(0, 0, 200, 200)); d.DrawEllipse(Brushes.White, null, new Point(100, 100), 45, 45); }
        var r = new RenderTargetBitmap(200, 200, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
    static async Task Shots(App app)
    {
        await Task.Delay(2500);
        var back = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Left = 0, Top = 0, Width = SystemParameters.PrimaryScreenWidth, Height = SystemParameters.PrimaryScreenHeight, Background = Brushes.SteelBlue, ShowActivated = false };
        back.Show();
        var w = (MainWindow)app.MainWindow; w.Topmost = false; w.Topmost = true;
        int cx = (int)SystemParameters.PrimaryScreenWidth / 2;
        var prev = Get<Button>(w, "BPrev"); var play = Get<Button>(w, "BPlay"); var next = Get<Button>(w, "BNext");
        var icon = Get<System.Windows.Shapes.Path>(w, "BPlayIcon"); var panel = Get<Border>(w, "MusicPanel"); var song = Get<TextBlock>(w, "SongText");
        // aspetto: musica finta, prima che esista una sessione vera
        void Fake(string t, BitmapSource? c, bool on)
        {
            typeof(MainWindow).GetField("cover", F)!.SetValue(w, c);
            typeof(MainWindow).GetMethod("ApplyCover", F)!.Invoke(w, null);
            song.Text = t;
            icon.Data = Geometry.Parse((string)typeof(MainWindow).GetField(on ? "IconPause" : "IconPlay", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!);
            typeof(MainWindow).GetMethod("SetMusic", F)!.Invoke(w, new object[] { true });
        }
        await Move(cx, 8); await Task.Delay(1500);
        if (a_veloce) goto comandi;
        foreach (var (n, th, c, on) in new[] { ("ocean-pausa", "ocean", (Color?)Color.FromRgb(150, 135, 120), true), ("ocean-play", "ocean", Color.FromRgb(150, 135, 120), false),
                 ("light-rosso", "light", Color.FromRgb(200, 30, 40), true), ("dark-nero", "dark", Color.FromRgb(5, 5, 5), true), ("dark-bianco", "dark", Color.FromRgb(250, 250, 250), true), ("dark-nessuna", "dark", null, true) })
        {
            Settings.Current.Theme = th; Theme.Apply();
            var cv = c is { } k ? Cover(k) : null;
            Fake("Feliz Navidad - José Feliciano", cv, on); await Task.Delay(60);
            var (x, y) = Mid(n.EndsWith("rosso") ? next : song); SetCursorPos(x, y); await Task.Delay(200);
            Fake("Feliz Navidad - José Feliciano", cv, on); await Task.Delay(80);
            Screen(n); Big(panel, "2x-" + n);
        }
        Check("pulsanti dentro il pannello", next.TranslatePoint(new Point(next.ActualWidth, 0), panel).X <= panel.ActualWidth);
        Log($"larghezza titolo {song.ActualWidth}");
        comandi:
        // comandi: una sessione multimediale vera di windows che annota i tasti ricevuti
        using var mp = new Windows.Media.Playback.MediaPlayer(); mp.CommandManager.IsEnabled = false;
        var tc = mp.SystemMediaTransportControls; tc.IsEnabled = tc.IsPlayEnabled = tc.IsPauseEnabled = tc.IsNextEnabled = tc.IsPreviousEnabled = true;
        var got = new List<string>();
        void Title(string t) { var d = tc.DisplayUpdater; d.Type = Windows.Media.MediaPlaybackType.Music; d.MusicProperties.Title = t; d.MusicProperties.Artist = "Prova"; d.Update(); }
        tc.ButtonPressed += (_, e) =>
        {
            lock (got) got.Add(e.Button.ToString());
            if (e.Button == Windows.Media.SystemMediaTransportControlsButton.Pause) tc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Paused;
            if (e.Button == Windows.Media.SystemMediaTransportControlsButton.Play) tc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Playing;
            if (e.Button == Windows.Media.SystemMediaTransportControlsButton.Next) Title("Brano Due");
            if (e.Button == Windows.Media.SystemMediaTransportControlsButton.Previous) Title("Brano Uno");
        };
        Title("Brano Uno"); tc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Playing;
        await Task.Delay(7000);
        var playIcon = Geometry.Parse((string)typeof(MainWindow).GetField("IconPlay", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).ToString();
        void Stato()
        {
            var g = Get<Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager>(w, "mgr").GetCurrentSession();
            Log($"tasti: {string.Join(",", got)} | {song.Text} | windows dice {g?.GetPlaybackInfo().PlaybackStatus}, lettore {tc.PlaybackStatus}, icona {(icon.Data.ToString() == playIcon ? "play" : "pausa")}, tentativi copertina {Get<int>(w, "coverTries")}");
        }
        for (int i = 0; i < 4; i++) { Stato(); await Task.Delay(1500); }
        async Task Press(Button b) { await Move(cx, 8); await Task.Delay(900); var (x, y) = Mid(b); await Click(x, y); await Task.Delay(4000); Stato(); }
        Check("all'inizio mostra pausa", icon.Data.ToString() != playIcon);
        await Press(play); Check("pausa ricevuta", got.LastOrDefault() == "Pause"); Check("l'icona diventa play", icon.Data.ToString() == playIcon); Screen("vera-in-pausa");
        await Press(play); Check("play ricevuto", got.LastOrDefault() == "Play"); Check("l'icona torna pausa", icon.Data.ToString() != playIcon);
        await Press(next); Check("successivo", got.LastOrDefault() == "Next" && song.Text.StartsWith("Brano Due"));
        await Press(prev); Check("precedente", got.LastOrDefault() == "Previous" && song.Text.StartsWith("Brano Uno"));
        Log("fine, errori: " + fails); Environment.Exit(fails);
    }

    static double Mb() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); using var p = Process.GetCurrentProcess(); return p.PrivateMemorySize64 / 1048576.0; }
    static async Task Ram(App app)
    {
        await Task.Delay(3000);
        var w = (MainWindow)app.MainWindow;
        await Move((int)SystemParameters.PrimaryScreenWidth / 2, 8); await Task.Delay(4000);
        var a = Mb();
        var m = await OpenGear(w); await Task.Delay(2000);
        var b = Mb(); bool open = m.IsOpen;
        m.IsOpen = false; await Task.Delay(3000);
        var c = Mb();
        for (int i = 0; i < 10; i++) { m = await OpenGear(w); m.IsOpen = false; await Task.Delay(200); }
        await Task.Delay(3000);
        Log(FormattableString.Invariant($"MB prima {a:F1} | aperto({open}) {b:F1} | chiuso {c:F1} | dopo altre 10 volte {Mb():F1}"));
        Environment.Exit(0);
    }
}
