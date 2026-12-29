using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace YourLittleFriend;

public enum TrophyGroup { Chat, Tools, Style, Moments, Secret }

// l'immagine è trophies/<Id>.png. Goal: quante volte serve. Gear: accessorio per la mascotte (vedi Gear.cs), se c'è
public record Trophy(string Id, TrophyGroup Group, string It, string En, string DescIt, string DescEn, int Goal = 1, string Gear = "")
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
    // la coppa del menu, a linee come le altre icone lì accanto
    public const string Cup = "M7.5,4 H16.5 V9 A4.5,4.5 0 0 1 7.5,9 Z M7.5,5.5 H4.2 C4.2,9 5.5,10.6 8,11 M16.5,5.5 H19.8 C19.8,9 18.5,10.6 16,11 M12,13.5 V17.5 M8.5,20 C8.5,18.3 10,17.5 12,17.5 C14,17.5 15.5,18.3 15.5,20 Z";

    public static readonly Trophy[] All =
    {
        new("hello", TrophyGroup.Chat, "Primo ciao", "First hello", "Chatta per la prima volta", "Chat for the first time"),
        new("chatty", TrophyGroup.Chat, "Chiacchierone", "Chatterbox", "Scrivi 100 messaggi in chat", "Send 100 chat messages", 100),
        new("ontime", TrophyGroup.Chat, "Puntuale", "Right on time", "Fatti ricordare qualcosa da un promemoria", "Get reminded of something"),
        new("doer", TrophyGroup.Chat, "Fatto io", "I got this", "Apri un'app chiedendolo in chat", "Open an app by asking in the chat"),
        new("curious", TrophyGroup.Chat, "Curioso", "Curious", "Fai cercare qualcosa sul web alla chat", "Have the chat search the web"),

        new("six7", TrophyGroup.Tools, "Sei sette", "Six seven", "Fai uscire 67 o 69 dalla calcolatrice", "Get 67 or 69 on the calculator"),
        new("math", TrophyGroup.Tools, "Matematico", "Mathematician", "Fai 100 calcoli", "Do 100 calculations", 100, "gradcap"),
        new("polyglot", TrophyGroup.Tools, "Poliglotta", "Polyglot", "Traduci in 5 lingue diverse", "Translate into 5 different languages", 5),
        new("wiki", TrophyGroup.Tools, "Enciclopedia", "Encyclopedia", "Leggi 25 articoli diversi di Wikipedia", "Read 25 different Wikipedia articles", 25, "glasses"),
        new("snoop", TrophyGroup.Tools, "Ficcanaso", "Snoop", "Usa la lente di ingrandimento", "Use the magnifier"),
        new("stock", TrophyGroup.Tools, "Magazziniere", "Warehouse keeper", "Metti 50 cose nel portafile", "Put 50 things in the file holder", 50),
        new("clean", TrophyGroup.Tools, "Pulizie", "Spring cleaning", "Svuota il portafile", "Empty the file holder"),
        new("remember", TrophyGroup.Tools, "Non mi scordo", "I won't forget", "Crea 10 promemoria", "Create 10 reminders", 10),

        new("dj", TrophyGroup.Style, "DJ", "DJ", "Ascolta 100 canzoni", "Listen to 100 songs", 100, "headphones"),
        new("stylist", TrophyGroup.Style, "Stilista", "Stylist", "Cambia tema", "Change the theme", 1, "bowtie"),
        new("bubble", TrophyGroup.Style, "Bolla!", "Bubble!", "Trasforma il notch in una bolla", "Turn the notch into a bubble"),
        new("mover", TrophyGroup.Style, "Trasloco", "Moving day", "Sposta il notch o la bolla da un'altra parte", "Move the notch or the bubble somewhere else"),

        new("rain", TrophyGroup.Moments, "Sotto l'ombrello", "Under the umbrella", "Apri l'app mentre piove", "Open the app while it's raining"),
        new("snow", TrophyGroup.Moments, "Fiocchi", "Snowflakes", "Apri l'app mentre nevica", "Open the app while it's snowing"),
        new("owl", TrophyGroup.Moments, "Nottambulo", "Night owl", "Apri l'app all'una di notte", "Open the app at 1 in the morning", 1, "nightcap"),
        new("early", TrophyGroup.Moments, "Mattiniero", "Early bird", "Apri l'app tra le 5 e le 8 di mattina", "Open the app between 5 and 8 in the morning"),

        new("xmas", TrophyGroup.Secret, "Buon Natale", "Merry Christmas", "Apri l'app il giorno di Natale", "Open the app on Christmas Day"),
        new("hush", TrophyGroup.Secret, "Zitto e buono", "Hush now", "Lascia acceso Non disturbare per un'ora", "Keep Do not disturb on for an hour"),
        new("loyal", TrophyGroup.Secret, "Fedele", "Loyal", "Usa l'app in 30 giorni diversi", "Use the app on 30 different days", 30, "crown"),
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
        if (now.Hour == 1) Add("owl");
        if (now.Hour is >= 5 and < 8) Add("early");
        if (now is { Month: 12, Day: 25 }) Add("xmas");
        if (sky is WeatherKind.Rain or WeatherKind.Storm) Add("rain");
        if (sky == WeatherKind.Snow) Add("snow");
    }

    // ---- immagini ----
    static Uri Pic(string name) => new($"pack://application:,,,/YourLittleFriend;component/trophies/{name}.png");

    // l'immagine del trofeo: a colori se ce l'hai, grigia se no. dei segreti si vede solo un punto di domanda
    public static FrameworkElement Badge(Trophy t, double size, bool won)
    {
        var b = new BitmapImage();
        b.BeginInit();
        b.CacheOption = BitmapCacheOption.OnLoad;
        b.DecodePixelWidth = (int)(size * 2);   // basta anche con lo schermo ingrandito al 200%
        b.UriSource = Pic(!won && t.Secret ? "secret" : t.Id);
        b.EndInit();
        b.Freeze();
        var img = new Image { Source = won ? b : Gray(b), Width = size, Height = size, Opacity = won ? 1 : .5 };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        return img;
    }

    static BitmapSource Gray(BitmapSource src)
    {
        var c = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
        int stride = c.PixelWidth * 4;
        var px = new byte[stride * c.PixelHeight];
        c.CopyPixels(px, stride, 0);
        for (int i = 0; i < px.Length; i += 4) px[i] = px[i + 1] = px[i + 2] = (byte)((px[i] * 29 + px[i + 1] * 150 + px[i + 2] * 77) >> 8);
        var g = BitmapSource.Create(c.PixelWidth, c.PixelHeight, 96, 96, PixelFormats.Bgra32, null, px, stride);
        g.Freeze();
        return g;
    }

    // la stessa immagine su disco: windows nelle notifiche vuole un file
    public static string? BadgeFile(Trophy t)
    {
        try
        {
            var file = Path.Combine(Settings.Dir, "toast", $"trofeo-{t.Id}.png");
            if (File.Exists(file)) return file;
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var from = Application.GetResourceStream(Pic(t.Id)).Stream;
            using var to = File.Create(file);
            from.CopyTo(to);
            return file;
        }
        catch { return null; }
    }
}
