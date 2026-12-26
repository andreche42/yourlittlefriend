using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace YourLittleFriend;

public enum TrophyGroup { Chat, Tools, Style, Moments, Secret }

// Icon: disegno a linee su una griglia 24x24. Goal: quante volte serve. Gear: accessorio per la mascotte (vedi Gear.cs), se c'è
public record Trophy(string Id, TrophyGroup Group, string Icon, string It, string En, string DescIt, string DescEn, int Goal = 1, string Gear = "")
{
    public string Name => Loc.L(It, En);
    public string Desc => Loc.L(DescIt, DescEn);
    public bool Secret => Group == TrophyGroup.Secret;
}

public sealed class TrophyState
{
    public Dictionary<string, DateTime> Won { get; set; } = new();
    public Dictionary<string, int> Count { get; set; } = new();
    public Dictionary<string, List<string>> Seen { get; set; } = new();   // per i trofei che contano cose diverse fra loro (lingue, articoli)
    public string LastDay { get; set; } = "";
}

// i trofei. stanno in %APPDATA%\yourlittlefriend\trophies.json. chi li fa vedere (notifica, mascotte) ascolta Unlocked
public static class Trophies
{
    const string Circle = "M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3 Z ";
    public const string Cup = "M7.5,4 H16.5 V9 A4.5,4.5 0 0 1 7.5,9 Z M7.5,5.5 H4.2 C4.2,9 5.5,10.6 8,11 M16.5,5.5 H19.8 C19.8,9 18.5,10.6 16,11 M12,13.5 V17.5 M8.5,20 C8.5,18.3 10,17.5 12,17.5 C14,17.5 15.5,18.3 15.5,20 Z";

    public static readonly Trophy[] All =
    {
        new("hello", TrophyGroup.Chat, "M4,4 H20 V16 H11 L7,20 V16 H4 Z M9,8 V9 M15,8 V9 M8.8,11.5 Q12,14.5 15.2,11.5", "Primo ciao", "First hello", "Chatta per la prima volta", "Chat for the first time"),
        new("chatty", TrophyGroup.Chat, "M3,4 H15 V12 H8.5 L5.5,15 V12 H3 Z M18,8 H21 V17 H19 V20 L16,17 H10.5 V15.5", "Chiacchierone", "Chatterbox", "Scrivi 100 messaggi in chat", "Send 100 chat messages", 100),
        new("ontime", TrophyGroup.Chat, "M5,17 H19 C17.5,15.5 17,14 17,11 A5,5 0 0 0 7,11 C7,14 6.5,15.5 5,17 Z M10,20 Q12,21.5 14,20 M12,3.5 V6", "Puntuale", "Right on time", "Fatti ricordare qualcosa da un promemoria", "Get reminded of something"),
        new("doer", TrophyGroup.Chat, "M12,3 C16,6 16.5,11 15,15 H9 C7.5,11 8,6 12,3 Z M8.2,11.5 L5.5,14.5 V18 L9,15 M15.8,11.5 L18.5,14.5 V18 L15,15 M12,18 V21 M12,8.5 V9", "Fatto io", "I got this", "Apri un'app chiedendolo in chat", "Open an app by asking in the chat"),
        new("curious", TrophyGroup.Chat, Circle + "M3,12 H21 M12,3 C7.5,8 7.5,16 12,21 C16.5,16 16.5,8 12,3", "Curioso", "Curious", "Fai cercare qualcosa sul web alla chat", "Have the chat search the web"),

        new("six7", TrophyGroup.Tools, "M9.5,6 C6,8 4.5,11 4.5,14.5 A3.2,3.2 0 1 0 10.9,14.5 A3.2,3.2 0 0 0 4.7,13.5 M13.5,6.5 H20 L15.8,17.7", "Sei sette", "Six seven", "Fai uscire 67 o 69 dalla calcolatrice", "Get 67 or 69 on the calculator"),
        new("math", TrophyGroup.Tools, "M6,3 H18 V21 H6 Z M9,7 H15 M9,12 H9.1 M12,12 H12.1 M15,12 H15.1 M9,16.5 H9.1 M12,16.5 H12.1 M15,16.5 H15.1", "Matematico", "Mathematician", "Fai 100 calcoli", "Do 100 calculations", 100, "gradcap"),
        new("polyglot", TrophyGroup.Tools, "M3,6 H12 M7.5,4 V6 M10,6 C9,10 6.5,12.5 3.5,14 M5,9 C6,11.5 8,13 10,14 M12.5,20 L16.5,10 L20.5,20 M14,17 H19", "Poliglotta", "Polyglot", "Traduci in 5 lingue diverse", "Translate into 5 different languages", 5),
        new("wiki", TrophyGroup.Tools, "M12,6 C9.5,4.5 6.5,4.5 3,5.5 V18.5 C6.5,17.5 9.5,17.5 12,19 C14.5,17.5 17.5,17.5 21,18.5 V5.5 C17.5,4.5 14.5,4.5 12,6 Z M12,6 V19", "Enciclopedia", "Encyclopedia", "Leggi 25 articoli diversi di Wikipedia", "Read 25 different Wikipedia articles", 25, "glasses"),
        new("snoop", TrophyGroup.Tools, "M10.5,4 A6.5,6.5 0 1 0 10.5,17 A6.5,6.5 0 1 0 10.5,4 Z M15.2,15.2 L20.5,20.5 M7.5,10.5 A3,3 0 0 1 10.5,7.5", "Ficcanaso", "Snoop", "Usa la lente di ingrandimento", "Use the magnifier"),
        new("stock", TrophyGroup.Tools, "M4,8 L12,4 L20,8 V17 L12,21 L4,17 Z M4,8 L12,12 L20,8 M12,12 V21 M8,6 L16,10", "Magazziniere", "Warehouse keeper", "Metti 50 cose nel portafile", "Put 50 things in the file holder", 50),
        new("clean", TrophyGroup.Tools, "M5,7 H19 M9,7 V4 H15 V7 M7,7 L8,20 H16 L17,7 M10.5,11 V16 M13.5,11 V16", "Pulizie", "Spring cleaning", "Svuota il portafile", "Empty the file holder"),
        new("remember", TrophyGroup.Tools, "M5,4 H19 V20 H5 Z M8,9 L9.3,10.3 L11.5,8 M14,9.2 H16 M8,15 L9.3,16.3 L11.5,14 M14,15.2 H16", "Non mi scordo", "I won't forget", "Crea 10 promemoria", "Create 10 reminders", 10),

        new("dj", TrophyGroup.Style, Circle + "M12,9.8 A2.2,2.2 0 1 0 12,14.2 A2.2,2.2 0 1 0 12,9.8 Z M6.5,12 A5.5,5.5 0 0 1 12,6.5 M17.5,12 A5.5,5.5 0 0 1 12,17.5", "DJ", "DJ", "Ascolta 100 canzoni", "Listen to 100 songs", 100, "headphones"),
        new("stylist", TrophyGroup.Style, "M12,3 A9,9 0 1 0 12,21 C14,21 13.8,19.2 13,18 C12.2,16.5 13.3,15 15,15 H18 C20,15 21,13.5 21,12 A9,9 0 0 0 12,3 Z M7.5,12.5 H7.6 M9,8 H9.1 M14,7 H14.1 M17.3,10.5 H17.4", "Stilista", "Stylist", "Cambia tema", "Change the theme", 1, "bowtie"),
        new("bubble", TrophyGroup.Style, "M13.5,6 A7,7 0 1 0 13.5,20 A7,7 0 1 0 13.5,6 Z M10,12.5 A4,4 0 0 1 13,9.5 M5,3.5 A2,2 0 1 0 5,7.5 A2,2 0 1 0 5,3.5 Z", "Bolla!", "Bubble!", "Trasforma il notch in una bolla", "Turn the notch into a bubble"),
        new("mover", TrophyGroup.Style, "M12,3 V21 M3,12 H21 M9.5,5.5 L12,3 L14.5,5.5 M9.5,18.5 L12,21 L14.5,18.5 M5.5,9.5 L3,12 L5.5,14.5 M18.5,9.5 L21,12 L18.5,14.5", "Trasloco", "Moving day", "Sposta il notch o la bolla da un'altra parte", "Move the notch or the bubble somewhere else"),

        new("rain", TrophyGroup.Moments, "M3,12 A9,8 0 0 1 21,12 Q18,10 15,12 Q12,10 9,12 Q6,10 3,12 Z M12,11.5 V18.5 A2,2 0 0 1 8,18.5 M12,4 V2.8", "Sotto l'ombrello", "Under the umbrella", "Apri l'app mentre piove", "Open the app while it's raining"),
        new("snow", TrophyGroup.Moments, "M12,3 V21 M4.2,7.5 L19.8,16.5 M19.8,7.5 L4.2,16.5 M9.8,4.5 L12,6.7 L14.2,4.5 M9.8,19.5 L12,17.3 L14.2,19.5", "Fiocchi", "Snowflakes", "Apri l'app mentre nevica", "Open the app while it's snowing"),
        new("owl", TrophyGroup.Moments, "M19.5,14.5 A8,8 0 1 1 9.5,4.5 A6.5,6.5 0 0 0 19.5,14.5 Z M17,4 V8 M15,6 H19", "Nottambulo", "Night owl", "Apri l'app alle 3 di notte", "Open the app at 3 in the morning", 1, "nightcap"),
        new("early", TrophyGroup.Moments, "M3,18 H21 M6.5,18 A5.5,5.5 0 0 1 17.5,18 M12,5.5 V8.5 M4,10.5 L6.2,12.3 M20,10.5 L17.8,12.3 M8,21 H16", "Mattiniero", "Early bird", "Apri l'app prima delle 6 (dalle 4 in poi)", "Open the app before 6 am (from 4 on)"),

        new("xmas", TrophyGroup.Secret, "M12,3 L17,10 H14.5 L19,17 H5 L9.5,10 H7 Z M12,17 V21", "Buon Natale", "Merry Christmas", "Apri l'app il giorno di Natale", "Open the app on Christmas Day"),
        new("hush", TrophyGroup.Secret, Circle + "M9,9 V10 M15,9 V10 M8,15 H16 M10,13.8 V16.2 M12,13.8 V16.2 M14,13.8 V16.2", "Zitto e buono", "Hush now", "Lascia acceso Non disturbare per un'ora", "Keep Do not disturb on for an hour"),
        new("loyal", TrophyGroup.Secret, "M12,20 C5,15 3,11.5 3,8.5 A4.6,4.6 0 0 1 12,7 A4.6,4.6 0 0 1 21,8.5 C21,11.5 19,15 12,20 Z", "Fedele", "Loyal", "Usa l'app in 30 giorni diversi", "Use the app on 30 different days", 30, "crown"),
    };

    static string FilePath => Path.Combine(Settings.Dir, "trophies.json");
    static readonly TrophyState state = Load();

    public static event Action<Trophy>? Unlocked;

    public static Trophy? Find(string id) => Array.Find(All, t => t.Id == id);
    public static bool Has(string id) => state.Won.ContainsKey(id);
    public static DateTime? When(string id) => state.Won.TryGetValue(id, out var d) ? d : null;
    public static int WonCount => All.Count(t => Has(t.Id));

    public static int Progress(Trophy t) =>
        Has(t.Id) ? t.Goal : state.Seen.TryGetValue(t.Id, out var s) ? s.Count : state.Count.GetValueOrDefault(t.Id);

    static TrophyState Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<TrophyState>(File.ReadAllText(FilePath)) ?? new();
            s.Won ??= new(); s.Count ??= new(); s.Seen ??= new(); s.LastDay ??= "";
            return s;
        }
        catch { return new(); }
    }

    static void Save() => Settings.Write(FilePath, JsonSerializer.Serialize(state));

    // è successa una cosa che conta per questo trofeo. con i trofei spenti non si conta niente
    public static void Add(string id, int n = 1)
    {
        if (!Settings.Current.TrophiesOn || Has(id) || n <= 0 || Find(id) is not { } t) return;
        int now = state.Count[id] = state.Count.GetValueOrDefault(id) + n;
        if (now >= t.Goal) Win(t); else Save();
    }

    // come Add, ma la stessa cosa (una lingua, un articolo) vale una volta sola
    public static void AddNew(string id, string what)
    {
        if (!Settings.Current.TrophiesOn || Has(id) || Find(id) is not { } t) return;
        if (!state.Seen.TryGetValue(id, out var seen)) state.Seen[id] = seen = new();
        if (seen.Contains(what)) return;
        seen.Add(what);
        if (seen.Count >= t.Goal) Win(t); else Save();
    }

    static void Win(Trophy t)
    {
        state.Won[t.Id] = DateTime.Now;
        state.Count.Remove(t.Id);   // i conteggi non servono più
        state.Seen.Remove(t.Id);
        Save();
        Unlocked?.Invoke(t);
    }

    // si è aperto il notch: giorno, ora e tempo che fa
    public static void Opened(DateTime now, WeatherKind? sky)
    {
        if (!Settings.Current.TrophiesOn) return;
        var day = now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (state.LastDay != day) { state.LastDay = day; Add("loyal"); }
        if (now.Hour == 3) Add("owl");
        if (now.Hour is 4 or 5) Add("early");
        if (now is { Month: 12, Day: 25 }) Add("xmas");
        if (sky is WeatherKind.Rain or WeatherKind.Storm) Add("rain");
        if (sky == WeatherKind.Snow) Add("snow");
    }

    // ---- disegno ----
    static string ColorOf(TrophyGroup g) => g switch
    {
        TrophyGroup.Chat => "#3A6BFF", TrophyGroup.Tools => "#1F9D6B", TrophyGroup.Style => "#A44DE0", TrophyGroup.Moments => "#1C8FB5", _ => "#D08A12"
    };

    // il tondo con l'icona: colorato se ce l'hai, spento se no. dei segreti si vede solo un punto di domanda
    public static FrameworkElement Badge(Trophy t, double size, bool won)
    {
        var pic = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(!won && t.Secret ? "M8.5,8.5 A3.5,3.5 0 1 1 13.5,12 Q12,12.8 12,14.5 M12,18 V18.1" : t.Icon),
            StrokeThickness = 1.7, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
        };
        var disc = new Ellipse();
        if (won)
        {
            pic.Stroke = Brushes.White;
            disc.Fill = new SolidColorBrush(Theme.TryParse(ColorOf(t.Group))!.Value);
        }
        else
        {
            pic.SetResourceReference(Shape.StrokeProperty, "FgDimBrush");
            disc.SetResourceReference(Shape.FillProperty, "PanelBrush");
        }
        var canvas = new Canvas { Width = 24, Height = 24, Children = { pic } };
        return new Grid
        {
            Width = size, Height = size,
            Children = { disc, new Viewbox { Width = size * .6, Height = size * .6, Child = canvas } }
        };
    }

    // la stessa icona come immagine: windows nelle notifiche vuole un file
    public static string? BadgeFile(Trophy t)
    {
        try
        {
            var file = Path.Combine(Settings.Dir, "toast", t.Id + ".png");
            if (File.Exists(file)) return file;
            const int px = 128;
            var el = Badge(t, px, true);
            el.Measure(new Size(px, px));
            el.Arrange(new Rect(0, 0, px, px));
            el.UpdateLayout();
            var bmp = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(el);
            var enc = new PngBitmapEncoder { Frames = { BitmapFrame.Create(bmp) } };
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var s = File.Create(file);
            enc.Save(s);
            return file;
        }
        catch { return null; }
    }
}
