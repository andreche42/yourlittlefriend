using System.Windows;
using System.Windows.Controls;

namespace YourLittleFriend;

// "ci sono modifiche non salvate": si vede chiudendo le impostazioni con la x
public static class Unsaved
{
    // true = salva, false = annulla le modifiche, null = popup chiuso con la x o con Esc (si torna alle impostazioni)
    public static bool? Ask(Window owner)
    {
        bool? choice = null;
        var w = new Window
        {
            Title = Loc.L("Impostazioni", "Settings"), Owner = owner, Width = 400, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Topmost = true, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            Background = Theme.Res("WindowBrush"), FontFamily = owner.FontFamily
        };
        w.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };

        var sp = new StackPanel { Margin = new Thickness(22, 20, 22, 20) };
        sp.Children.Add(new TextBlock
        {
            Text = Loc.L("Ci sono delle modifiche non salvate", "There are unsaved changes"),
            FontSize = 17, FontWeight = FontWeights.Bold, Foreground = Theme.Res("FgBrush"), TextWrapping = TextWrapping.Wrap
        });
        sp.Children.Add(new TextBlock
        {
            Text = Loc.L("Se annulli, tornano com'erano prima.", "If you cancel, they go back to how they were."),
            FontSize = 13, Foreground = Theme.Res("FgDimBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0)
        });
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        Button B(string text, string style, bool save)
        {
            var b = new Button { Content = text, Style = (Style)owner.FindResource(style), Margin = new Thickness(8, 0, 0, 0), IsDefault = save };
            b.Click += (_, _) => { choice = save; w.Close(); };
            return b;
        }
        row.Children.Add(B(Loc.L("Annulla", "Cancel"), "Pill", false));
        row.Children.Add(B(Loc.L("Salva", "Save"), "Primary", true));
        sp.Children.Add(row);
        w.Content = sp;
        w.ShowDialog();
        return choice;
    }
}
