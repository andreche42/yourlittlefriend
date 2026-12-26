using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace YourLittleFriend;

// la barra del titolo di windows segue il tema (colore esatto su windows 11, scura o chiara su windows 10)
public static class TitleBar
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

    // per le finestre fatte dal codice: icona dell'app e barra del colore giusto
    public static void Follow(Window w)
    {
        w.Icon ??= System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/YourLittleFriend;component/icon.ico"));
        w.SourceInitialized += (_, _) => Paint(w);
    }

    public static void Paint(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        var c = ((SolidColorBrush)Theme.Res("WindowBrush")).Color;
        int dark = c.R + c.G + c.B < 384 ? 1 : 0, color = c.R | c.G << 8 | c.B << 16;
        DwmSetWindowAttribute(h, 20, ref dark, sizeof(int));    // DWMWA_USE_IMMERSIVE_DARK_MODE
        DwmSetWindowAttribute(h, 35, ref color, sizeof(int));   // DWMWA_CAPTION_COLOR
    }
}
