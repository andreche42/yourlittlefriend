using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace YourLittleFriend;

public record MissedItem(string Kind, string Text, DateTime At);   // Kind: "trophy" (Text = id) oppure "reminder"

// quello che è arrivato mentre era acceso "non disturbare". resta su disco: vale anche se nel frattempo l'app si chiude
public static class Missed
{
    static string FilePath => Path.Combine(Settings.Dir, "missed.json");
    static readonly List<MissedItem> items = Load();

    static List<MissedItem> Load()
    {
        try { return JsonSerializer.Deserialize<List<MissedItem>>(File.ReadAllText(FilePath)) ?? new(); } catch { return new(); }
    }

    public static void Add(string kind, string text)
    {
        items.Add(new MissedItem(kind, text, DateTime.Now));
        Save();
    }

    static void Save() => Settings.Write(FilePath, JsonSerializer.Serialize(items));

    // i trofei contano solo se sono accesi
    public static List<MissedItem> List() =>
        items.Where(i => i.Kind == "reminder" || (Settings.Current.TrophiesOn && Trophies.Find(i.Text) != null)).ToList();

    public static void Clear()
    {
        if (items.Count == 0) return;
        items.Clear();
        Save();
    }

    // "2 trofei e 1 promemoria"
    public static string Sum(List<MissedItem> list)
    {
        int t = list.Count(i => i.Kind == "trophy"), r = list.Count - t;
        var parts = new List<string>();
        if (t > 0) parts.Add(t == 1 ? Loc.L("1 trofeo", "1 trophy") : Loc.L($"{t} trofei", $"{t} trophies"));
        if (r > 0) parts.Add(r == 1 ? Loc.L("1 promemoria", "1 reminder") : Loc.L($"{r} promemoria", $"{r} reminders"));
        return string.Join(Loc.L(" e ", " and "), parts);
    }

    public static Window Window(List<MissedItem> list)
    {
        var w = new Window
        {
            Title = Actions.AppName, Width = 440, SizeToContent = SizeToContent.Height, MaxHeight = 560,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true, ResizeMode = ResizeMode.NoResize,
            Background = Theme.Res("WindowBrush"), FontFamily = new("Segoe UI")
        };
        w.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/YourLittleFriend;component/ScrollBars.xaml") });
        TitleBar.Follow(w);
        var rows = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        foreach (var i in list.OrderBy(i => i.At))
        {
            var t = i.Kind == "trophy" ? Trophies.Find(i.Text) : null;
            FrameworkElement icon = t != null ? Trophies.Badge(t, 56, true) : new TextBlock
            {
                Text = "\uEA8F", FontFamily = (System.Windows.Media.FontFamily)w.FindResource("Icons"), FontSize = 26, Width = 56, TextAlignment = TextAlignment.Center,
                Foreground = Theme.Res("AccentBrush"), VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock Line(string s, double size, string brush) => new() { Text = s, FontSize = size, Foreground = Theme.Res(brush), TextWrapping = TextWrapping.Wrap };
            var text = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(Line(t != null ? Loc.L("Trofeo", "Trophy") : Loc.L("Promemoria", "Reminder"), 12, "AccentBrush"));   // che cos'è
            text.Children.Add(Line(t?.Name ?? i.Text, 15, "FgBrush"));
            var when = i.At.Date == DateTime.Today ? i.At.ToString("HH:mm") : i.At.ToString("dd/MM HH:mm");
            text.Children.Add(Line(t != null ? t.Desc + " · " + when : when, 12.5, "FgDimBrush"));
            var row = new DockPanel { Children = { icon, text } };
            rows.Children.Add(new Border { Background = Theme.Res("CardBrush"), CornerRadius = new CornerRadius(10), Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 6), Child = row });
        }
        var ok = new Button { Content = "Ok", Style = (Style)w.FindResource("Primary"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0), IsDefault = true, IsCancel = true };
        ok.Click += (_, _) => w.Close();
        var title = new TextBlock { Text = Loc.L("Ecco cosa ti sei perso", "Here's what you missed"), FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Theme.Res("FgBrush"), Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(title, Dock.Top);
        DockPanel.SetDock(ok, Dock.Bottom);
        w.Content = new DockPanel
        {
            Margin = new Thickness(20),
            Children = { title, ok, new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = rows } }
        };
        return w;
    }
}
