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
    static int fails;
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

    static async Task Shots(App app)
    {
        await Task.Delay(2500);
        // uno sfondo chiaro dietro, così si vede se gli angoli sono davvero trasparenti
        var back = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Left = 0, Top = 0, Width = SystemParameters.PrimaryScreenWidth, Height = SystemParameters.PrimaryScreenHeight, Background = Brushes.SteelBlue, ShowActivated = false };
        back.Show();
        var w = (MainWindow)app.MainWindow;
        w.Topmost = false; w.Topmost = true;
        var m = await OpenGear(w);
        Check("clic sull'ingranaggio apre il menu", m.IsOpen);
        Screen("scuro");
        Log("altezza " + m.ActualHeight + " larghezza " + m.ActualWidth);
        var items = m.Items.OfType<MenuItem>().ToList();
        Log("voci: " + string.Join(" | ", items.Select(i => i.Header)));
        var (x, y) = Mid(items[1]); await Move(x, y);
        Check("la voce sotto il mouse si accende", items[1].IsHighlighted);
        Screen("sopra");
        await Click(x, y);
        Check("non disturbare si accende", Settings.Current.Quiet && !m.IsOpen);
        foreach (var th in new[] { "dark", "light", "ocean", "sunset", "forest", "candy", "xmas" })
        {
            Settings.Current.Theme = th; Theme.Apply();
            m = await OpenGear(w);
            (x, y) = Mid(items[0]); await Move(x, y);
            Big(m, "2x-" + th);
            if (th is "light" or "ocean") Screen(th);
            m.IsOpen = false; await Task.Delay(300);
        }
        Settings.Current.Theme = "dark"; Theme.Apply();
        m = await OpenGear(w);
        (x, y) = Mid(items[1]); await Click(x, y);
        Check("non disturbare si spegne", !Settings.Current.Quiet);
        // tasto destro
        var root = Get<Border>(w, "Root");
        await Move((int)SystemParameters.PrimaryScreenWidth / 2, 8); await Task.Delay(1200);
        (x, y) = Mid(root); await Click(x, y + 40, true);
        Check("tasto destro apre lo stesso menu", m.IsOpen);
        // tastiera
        var src = PresentationSource.FromVisual(m)!;
        void Key(System.Windows.Input.Key k) => System.Windows.Input.InputManager.Current.ProcessInput(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, src, 0, k) { RoutedEvent = System.Windows.Input.Keyboard.KeyDownEvent });
        Key(System.Windows.Input.Key.Up); await Task.Delay(150);
        Log("freccia su: " + items.FirstOrDefault(i => i.IsHighlighted)?.Header);
        Key(System.Windows.Input.Key.Escape); await Task.Delay(300);
        Check("esc chiude", !m.IsOpen); m.IsOpen = false;
        // impostazioni
        m = await OpenGear(w);
        (x, y) = Mid(items[0]); await Click(x, y); await Task.Delay(1500);
        var sw = app.Windows.OfType<SettingsWindow>().FirstOrDefault();
        Check("impostazioni si aprono", sw != null);
        Screen("impostazioni");
        sw?.Close(); await Task.Delay(500);
        // riporta in posizione
        m = await OpenGear(w);
        (x, y) = Mid(items[2]); await Click(x, y); await Task.Delay(500);
        Check("riporta in posizione non dà errori", !m.IsOpen);
        // lingue del traduttore
        await Move((int)SystemParameters.PrimaryScreenWidth / 2, 8); await Task.Delay(1000);
        typeof(MainWindow).GetMethod("ShowTab", F)!.Invoke(w, new object[] { 5 }); await Task.Delay(1200);
        var tb = Get<object>(w, "TranslateBox"); var bf = Get<Button>(tb, "BFrom");
        (x, y) = Mid(bf); await Click(x, y);
        var lm = PresentationSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>().SelectMany(z => z.RootVisual == null ? [] : All(z.RootVisual)).OfType<ContextMenu>().FirstOrDefault();
        Check("elenco lingue aperto", lm != null);
        if (lm != null)
        {
            (x, y) = Mid((MenuItem)lm.Items[4]); await Move(x, y);
            Log($"lingue: altezza {lm.ActualHeight}, larghezza {lm.ActualWidth}"); Screen("lingue");
            lm.MaxHeight = 200; await Task.Delay(400);
            (x, y) = Mid(lm); await Move(x, y);
            for (int i = 0; i < 3; i++) { mouse_event(0x800, 0, 0, unchecked((uint)-120), 0); await Task.Delay(200); }
            Screen("lingue-corto");
            var sv = All(lm).OfType<ScrollViewer>().First(); Check("la rotella scorre l'elenco", sv.VerticalOffset > 0);
            lm.MaxHeight = double.PositiveInfinity; await Task.Delay(400); (x, y) = Mid((MenuItem)lm.Items[4]);
            await Click(x, y);
            Log("lingua scelta: " + bf.Content);
        }
        // esci
        m = await OpenGear(w);
        (x, y) = Mid(items[3]); await Click(x, y); await Task.Delay(1500);
        Check("esci chiude l'app", false);   // qui non si deve arrivare
        Environment.Exit(1);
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
