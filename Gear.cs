using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace YourLittleFriend;

public enum GearSpot { Head, Eyes, Neck }

// accessori della mascotte: arrivano con alcuni trofei e si mettono dalla finestra dei trofei. si disegna solo quello indossato
public static class Gear
{
    public static GearSpot Spot(string id) => id switch { "glasses" => GearSpot.Eyes, "bowtie" => GearSpot.Neck, _ => GearSpot.Head };

    public static string Name(string id) => id switch
    {
        "gradcap" => Loc.L("cappello da laureato", "graduation cap"),
        "glasses" => Loc.L("occhiali tondi", "round glasses"),
        "headphones" => Loc.L("cuffie", "headphones"),
        "bowtie" => Loc.L("papillon", "bow tie"),
        "nightcap" => Loc.L("berretto da notte", "nightcap"),
        "crown" => Loc.L("corona", "crown"),
        _ => ""
    };

    // con l'articolo, per la notifica: "hai ottenuto le cuffie"
    public static string Gift(string id) => id switch
    {
        "gradcap" or "nightcap" or "bowtie" => Loc.L("il ", "a "),
        "crown" => Loc.L("la ", "a "),
        "glasses" => Loc.L("gli ", ""),
        _ => Loc.L("le ", "")
    } + Name(id);

    // quello che la mascotte ha addosso adesso (vuoto = niente): vale solo se il suo trofeo c'è
    public static string Worn
    {
        get
        {
            var st = Settings.Current;
            return st.Gear != "" && st.TrophiesOn && Array.Find(Trophies.All, t => t.Gear == st.Gear) is { } t && Trophies.Has(t.Id) ? st.Gear : "";
        }
    }

    static Path P(string data, string? fill, string? stroke = null, double thick = 0) => new()
    {
        Data = Geometry.Parse(data), Fill = B(fill), Stroke = B(stroke), StrokeThickness = thick,
        StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
    };

    static Brush? B(string? hex) => hex == null ? null : new SolidColorBrush(Theme.TryParse(hex)!.Value);

    // sulla stessa tela 100x100 della mascotte: il corpo va da 22,28 a 78,70 e gli occhi stanno a 40,49 e 60,49
    public static IEnumerable<UIElement> Draw(string id)
    {
        switch (id)
        {
            case "gradcap":
                yield return P("M33,22 V32 Q50,38 67,32 V22 Z", "#2F3E8F");
                yield return P("M50,8 L86,19 L50,30 L14,19 Z", "#4357BD", "#6D80E0", 1);
                yield return P("M50,19 L79,22 V34", null, "#FFC83D", 2);
                yield return P("M76.5,33 H81.5 L82.5,41 H75.5 Z", "#FFC83D");
                break;
            case "glasses":
                var g = P("M31,49 A9,9 0 1 0 49,49 A9,9 0 1 0 31,49 Z M51,49 A9,9 0 1 0 69,49 A9,9 0 1 0 51,49 Z M49,48 Q50,46.5 51,48 M31,47 L23,45 M69,47 L77,45", null, null, 2.4);
                g.SetResourceReference(Shape.StrokeProperty, "MascotEyeBrush");
                yield return g;
                break;
            case "headphones":
                yield return P("M21,46 C17,12 83,12 79,46", null, "#5B616E", 5);
                yield return P("M16,40 H24 V58 H16 Q13,49 16,40 Z", "#FF5FA8", "#FF5FA8", 3);
                yield return P("M76,40 H84 Q87,49 84,58 H76 Z", "#FF5FA8", "#FF5FA8", 3);
                break;
            case "bowtie":
                yield return P("M50,66 L36,59 V74 Z M50,66 L64,59 V74 Z", "#E5484D", "#E5484D", 2.5);
                yield return P("M46.5,62.5 H53.5 V69.5 H46.5 Z", "#B8323A", "#B8323A", 2);
                break;
            case "nightcap":
                yield return P("M26,33 C28,14 50,6 70,12 C82,16 88,28 88,40 C82,32 78,30 74,33 Z", "#5B7BD6");
                yield return P("M44,20 L45.5,23 L48.5,23.5 L46.3,25.6 L46.8,28.6 L44,27.2 L41.2,28.6 L41.7,25.6 L39.5,23.5 L42.5,23 Z M62,16 L63,18 L65,18.3 L63.5,19.7 L63.9,21.7 L62,20.7 L60.1,21.7 L60.5,19.7 L59,18.3 L61,18 Z", "#FFE27A");
                yield return P("M27,33 H73", null, "#E8EDFF", 8);
                yield return P("M83,42 A5,5 0 1 0 93,42 A5,5 0 1 0 83,42 Z", "#E8EDFF");
                break;
            case "crown":
                yield return P("M30,31 L27,12 L39,21 L50,8 L61,21 L73,12 L70,31 Z", "#FFC83D", "#E0A21B", 1.5);
                yield return P("M48,25 A2.2,2.2 0 1 0 52.4,25 A2.2,2.2 0 1 0 48,25 Z", "#E5484D");
                yield return P("M36,26 A1.8,1.8 0 1 0 39.6,26 A1.8,1.8 0 1 0 36,26 Z M60.4,26 A1.8,1.8 0 1 0 64,26 A1.8,1.8 0 1 0 60.4,26 Z", "#3A6BFF");
                break;
        }
    }
}
