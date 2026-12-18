using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace YourLittleFriend;

public partial class SettingsWindow : Window
{
    public bool LanguageChanged { get; private set; }

    readonly (string Theme, string Accent, string Mascot, double Opacity, bool Outline) snap;   // per tornare indietro se annulli
    readonly string snapApi;                                                                   // idem per l'ia scelta
    readonly List<(Preset P, Border Tile)> presetTiles = new();
    bool syncing;

    public SettingsWindow()
    {
        InitializeComponent();
        var st = Settings.Current;
        Title = Loc.L("Impostazioni", "Settings");
        HTitle.Text = Title;
        LName.Text = Loc.L("Il tuo nome", "Your name");
        LCity.Text = Loc.L("Città per il meteo (vuoto = nessun meteo)", "City for the weather (empty = no weather)");
        LLang.Text = Loc.L("Lingua (l'app si riavvia)", "Language (the app restarts)");
        LModel.Text = Loc.L("Intelligenza artificiale", "Artificial intelligence");
        BChange.Content = Loc.L("Cambia modello / installa Ollama", "Change model / install Ollama");
        AutoStart.Content = Loc.L($"Avvia {Actions.AppName} all'avvio del PC", $"Start {Actions.AppName} when the PC starts");
        VersionText.Text = $"{Actions.AppName} {App.Version}";
        BUninstall.Content = Loc.L($"Disinstalla {Actions.AppName}", $"Uninstall {Actions.AppName}");
        BCancel.Content = Loc.L("Annulla", "Cancel");
        BSave.Content = Loc.L("Salva", "Save");

        snap = (st.Theme, st.Accent, st.MascotColor, st.Opacity, st.Outline);
        snapApi = st.ApiProvider;
        LLook.Text = Loc.L("Aspetto", "Look");
        LAccent.Text = Loc.L("Colore principale", "Accent color");
        LMascot.Text = Loc.L("Colore dell'omino", "Mascot color");
        LOpacity.Text = Loc.L("Trasparenza del notch", "Notch transparency");
        OutlineCb.Content = Loc.L("Contorno colorato attorno al notch", "Colored outline around the notch");
        BResetLook.Content = Loc.L("Ripristina aspetto", "Reset look");
        WebCb.Content = Loc.L("Permetti all'IA di cercare sul web (le domande vanno su DuckDuckGo/Wikipedia)", "Let the AI search the web (queries go to DuckDuckGo/Wikipedia)");
        WebCb.IsChecked = st.WebSearch;
        UpdCb.Content = Loc.L("Controlla da solo se ci sono aggiornamenti (qualche minuto dopo l'avvio)", "Check for updates on its own (a few minutes after start)");
        UpdCb.IsChecked = st.AutoUpdate;
        BuildLook();

        // forma (notch o bolla)
        LStyle.Text = Loc.L("Forma", "Shape");
        RNotch.Content = Loc.L("Notch (attaccato in alto)", "Notch (attached on top)");
        RBubble.Content = Loc.L("Bolla volante", "Floating bubble");
        RNotch.IsChecked = st.Style != "bubble";
        RBubble.IsChecked = st.Style == "bubble";
        LBubbleSize.Text = Loc.L("Dimensione della bolla (puoi anche usare Ctrl + rotella sulla bolla)", "Bubble size (you can also use Ctrl + wheel on the bubble)");
        BubbleSl.Value = Math.Clamp(st.BubbleSize, 48, 150);
        LMoveNote.Text = Loc.L("Per spostare YourLittleFriend tieni premuto in uno spazio vuoto e trascina: la posizione si ricorda. Il notch si attacca da solo al centro e al bordo alto.",
                               "To move YourLittleFriend, press and hold on an empty spot and drag: the position is remembered. The notch snaps to the center and to the top edge by itself.");
        BResetPos.Content = Loc.L("Riporta notch e bolla nella posizione iniziale", "Move the notch and the bubble back to their default position");
        void ShowBubbleOpts() => BubbleOpts.Visibility = RBubble.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        RNotch.Checked += (_, _) => ShowBubbleOpts();
        RBubble.Checked += (_, _) => ShowBubbleOpts();
        ShowBubbleOpts();

        // lente di ingrandimento
        LLens.Text = Loc.L("Lente di ingrandimento", "Magnifying glass");
        LensCb.Content = Loc.L("Attiva la lente (doppio clic sull'omino)", "Turn the magnifier on (double-click the mascot)");
        LLensNote.Text = Loc.L("Doppio clic sull'omino: diventa una lente che segue il cursore e ingrandisce lo schermo. Tieni premuto per sottolineare, rotella per cambiare l'ingrandimento, doppio clic (o clic destro) per toglierla.",
                               "Double-click the mascot: it becomes a lens that follows the cursor and magnifies the screen. Hold the button to underline, use the wheel to change the zoom, double-click (or right-click) to remove it.");
        LLensColor.Text = Loc.L("Colore della sottolineatura", "Underline color");
        LLensSize.Text = Loc.L("Dimensione della lente", "Lens size");
        LLensZoom.Text = Loc.L("Ingrandimento", "Zoom");
        LensCb.IsChecked = st.LensOn;
        LensHex.Text = st.LensColor;
        LensSizeSl.Value = Math.Clamp(st.LensSize, 200, 700);
        LensZoomSl.Value = Math.Clamp(st.LensZoom, 1.5, 6);
        foreach (var hex in new[] { "#FFE600", "#FFB020", "#9BE564", "#FF7AC6", "#4DD2FF", "#FF5C5C" })
            LensSw.Children.Add(Swatch(hex, () => LensHex.Text = hex));

        // funzioni
        LFeat.Text = Loc.L("Funzioni (la home c'è sempre)", "Features (home is always on)");
        FChat.Content = Loc.L("💬 Chat con l'IA", "💬 AI chat");
        FHolder.Content = Loc.L("Portafile: file e testo da trascinare", "File holder: drag files and text in and out");
        FAsk.Content = Loc.L("+  Chiedi su un file", "+  Ask about a file");
        FCalc.Content = Loc.L("Calcolatrice con cronologia", "Calculator with history");
        FTr.Content = Loc.L("Traduttore", "Translator");
        FWiki.Content = Loc.L("Wikipedia", "Wikipedia");
        FWeather.Content = Loc.L("Meteo nella home", "Weather on the home");
        FBeat.Content = Loc.L("L'omino balla a tempo (ascolta quello che esce dalle casse)", "The little guy dances on the beat (listens to what comes out of the speakers)");
        FChat.IsChecked = st.ChatOn; FHolder.IsChecked = st.HolderOn; FAsk.IsChecked = st.AskFileOn;
        FCalc.IsChecked = st.CalcOn; FTr.IsChecked = st.TranslateOn; FWiki.IsChecked = st.WikiOn; FWeather.IsChecked = st.WeatherOn;
        FBeat.IsChecked = st.BeatDance;
        FRemind.Content = Loc.L("⏰ Promemoria (l'omino te li ricorda)", "⏰ Reminders (the little guy reminds you)");
        FRemind.IsChecked = st.RemindOn;
        FSleep.Content = Loc.L("L'omino dorme di notte, dalle 21:30 alle 6 (palpebre abbassate e z z z)", "The little guy sleeps at night, from 21:30 to 6 (closed lids and z z z)");
        FSleep.IsChecked = st.NightSleep;
        LKeep.Text = Loc.L("Portafile e clipboard: cancella dopo", "File holder and clipboard: clear after");
        K24.Content = Loc.L("24 ore", "24 hours");
        K7.Content = Loc.L("7 giorni", "7 days");
        K30.Content = Loc.L("30 giorni", "30 days");
        K24.IsChecked = st.HolderKeepDays <= 0;
        K7.IsChecked = st.HolderKeepDays == 7;
        K30.IsChecked = K24.IsChecked != true && K7.IsChecked != true;
        LKeepNote.Text = Loc.L("Vale per tutto quello che finisce nel portafile, compreso quello che copi. Le immagini copiate vengono cancellate anche dal disco.",
                               "Applies to everything that goes into the file holder, including what you copy. Copied images are deleted from disk too.");

        // traduttore
        LTr.Text = Loc.L("Traduttore", "Translator");
        TrNote.Text = Loc.L("Puoi usare DeepL, LibreTranslate o entrambi (si prova prima DeepL). Le chiavi restano sul tuo PC e non vengono condivise con nessun altro.",
                            "You can use DeepL, LibreTranslate or both (DeepL is tried first). Keys stay on your PC and are not shared with anyone.");
        LDeepL.Text = Loc.L("Chiave API di DeepL (le chiavi gratuite finiscono con :fx)", "DeepL API key (free keys end with :fx)");
        LLibre.Text = Loc.L("Indirizzo del server LibreTranslate (es. https://libretranslate.tuo-sito.it)", "LibreTranslate server address (e.g. https://libretranslate.your-site.com)");
        LLibreKey.Text = Loc.L("Chiave API di LibreTranslate (se il server la richiede)", "LibreTranslate API key (if the server requires one)");
        DeepLIn.Text = st.DeepLKey;
        LibreUrlIn.Text = st.LibreUrl;
        LibreKeyIn.Text = st.LibreKey;

        NameIn.Text = st.Name;
        CityIn.Text = st.City;
        RIt.IsChecked = st.Language == "it";
        REn.IsChecked = st.Language == "en";
        AutoStart.IsChecked = Startup.Enabled;
        ModelText.Text = Loc.L($"Modello attuale: {(Llm.OnApi ? st.ApiModel : st.Model)}", $"Current model: {(Llm.OnApi ? st.ApiModel : st.Model)}");
        Ai.Finished += m => ModelText.Text = Loc.L($"Modello attuale: {m}", $"Current model: {m}");

        // due strade per l'ia: il modello sul pc oppure un servizio online con la chiave dell'utente
        RLocalAi.Content = Loc.L("IA sul mio PC (Ollama)", "AI on my PC (Ollama)");
        RApiAi.Content = Loc.L("IA online con la mia chiave (OpenAI, Gemini, Claude…)", "Online AI with my key (OpenAI, Gemini, Claude…)");
        RLocalAi.IsChecked = !Llm.OnApi;
        RApiAi.IsChecked = Llm.OnApi;
        void ShowAi()
        {
            bool api = RApiAi.IsChecked == true;
            ApiBox.Visibility = api ? Visibility.Visible : Visibility.Collapsed;
            OllamaBox.Visibility = BChange.Visibility = ModelText.Visibility = api ? Visibility.Collapsed : Visibility.Visible;
            if (api) AiBox.Visibility = Visibility.Collapsed;
        }
        RLocalAi.Checked += (_, _) => ShowAi();
        RApiAi.Checked += (_, _) => ShowAi();
        ShowAi();
    }

    // ---- aspetto: ogni scelta si vede subito, e se annulli torna tutto com'era ----
    void Changed()
    {
        Theme.Apply();
        foreach (var (p, tile) in presetTiles)
        {
            bool on = p.Id == Settings.Current.Theme;
            tile.BorderBrush = Theme.Res(on ? "AccentBrush" : "FgDimBrush");
            tile.BorderThickness = new Thickness(on ? 2.5 : 1);
        }
    }

    Border Swatch(string hex, Action pick)
    {
        var b = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Theme.TryParse(hex)!.Value), BorderThickness = new Thickness(1), ToolTip = hex
        };
        b.SetResourceReference(Border.BorderBrushProperty, "FgDimBrush");
        b.MouseLeftButtonUp += (_, _) => pick();
        return b;
    }

    void SyncControls()
    {
        var st = Settings.Current;
        syncing = true;
        AccentHex.Text = st.Accent;
        MascotHex.Text = st.MascotColor;
        OpacitySl.Value = st.Opacity;
        OutlineCb.IsChecked = st.Outline;
        syncing = false;
    }

    void BuildLook()
    {
        var st = Settings.Current;
        foreach (var p in Theme.Available())
        {
            var bg = Theme.TryParse(p.Bg)!.Value;
            var fg = Theme.TryParse(p.Fg)!.Value;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            row.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Theme.TryParse(p.Mascot)!.Value), Margin = new Thickness(0, 0, 4, 0) });
            row.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Theme.TryParse(p.Accent)!.Value) });
            var label = new StackPanel();
            label.Children.Add(row);
            label.Children.Add(new TextBlock { Text = Loc.L(p.It, p.En), Foreground = new SolidColorBrush(fg), FontSize = 12, FontWeight = FontWeights.SemiBold });
            if (p.Seasonal) label.Children.Add(new TextBlock { Text = Loc.L("edizione limitata natalizia", "Christmas limited edition"), Foreground = new SolidColorBrush(fg), Opacity = .7, FontSize = 8.5, TextWrapping = TextWrapping.Wrap });
            var tile = new Border
            {
                Width = 96, Height = p.Seasonal ? 72 : 56, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 8, 6, 6), Cursor = Cursors.Hand,
                Background = new SolidColorBrush(bg),
                Child = label
            };
            tile.MouseLeftButtonUp += (_, _) =>
            {
                st.Theme = p.Id;
                st.Accent = st.MascotColor = "";   // il tema porta i suoi colori
                SyncControls();
                Changed();
            };
            presetTiles.Add((p, tile));
            PresetBox.Children.Add(tile);
        }
        foreach (var hex in Theme.AccentColors) AccentSw.Children.Add(Swatch(hex, () => { st.Accent = hex; SyncControls(); Changed(); }));
        foreach (var hex in Theme.MascotColors) MascotSw.Children.Add(Swatch(hex, () => { st.MascotColor = hex; SyncControls(); Changed(); }));

        SyncControls();
        AccentHex.TextChanged += (_, _) =>
        {
            if (syncing || (AccentHex.Text.Length > 0 && Theme.TryParse(AccentHex.Text) == null)) return;
            st.Accent = AccentHex.Text.Trim();
            Changed();
        };
        MascotHex.TextChanged += (_, _) =>
        {
            if (syncing || (MascotHex.Text.Length > 0 && Theme.TryParse(MascotHex.Text) == null)) return;
            st.MascotColor = MascotHex.Text.Trim();
            Changed();
        };
        OpacitySl.ValueChanged += (_, e) => { if (!syncing) { st.Opacity = e.NewValue; Changed(); } };
        OutlineCb.Click += (_, _) => { st.Outline = OutlineCb.IsChecked == true; Changed(); };
        Changed();
    }

    void ResetLook_Click(object s, RoutedEventArgs e)
    {
        var st = Settings.Current;
        (st.Theme, st.Accent, st.MascotColor, st.Opacity, st.Outline) = ("dark", "", "", 1, false);
        SyncControls();
        Changed();
    }

    void RestoreLook()
    {
        var st = Settings.Current;
        (st.Theme, st.Accent, st.MascotColor, st.Opacity, st.Outline) = snap;
        Theme.Apply();
    }

    bool resetPos;   // "riporta nella posizione iniziale": si applica quando salvi

    void ResetPos_Click(object s, RoutedEventArgs e)
    {
        resetPos = true;
        BResetPos.Content = Loc.L("Ok: lo faccio quando salvi ✓", "Ok: will do when you save ✓");
    }

    void Change_Click(object s, RoutedEventArgs e) => AiBox.Visibility = AiBox.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    async void Save_Click(object s, RoutedEventArgs e)
    {
        var st = Settings.Current;
        var city = CityIn.Text.Trim();
        if (city != st.City)
        {
            if (city == "") { st.City = ""; st.Lat = st.Lon = null; }
            else
            {
                BSave.IsEnabled = false;
                CityStatus.Text = Loc.L("Cerco…", "Searching…");
                var g = await Geo.Find(city);
                BSave.IsEnabled = true;
                if (g == null) { CityStatus.Text = Loc.L("Non trovo questa città (o sei offline).", "I can't find this city (or you're offline)."); return; }
                (st.City, st.Lat, st.Lon) = (g.Value.Name, g.Value.Lat, g.Value.Lon);
            }
        }
        st.Name = NameIn.Text.Trim() is { Length: > 0 } n ? n : Loc.L("amico", "friend");
        var lang = REn.IsChecked == true ? "en" : "it";
        LanguageChanged = lang != st.Language;
        st.Language = lang;
        st.WebSearch = WebCb.IsChecked == true;
        st.AutoUpdate = UpdCb.IsChecked == true;
        st.Style = RBubble.IsChecked == true ? "bubble" : "notch";
        st.BubbleSize = BubbleSl.Value;
        if (resetPos) st.NotchX = st.NotchY = st.BubbleX = st.BubbleY = null;
        st.ChatOn = FChat.IsChecked == true; st.HolderOn = FHolder.IsChecked == true; st.AskFileOn = FAsk.IsChecked == true;
        st.CalcOn = FCalc.IsChecked == true; st.TranslateOn = FTr.IsChecked == true; st.WikiOn = FWiki.IsChecked == true; st.WeatherOn = FWeather.IsChecked == true;
        st.HolderKeepDays = K24.IsChecked == true ? 0 : K7.IsChecked == true ? 7 : 30;
        st.BeatDance = FBeat.IsChecked == true;
        st.RemindOn = FRemind.IsChecked == true;
        st.NightSleep = FSleep.IsChecked == true;
        st.LensOn = LensCb.IsChecked == true;
        if (Theme.TryParse(LensHex.Text) != null) st.LensColor = LensHex.Text.Trim();
        st.LensSize = LensSizeSl.Value;
        st.LensZoom = LensZoomSl.Value;
        // l'ia: sul pc oppure online con la chiave (l'indirizzo e il modello vengono dal pannello)
        st.ApiProvider = RApiAi.IsChecked == true ? Api.SelectedId : Providers.Local;
        Api.Apply();
        st.DeepLKey = DeepLIn.Text.Trim();
        st.LibreUrl = LibreUrlIn.Text.Trim();
        st.LibreKey = LibreKeyIn.Text.Trim();
        Startup.Set(AutoStart.IsChecked == true);
        st.Save();
        DialogResult = true;
    }

    void Cancel_Click(object s, RoutedEventArgs e) => DialogResult = false;

    void Uninstall_Click(object s, RoutedEventArgs e)
    {
        var ask = MessageBox.Show(
            Loc.L($"Vuoi davvero disinstallare {Actions.AppName}?\n\nOllama e i modelli scaricati restano sul PC (puoi toglierli da Impostazioni di Windows).",
                  $"Do you really want to uninstall {Actions.AppName}?\n\nOllama and the downloaded models stay on your PC (you can remove them from Windows Settings)."),
            Actions.AppName, MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (ask != MessageBoxResult.Yes) return;
        if (!App.Uninstall())
            MessageBox.Show(Loc.L("Questa copia non è stata installata con l'installer, quindi non c'è nulla da disinstallare: basta cancellare la cartella.",
                                  "This copy wasn't installed with the installer, so there's nothing to uninstall: just delete its folder."),
                            Actions.AppName, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        Ai.Abort();
        if (DialogResult != true) { RestoreLook(); Settings.Current.ApiProvider = snapApi; }   // chiuso senza salvare: torna tutto com'era
        base.OnClosing(e);
    }
}
