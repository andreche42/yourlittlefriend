using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace YourLittleFriend;

// le notifiche vere di windows (l'angolo in basso a destra e il centro notifiche)
public static class Toast
{
    const string Id = "andreche42.YourLittleFriend";
    const string Key = @"Software\Classes\AppUserModelId\" + Id;   // la toglie il disinstallatore
    static readonly List<ToastNotification> live = new();           // finché sono sullo schermo devono restare vive, o il clic non arriva

    // windows vuole sapere chi manda la notifica: nome e icona stanno nel registro dell'utente
    static void Register()
    {
        var icon = Path.Combine(Settings.Dir, "toast", "app.png");
        if (!File.Exists(icon))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(icon)!);
            using var ico = Application.GetResourceStream(new Uri("pack://application:,,,/YourLittleFriend;component/icon.ico")).Stream;
            var best = BitmapDecoder.Create(ico, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth)!;
            using var s = File.Create(icon);
            new PngBitmapEncoder { Frames = { BitmapFrame.Create(best) } }.Save(s);
        }
        using var k = Registry.CurrentUser.CreateSubKey(Key);
        k.SetValue("DisplayName", Actions.AppName);
        k.SetValue("IconUri", icon);
    }

    // clicked arriva da un altro thread. false = windows non l'ha presa
    // kind: che cos'è (trofeo o altro), scritto in cima in grassetto
    public static bool Show(string kind, string title, string text, string? image, Action clicked)
    {
        try
        {
            Register();
            var x = new XmlDocument();
            x.LoadXml("<toast><visual><binding template=\"ToastGeneric\"><text/><text/><text/></binding></visual></toast>");
            var lines = x.GetElementsByTagName("text");
            lines[0].AppendChild(x.CreateTextNode(kind));
            lines[1].AppendChild(x.CreateTextNode(title));
            lines[2].AppendChild(x.CreateTextNode(text));
            if (image != null)
            {
                var img = x.CreateElement("image");
                img.SetAttribute("placement", "appLogoOverride");
                img.SetAttribute("src", new Uri(image).AbsoluteUri);
                x.GetElementsByTagName("binding")[0].AppendChild(img);
            }
            var t = new ToastNotification(x);
            t.Activated += (_, _) => clicked();
            lock (live) { live.Add(t); if (live.Count > 5) live.RemoveAt(0); }
            ToastNotificationManager.CreateToastNotifier(Id).Show(t);
            return true;
        }
        catch { return false; }
    }
}
