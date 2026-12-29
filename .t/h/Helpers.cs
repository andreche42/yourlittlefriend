using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Windows.Media;
using Windows.Storage.Streams;
namespace H;
// programmi di contorno, in un processo a parte: chi trascina, chi riceve, chi suona musica
static class Helpers
{
    public static int Run(string[] a)
    {
        var app = new Application();
        var w = new Window { Left = 60, Top = 520, Width = 240, Height = 160, Topmost = true, WindowStyle = WindowStyle.None, Background = System.Windows.Media.Brushes.Orange, ShowActivated = false };
        string kind = a[0], arg = a[1];
        if (kind is "dragfile" or "dragtext")
            w.MouseLeftButtonDown += (_, _) =>
            {
                var d = new DataObject();
                if (kind == "dragfile") d.SetData(DataFormats.FileDrop, new[] { arg }); else d.SetText(arg);
                File.WriteAllText("drag.txt", DragDrop.DoDragDrop(w, d, DragDropEffects.Copy).ToString());
            };
        else if (kind == "drop")
        {
            w.AllowDrop = true;
            w.DragOver += (_, e) => { e.Effects = DragDropEffects.Copy; e.Handled = true; };
            w.Drop += (_, e) => File.WriteAllText(arg, e.Data.GetDataPresent(DataFormats.FileDrop) ? "file:" + string.Join("|", (string[])e.Data.GetData(DataFormats.FileDrop)) : "text:" + e.Data.GetData(DataFormats.UnicodeText));
        }
        else if (kind == "media")
            w.SourceInitialized += (_, _) =>
            {
                try
                {
                    var c = SystemMediaTransportControlsInterop.GetForWindow(new WindowInteropHelper(w).Handle);
                    c.IsEnabled = c.IsPlayEnabled = c.IsPauseEnabled = c.IsNextEnabled = c.IsPreviousEnabled = true;
                    c.ButtonPressed += (_, e) =>
                    {
                        File.AppendAllText(arg, e.Button + " ");
                        if (e.Button == SystemMediaTransportControlsButton.Pause) c.PlaybackStatus = MediaPlaybackStatus.Paused;
                        if (e.Button == SystemMediaTransportControlsButton.Play) c.PlaybackStatus = MediaPlaybackStatus.Playing;
                    };
                    var u = c.DisplayUpdater;
                    u.Type = MediaPlaybackType.Music;
                    u.MusicProperties.Title = "Canzone di prova"; u.MusicProperties.Artist = "Artista";
                    var f = Windows.Storage.StorageFile.GetFileFromPathAsync(Path.GetFullPath("cover.png")).AsTask().Result;
                    u.Thumbnail = RandomAccessStreamReference.CreateFromFile(f);
                    c.PlaybackStatus = MediaPlaybackStatus.Playing;
                    u.Update();
                }
                catch (Exception ex) { File.AppendAllText(arg, "ERR " + ex.Message); }
            };
        w.Content = new TextBlock { Text = kind };
        w.Show();
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(kind == "media" ? 60 : 25) };
        t.Tick += (_, _) => Environment.Exit(0);
        t.Start();
        System.Windows.Threading.Dispatcher.Run();
        return 0;
    }
}
