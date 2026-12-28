using System.Windows;
using System.Windows.Controls;

namespace YourLittleFriend;

// domanda con due risposte, con i colori dell'app
public static class Ask
{
    // enter: Invio vale come il pulsante principale (no per le domande che si aprono da sole, magari mentre si scrive altrove)
    // true = pulsante principale, false = l'altro, null = chiusa con la x o con Esc
    public static bool? Show(Window? owner, string title, string head, string text, string yes, string no, bool enter = true)
    {
        bool? choice = null;
        var w = new Window
        {
            Title = title, Owner = owner, Width = 400, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Topmost = true, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            Background = Theme.Res("WindowBrush"), FontFamily = new("Segoe UI")
        };
        TitleBar.Follow(w);
        w.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };

        var sp = new StackPanel { Margin = new Thickness(22, 20, 22, 20) };
        sp.Children.Add(new TextBlock { Text = head, FontSize = 17, FontWeight = FontWeights.Bold, Foreground = Theme.Res("FgBrush"), TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(new TextBlock { Text = text, FontSize = 13, Foreground = Theme.Res("FgDimBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        Button B(string label, string style, bool value)
        {
            var b = new Button { Content = label, Style = (Style)w.FindResource(style), Margin = new Thickness(8, 0, 0, 0), IsDefault = value && enter };
            b.Click += (_, _) => { choice = value; w.Close(); };
            return b;
        }
        if (no != "") row.Children.Add(B(no, "Pill", false));
        row.Children.Add(B(yes, "Primary", true));
        sp.Children.Add(row);
        w.Content = sp;
        w.ShowDialog();
        return choice;
    }
}
