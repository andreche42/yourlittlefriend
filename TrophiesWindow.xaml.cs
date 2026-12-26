using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace YourLittleFriend;

// la sezione dei trofei: si apre dal menu (⚙ o tasto destro). esiste solo finché è aperta
public partial class TrophiesWindow : Window
{
    public event Action? GearChanged;   // la mascotte del notch si cambia insieme a questa

    public TrophiesWindow()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        TitleBar.Follow(this);
        Title = Heading.Text = Loc.L("Trofei", "Trophies");
        Render();
        Trophies.Unlocked += OnUnlocked;
        Closed += (_, _) => Trophies.Unlocked -= OnUnlocked;
    }

    void OnUnlocked(Trophy t) => Dispatcher.BeginInvoke(new Action(Render));

    void Render()
    {
        int won = Trophies.WonCount, all = Trophies.All.Length;
        Sub.Text = won == all ? Loc.L("Li hai presi tutti!", "You got them all!") : Loc.L($"Ne hai {won} su {all}", $"You have {won} of {all}");
        BarSc.ScaleX = (double)won / all;
        Groups.Children.Clear();
        foreach (var g in Trophies.All.GroupBy(t => t.Group))
        {
            Groups.Children.Add(new TextBlock
            {
                Text = g.Key switch
                {
                    TrophyGroup.Chat => "Chat",
                    TrophyGroup.Tools => Loc.L("Strumenti", "Tools"),
                    TrophyGroup.Style => Loc.L("Musica e stile", "Music and style"),
                    TrophyGroup.Moments => Loc.L("Meteo e momenti", "Weather and moments"),
                    _ => Loc.L("Segreti", "Secret")
                },
                FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 8)
            });
            var cards = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -8, 6) };
            foreach (var t in g) cards.Children.Add(Card(t));
            Groups.Children.Add(cards);
        }
    }

    static TextBlock Line(string text, double size, string brush, FontWeight weight)
    {
        var b = new TextBlock { Text = text, FontSize = size, FontWeight = weight, TextWrapping = TextWrapping.Wrap };
        b.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return b;
    }

    Border Card(Trophy t)
    {
        bool won = Trophies.Has(t.Id), hidden = t.Secret && !won;
        var text = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(Line(hidden ? "???" : t.Name, 15, won ? "FgBrush" : "FgDimBrush", FontWeights.SemiBold));
        text.Children.Add(Line(hidden ? Loc.L("Trofeo segreto", "Secret trophy") : t.Desc, 12.5, "FgDimBrush", FontWeights.Normal));
        if (won) text.Children.Add(Line(Trophies.When(t.Id)!.Value.ToString("dd/MM/yyyy"), 11.5, "AccentBrush", FontWeights.Normal));
        else if (t.Goal > 1 && !hidden) text.Children.Add(Line($"{Trophies.Progress(t)} / {t.Goal}", 11.5, "FgBrush", FontWeights.SemiBold));

        if (t.Gear != "" && !hidden)
        {
            if (!won) text.Children.Add(Line(Loc.L("Regala: ", "Gives: ") + Gear.Name(t.Gear), 11.5, "FgDimBrush", FontWeights.Normal));
            else
            {
                bool on = Settings.Current.Gear == t.Gear;
                var b = new Button
                {
                    Content = (on ? Loc.L("Togli ", "Take off ") : Loc.L("Metti ", "Wear ")) + Gear.Name(t.Gear), FontSize = 12, Padding = new Thickness(10, 4, 10, 4),
                    Style = (Style)FindResource(on ? "Pill" : "Primary"), Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left
                };
                b.Click += (_, _) =>
                {
                    Settings.Current.Gear = on ? "" : t.Gear;
                    Settings.Current.Save();
                    Buddy.RefreshLook();
                    if (!on) Buddy.Cheer();
                    GearChanged?.Invoke();
                    Render();
                };
                text.Children.Add(b);
            }
        }

        var icon = Trophies.Badge(t, 46, won);
        icon.VerticalAlignment = VerticalAlignment.Center;
        var card = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Margin = new Thickness(0, 0, 8, 8), MinHeight = 88, Child = new DockPanel { Children = { icon, text } } };
        card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        return card;
    }
}
