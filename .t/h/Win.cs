using System.Runtime.InteropServices;
using System.Windows;
namespace H;
static class Win
{
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int dx, int dy, int d, UIntPtr e);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr e);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    public static void Down() => mouse_event(2, 0, 0, 0, UIntPtr.Zero);
    public static void Up() => mouse_event(4, 0, 0, 0, UIntPtr.Zero);
    public static void Wheel(int d) => mouse_event(0x800, 0, 0, d, UIntPtr.Zero);
    public static void Jog() { mouse_event(1, 1, 0, 0, UIntPtr.Zero); mouse_event(1, -1, 0, 0, UIntPtr.Zero); }
    public static void Key(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); }
    public static void Move(Point a, Point b, int steps, int ms)
    {
        for (int i = 1; i <= steps; i++) { SetCursorPos((int)(a.X + (b.X - a.X) * i / steps), (int)(a.Y + (b.Y - a.Y) * i / steps)); Jog(); Thread.Sleep(ms); }
    }
}
