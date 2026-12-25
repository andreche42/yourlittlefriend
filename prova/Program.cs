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
        ToolTip? Tip() => PresentationSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>().Where(z => z.RootVisual != null).SelectMany(z => All(z.RootVisual)).OfType<ToolTip>().FirstOrDefault(t => t.IsOpen);
        async Task Hover(FrameworkElement e, string n)
        {
            await Move(cx, 100); await Task.Delay(1100);
            var (x, y) = Mid(e); await Move(x, y); await Task.Delay(900);
            var t = Tip(); Check($"etichetta {n}: {t?.Content} {t?.ActualWidth:F0}x{t?.ActualHeight:F0}", t != null);
            Screen(n); if (t != null) Big((FrameworkElement)VisualTreeHelper.GetChild(t, 0), "2x-" + n);
        }
        await Move(cx, 8); await Task.Delay(1500);
        foreach (var th in new[] { "dark", "light", "ocean", "xmas" }) { Settings.Current.Theme = th; Theme.Apply(); await Hover(Get<Button>(w, "T0"), th); }
        Settings.Current.Theme = "ocean"; Theme.Apply();
        await Hover(Gear(w), "ingranaggio");
        await Hover(Get<Button>(w, "T6"), "wikipedia");
        var bell = Get<Border>(w, "BRemind"); bell.Visibility = Visibility.Visible;
        bell.ToolTip = "promemoria domani alle 18:30: chiamare il dentista per spostare l'appuntamento e poi passare a prendere il pacco in posta (e altri 2)";
        await Hover(bell, "lunga");
        bell.ToolTip = @"C:\Users\Andre\Documents\UnaCartellaConUnNomeMoltoLungoSenzaSpazi\UnFileConUnNomeMoltoLungoSenzaSpaziDavvero.pdf";
        await Hover(bell, "percorso");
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
