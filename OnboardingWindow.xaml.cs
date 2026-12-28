using System.ComponentModel;
using System.Windows;

namespace YourLittleFriend;

// primo avvio: nome, dati di prima da importare (se ci sono), città (si può saltare) e installazione guidata di ollama + modello, e se vuole farsi contare
public partial class OnboardingWindow : Window
{
    int page;
    Settings? imported;   // le impostazioni arrivate dal file: sono già su disco, valgono dal riavvio

    // sono stati importati dei dati: l'app deve ripartire per leggerli
    public bool Imported => imported != null;

    public OnboardingWindow()
    {
        InitializeComponent();
        T0.Text = Loc.L("Ciao! Sono il tuo piccolo amico che vive nel notch del PC. Come ti chiami?", "Hi! I'm your little friend living in your PC's notch. What's your name?");
        T1.Text = Loc.L("Hai già usato YourLittleFriend e hai esportato i tuoi dati? Se li importi ritrovi impostazioni, trofei, promemoria, portafile e calcoli.",
                        "Have you used YourLittleFriend before and exported your data? Import it to get back your settings, trophies, reminders, file holder and calculations.");
        T1Hint.Text = Loc.L("Serve il file .zip che si salva da Impostazioni → Generale → Esporta. Puoi importarlo anche più tardi, sempre da lì.",
                            "You need the .zip file saved from Settings → General → Export. You can also import it later, from the same place.");
        T2.Text = Loc.L("Dove vivi? Mi serve per dirti che tempo fa. Puoi anche saltare questo passaggio.", "Where do you live? I need it to tell you the weather. You can skip this step.");
        Ai.Finished += _ => GoTo(4);
        Api.Ready += () => GoTo(4);
        RLocal.Content = Loc.L("IA sul mio PC (Ollama)", "AI on my PC (Ollama)");
        RApi.Content = Loc.L("IA online con la mia chiave", "Online AI with my key");
        RLocal.Checked += (_, _) => Mode(false);
        RApi.Checked += (_, _) => Mode(true);
        Mode(false);
        GoTo(0);
        Loaded += (_, _) => NameIn.Focus();
    }

    // due strade per l'ia: il modello che gira sul pc oppure un servizio online con la chiave dell'utente
    void Mode(bool api)
    {
        Ai.Visibility = api ? Visibility.Collapsed : Visibility.Visible;
        Api.Visibility = api ? Visibility.Visible : Visibility.Collapsed;
    }

    void GoTo(int p)
    {
        page = p;
        P0.Visibility = p == 0 ? Visibility.Visible : Visibility.Collapsed;
        P1.Visibility = p == 1 ? Visibility.Visible : Visibility.Collapsed;
        P2.Visibility = p == 2 ? Visibility.Visible : Visibility.Collapsed;
        P3.Visibility = p == 3 ? Visibility.Visible : Visibility.Collapsed;
        P4.Visibility = p == 4 ? Visibility.Visible : Visibility.Collapsed;
        P5.Visibility = p == 5 ? Visibility.Visible : Visibility.Collapsed;
        BNext.Visibility = p == 3 ? Visibility.Collapsed : Visibility.Visible;
        BSkip.Visibility = p is 1 or 2 or 3 or 4 ? Visibility.Visible : Visibility.Collapsed;
        switch (p)
        {
            case 0: Heading.Text = Loc.L("Benvenuto!", "Welcome!"); BNext.Content = Loc.L("Avanti", "Next"); break;
            case 1: Heading.Text = Loc.L("I tuoi dati", "Your data"); BNext.Content = Loc.L("Importa…", "Import…"); BSkip.Content = Loc.L("No, vai avanti", "No, go on"); break;
            case 2: Heading.Text = Loc.L("Il meteo", "The weather"); BNext.Content = Loc.L("Avanti", "Next"); BSkip.Content = Loc.L("Salta", "Skip"); CityIn.Focus(); break;
            case 3: Heading.Text = Loc.L("Il mio cervello", "My brain"); BSkip.Content = Loc.L("Salta per ora", "Skip for now"); break;
            case 4: Heading.Text = Loc.L("Un'ultima cosa", "One last thing"); T4.Text = Count.Title + "\n\n" + Count.Text; BNext.Content = Count.Yes; BSkip.Content = Count.No; break;
            case 5 when imported != null:
                Heading.Text = Loc.L("Bentornato!", "Welcome back!");
                T5.Text = Loc.L($"Ecco fatto, {imported.Name}! Ho rimesso a posto i tuoi dati. Passa il mouse sul notch in alto per aprirmi.",
                                $"That's it, {imported.Name}! Your data is back in place. Hover over the notch at the top to open me.");
                if (NoAi(imported))
                    T5.Text += Loc.L("\n\nSu questo PC l'IA va ancora preparata: lo fai dalle impostazioni (⚙) → Intelligenza artificiale.",
                                     "\n\nThe AI still needs to be set up on this PC: do it from the settings (⚙) → Artificial intelligence.");
                BNext.Content = Loc.L("Iniziamo!", "Let's go!");
                break;
            case 5:
                Heading.Text = Loc.L("Tutto pronto!", "All set!");
                T5.Text = Loc.L($"Ecco fatto, {Settings.Current.Name}! Passa il mouse sul notch in alto per aprirmi. Puoi cambiare tutto dalle impostazioni (⚙).",
                                $"That's it, {Settings.Current.Name}! Hover over the notch at the top to open me. You can change everything in the settings (⚙).");
                BNext.Content = Loc.L("Iniziamo!", "Let's go!");
                break;
        }
    }

    // il file non porta con sé ollama, né le chiavi se non lo si è chiesto: su un pc nuovo l'ia può mancare
    static bool NoAi(Settings st) => st.ChatOn && (st.ApiProvider == Providers.Local
        ? !Ollama.IsInstalled
        : Providers.Get(st.ApiProvider).NeedsKey && string.IsNullOrWhiteSpace(st.ApiKey));

    void Import()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = Loc.L("Dati di YourLittleFriend|*.zip", "YourLittleFriend data|*.zip") };
        if (d.ShowDialog(this) != true) return;
        ImportStatus.Text = "";
        try
        {
            var data = DataFile.Read(d.FileName);
            Settings.Current.Save();   // al primo avvio il file delle impostazioni può non esserci ancora, e la copia di sicurezza parte da lì
            // nome e lingua si sono appena scelti: valgono più di quelli del file
            imported = DataFile.Apply(data, st =>
            {
                if (NameIn.Text.Trim() != "" || st.Name == "") st.Name = Settings.Current.Name;
                st.Language = Settings.Current.Language;
            });
            GoTo(5);
        }
        catch (Exception ex) { ImportStatus.Text = ex.Message; }
    }

    async void Next_Click(object s, RoutedEventArgs e)
    {
        var st = Settings.Current;
        switch (page)
        {
            case 0:
                st.Name = NameIn.Text.Trim();
                if (st.Name == "") st.Name = Loc.L("amico", "friend");
                GoTo(1);
                break;
            case 1: Import(); break;
            case 2:
                var city = CityIn.Text.Trim();
                if (city == "") { GoTo(3); break; }
                BNext.IsEnabled = false;
                CityStatus.Text = Loc.L("Cerco…", "Searching…");
                var g = await Geo.Find(city);
                BNext.IsEnabled = true;
                if (g == null) { CityStatus.Text = Loc.L("Non trovo questa città (o sei offline). Riprova o salta.", "I can't find this city (or you're offline). Try again or skip."); break; }
                (st.City, st.Lat, st.Lon) = (g.Value.Name, g.Value.Lat, g.Value.Lon);
                CityStatus.Text = "";
                GoTo(3);
                break;
            case 4: st.CountMe = true; GoTo(5); break;
            case 5 when Imported: DialogResult = true; break;   // è già tutto su disco
            case 5:
                if (RApi.IsChecked == true) { st.ApiProvider = Api.SelectedId; Api.Apply(); }
                st.Onboarded = true;
                st.Save();
                DialogResult = true;
                break;
        }
    }

    void Skip_Click(object s, RoutedEventArgs e)
    {
        if (page == 4) Settings.Current.CountMe = false;
        GoTo(page + 1);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        Ai.Abort();
        if (DialogResult != true) Settings.Current.Save();   // se chiudi a metà ti rifaccio le domande al prossimo avvio
        base.OnClosing(e);
    }
}
