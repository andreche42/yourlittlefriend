using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace YourLittleFriend;

// impostazioni dell'utente, salvate in %APPDATA%\yourlittlefriend\settings.json
public class Settings
{
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
    public double? Lat { get; set; }
    public double? Lon { get; set; }
    public string Language { get; set; } = "";   // "it" o "en"
    public string LastVersion { get; set; } = ""; // versione con cui si è aperta l'ultima volta: se cambia si mostra "cosa c'è di nuovo"
    public string Model { get; set; } = Llm.DefaultModel;
    // "porta la tua llm": ollama sul pc oppure un servizio online con la chiave dell'utente
    public string ApiProvider { get; set; } = Providers.Local;
    public string ApiKey { get; set; } = "";
    public string ApiBase { get; set; } = "";     // vuoto = quello del servizio scelto; si può scrivere a mano
    public string ApiModel { get; set; } = "";
    public bool Onboarded { get; set; }
    public bool WebSearch { get; set; } = true;   // l'ia può cercare su internet
    public bool AutoUpdate { get; set; } = true;  // controlla da solo se ci sono aggiornamenti
    // "contami" tra le persone che usano l'app (vedi Count.cs)
    public bool? CountMe { get; set; }            // null = non gliel'ho ancora chiesto
    public string CountId { get; set; } = "";     // il codice a caso che il contatore conosce (vuoto = nessuno)
    public bool Counted { get; set; }             // il contatore l'ha ricevuto
    public string Theme { get; set; } = "dark";
    public string Accent { get; set; } = "";       // colore principale personalizzato (vuoto = quello del tema)
    public string MascotColor { get; set; } = ""; // colore dell'omino personalizzato (vuoto = quello del tema)
    public double Opacity { get; set; } = 1;       // opacità dello sfondo del notch
    public bool Outline { get; set; }              // contorno colorato attorno al notch

    // funzioni attivabili e disattivabili (la home c'è sempre)
    public bool ChatOn { get; set; } = true;
    public bool HolderOn { get; set; } = true;
    public bool AskFileOn { get; set; } = true;
    public bool CalcOn { get; set; } = true;
    public bool TranslateOn { get; set; } = true;
    public bool WikiOn { get; set; } = true;
    public bool WeatherOn { get; set; } = true;
    public bool BeatDance { get; set; } = true;   // l'omino balla a tempo, ascoltando quello che esce dalle casse
    public bool RemindOn { get; set; } = true;    // promemoria: l'omino te li ricorda
    public bool RemindClassic { get; set; }        // i promemoria come prima della 2.3.0: suono di windows e si apre da solo
    public string Ringtone { get; set; } = "bell"; // la suoneria dei promemoria (vedi Alarm.Tunes)

    public bool TrophiesOn { get; set; } = true;  // trofei: si sbloccano usando l'app
    public string Gear { get; set; } = "";        // accessorio della mascotte vinto con un trofeo (vuoto = niente)

    public bool Quiet { get; set; }                 // non disturbare: niente ballo, meteo o reazioni, e l'omino sta fermo
    public bool NightSleep { get; set; } = true;    // di notte l'omino dorme (palpebre, z z z, respiro lento): si può spegnere
    public int HolderKeepDays { get; set; } = 30;   // dopo quanti giorni spariscono le cose nel portafile (0 = 24 ore)

    // calcolatrice
    public bool CalcDeg { get; set; } = true;       // gradi (true) o radianti

    // traduttore: DeepL e/o LibreTranslate
    public string DeepLKey { get; set; } = "";
    public string LibreUrl { get; set; } = "";
    public string LibreKey { get; set; } = "";
    public string TrFrom { get; set; } = "auto";
    public string TrTo { get; set; } = "";

    // aspetto: "notch" (attaccato in alto) oppure "bubble" (bolla volante che si sposta e ricorda dove l'hai lasciata)
    public string Style { get; set; } = "notch";
    public double? NotchX { get; set; }             // centro del notch sullo schermo (vuoto = al centro)
    public double? NotchY { get; set; }             // bordo alto del notch (vuoto = attaccato in alto)
    public double? BubbleX { get; set; }            // centro della bolla sullo schermo
    public double? BubbleY { get; set; }
    public double BubbleSize { get; set; } = 84;

    // dimensione del pannello espanso (si regola trascinando l'angolo in basso a destra)
    public double ExpW { get; set; } = 820;
    public double ExpH { get; set; } = 460;

    // lente di ingrandimento (doppio clic sull'omino): colore della sottolineatura, dimensione e ingrandimento
    public bool LensOn { get; set; } = true;
    public string LensColor { get; set; } = "#FFE600";
    public double LensSize { get; set; } = 380;
    public double LensZoom { get; set; } = 2.5;

    internal static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "yourlittlefriend");
    static string FilePath => Path.Combine(Dir, "settings.json");

    public static Settings Current { get; } = Load();

    static Settings Load()
    {
        Settings s;
        try { s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); } catch { s = new(); }
        if (s.Language != "it" && s.Language != "en")
        {
            // la prima volta vale la lingua scelta nell'installer, altrimenti quella di windows
            string? l = null;
            try { l = Registry.CurrentUser.OpenSubKey(@"Software\yourlittlefriend")?.GetValue("Language") as string; } catch { }
            s.Language = l is "it" or "en" ? l : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it" ? "it" : "en";
        }
        if (string.IsNullOrWhiteSpace(s.Model)) s.Model = Llm.DefaultModel;
        if (!Providers.Known(s.ApiProvider)) s.ApiProvider = Providers.Local;
        return s;
    }

    public void Save() => Write(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));

    // dopo un'importazione i dati nuovi sono già su disco: fino al riavvio nessuno deve scriverci sopra quelli vecchi
    internal static bool Frozen { get; set; }

    // tutti i file di dati dell'app si scrivono da qui
    internal static void Write(string path, string text)
    {
        if (Frozen) return;
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(path, text);
        }
        catch { }
    }
}
