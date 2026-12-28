using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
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
        // sugli schermi piccoli la finestra non esce dai bordi; i numeri accanto ai cursori seguono la lingua (2,5 o 2.5)
        MaxHeight = SystemParameters.WorkArea.Height;
        MaxWidth = SystemParameters.WorkArea.Width;
        Language = XmlLanguage.GetLanguage(Loc.En ? "en-US" : "it-IT");
        Title = Loc.L("Impostazioni", "Settings");
        BCancel.Content = Loc.L("Annulla", "Cancel");
        BSave.Content = Loc.L("Salva", "Save");

        NGeneral.Content = Loc.L("Generale", "General");
        NAi.Content = Loc.L("Intelligenza artificiale", "Artificial intelligence");
        NLook.Content = Loc.L("Aspetto", "Look");
        NShape.Content = Loc.L("Forma e posizione", "Shape and position");
        NFeat.Content = Loc.L("Funzioni", "Features");
        NRemind.Content = Loc.L("Promemoria", "Reminders");
        NMascot.Content = "Mascotte";
        NLens.Content = Loc.L("Lente", "Magnifier");
        NTr.Content = Loc.L("Traduttore", "Translator");
        NInfo.Content = Loc.L("Info e aggiornamenti", "Info and updates");

        // generale
        RowName.Text(Loc.L("Il tuo nome", "Your name"));
        RowCity.Text(Loc.L("Città per il meteo", "City for the weather"), Loc.L("Lascia vuoto per non avere il meteo", "Leave empty for no weather"));
        RowLang.Text(Loc.L("Lingua", "Language"), Loc.L("Se la cambi, l'app si riavvia", "If you change it, the app restarts"));
        RowAuto.Text(Loc.L($"Avvia {Actions.AppName} all'avvio del PC", $"Start {Actions.AppName} when the PC starts"));
        NameIn.Text = st.Name;
        CityIn.Text = st.City;
        RIt.IsChecked = st.Language == "it";
        REn.IsChecked = st.Language == "en";
        AutoStart.IsChecked = Startup.Enabled;
        RowData.Text(Loc.L("I tuoi dati", "Your data"),
                     Loc.L("Impostazioni, trofei, promemoria, portafile e calcoli in un solo file, da tenere o da portare su un altro PC. Dei file nel portafile si salva solo dove stanno.",
                           "Settings, trophies, reminders, file holder and calculations in a single file, to keep or to bring to another PC. For files in the holder only their location is saved."));
        BExport.Content = Loc.L("Esporta…", "Export…");
        BImport.Content = Loc.L("Importa…", "Import…");
        RowKeys.Text(Loc.L("Metti anche le chiavi API nel file", "Put API keys in the file too"),
                     Loc.L("Chi ha il file può usarle: accendilo solo se il file resta tuo", "Whoever has the file can use them: turn this on only if you keep the file to yourself"));

        // aspetto
        snap = (st.Theme, st.Accent, st.MascotColor, st.Opacity, st.Outline);
        snapApi = st.ApiProvider;
        RowTheme.Text(Loc.L("Tema", "Theme"), Loc.L("I colori cambiano subito: se annulli torna tutto com'era", "Colors change right away: if you cancel, everything goes back"));
        RowAccent.Text(Loc.L("Colore principale", "Accent color"));
        RowMascot.Text(Loc.L("Colore della mascotte", "Mascotte color"));
        RowOpacity.Text(Loc.L("Opacità del notch", "Notch opacity"), Loc.L("Più è bassa, più il notch è trasparente", "The lower it is, the more transparent the notch"));
        RowOutline.Text(Loc.L("Contorno colorato attorno al notch", "Colored outline around the notch"));
        BResetLook.Content = Loc.L("Ripristina aspetto", "Reset look");
        BuildLook();

        // forma (notch o bolla)
        RowStyle.Text(Loc.L("Forma", "Shape"), Loc.L("Il notch sta attaccato in alto, la bolla vola dove vuoi", "The notch sits at the top, the bubble floats wherever you like"));
        RNotch.Content = Loc.L("Notch", "Notch");
        RBubble.Content = Loc.L("Bolla volante", "Floating bubble");
        RNotch.IsChecked = st.Style != "bubble";
        RBubble.IsChecked = st.Style == "bubble";
        RowBubble.Text(Loc.L("Dimensione della bolla", "Bubble size"), Loc.L("Puoi anche usare Ctrl + rotella sulla bolla", "You can also use Ctrl + wheel on the bubble"));
        BubbleSl.Value = Math.Clamp(st.BubbleSize, 48, 150);
        RowPos.Text(Loc.L("Posizione", "Position"),
                    Loc.L("Per spostare YourLittleFriend tieni premuto in uno spazio vuoto e trascina: la posizione si ricorda. Il notch si attacca da solo al centro e al bordo alto.",
                          "To move YourLittleFriend, press and hold on an empty spot and drag: the position is remembered. The notch snaps to the center and to the top edge by itself."));
        BResetPos.Content = Loc.L("Riporta notch e bolla nella posizione iniziale", "Move the notch and the bubble back to their default position");
        void ShowBubbleOpts() => RowBubble.Visibility = RBubble.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        RNotch.Checked += (_, _) => ShowBubbleOpts();
        RBubble.Checked += (_, _) => ShowBubbleOpts();
        ShowBubbleOpts();

        // funzioni
        RowChat.Text(Loc.L("Chat con l'IA", "AI chat"));
        RowHolder.Text(Loc.L("Portafile", "File holder"), Loc.L("File e testo da trascinare dentro e fuori", "Drag files and text in and out"));
        RowKeep.Text(Loc.L("Portafile e clipboard: cancella dopo", "File holder and clipboard: clear after"),
                     Loc.L("Vale per tutto quello che finisce nel portafile, compreso quello che copi. Le immagini copiate vengono cancellate anche dal disco.",
                           "Applies to everything that goes into the file holder, including what you copy. Copied images are deleted from disk too."));
        RowAsk.Text(Loc.L("Chiedi su un file", "Ask about a file"));
        RowCalc.Text(Loc.L("Calcolatrice con cronologia", "Calculator with history"));
        RowTr.Text(Loc.L("Traduttore", "Translator"), Loc.L("Le chiavi si mettono nella sezione Traduttore", "Keys go in the Translator section"));
        RowWiki.Text("Wikipedia");
        RowWeather.Text(Loc.L("Meteo nella home", "Weather on the home"), Loc.L("La città si sceglie in Generale", "Pick the city in General"));
        FChat.IsChecked = st.ChatOn; FHolder.IsChecked = st.HolderOn; FAsk.IsChecked = st.AskFileOn;
        FCalc.IsChecked = st.CalcOn; FTr.IsChecked = st.TranslateOn; FWiki.IsChecked = st.WikiOn; FWeather.IsChecked = st.WeatherOn;
        RowTrophies.Text(Loc.L("Trofei", "Trophies"), Loc.L("Se li spegni non si contano e non arrivano notifiche. Quelli che hai restano", "When off, nothing is counted and no notifications arrive. The ones you have stay"));
        FTrophies.IsChecked = st.TrophiesOn;
        K24.Content = Loc.L("24 ore", "24 hours");
        K7.Content = Loc.L("7 giorni", "7 days");
        K30.Content = Loc.L("30 giorni", "30 days");
        K24.IsChecked = st.HolderKeepDays <= 0;
        K7.IsChecked = st.HolderKeepDays == 7;
        K30.IsChecked = K24.IsChecked != true && K7.IsChecked != true;

        // promemoria
        RowRemind.Text(Loc.L("Attiva i promemoria", "Turn reminders on"), Loc.L("Chiedili in chat: \"ricordami alle 18 di chiamare mamma\"", "Ask in the chat: \"remind me at 6 pm to call mom\""));
        FRemind.IsChecked = st.RemindOn;
        WRing.Content = Loc.L("Suoneria e campanellina", "Ringtone and bell");
        WClassic.Content = Loc.L("Come prima", "Like before");
        WClassic.IsChecked = st.RemindClassic;
        WRing.IsChecked = !st.RemindClassic;
        void ShowWay()
        {
            bool old = WClassic.IsChecked == true;
            RowWay.Text(Loc.L("Quando è l'ora", "When it's time"), old
                ? Loc.L("Fa il suono di Windows e si apre da solo sulla chat", "Plays the Windows sound and opens by itself on the chat")
                : Loc.L("Suona e vibra una campanellina finché non apri tu il notch o la bolla", "It rings and a little bell shakes until you open the notch or the bubble"));
            RowRing.Visibility = old ? Visibility.Collapsed : Visibility.Visible;   // col modo di prima la suoneria non si usa
            if (old) preview.Stop();
        }
        WRing.Checked += (_, _) => ShowWay();
        WClassic.Checked += (_, _) => ShowWay();
        ShowWay();
        RowRing.Text(Loc.L("Suoneria dei promemoria", "Reminder ringtone"), Loc.L("Premi un nome per ascoltarla", "Press a name to hear it"));
        ring = Array.Exists(Alarm.Tunes, t => t.Id == st.Ringtone) ? st.Ringtone : Alarm.Tunes[0].Id;
        foreach (var t in Alarm.Tunes)
        {
            var b = new RadioButton
            {
                Style = (Style)FindResource("Choice"), GroupName = "ring", Content = Loc.L(t.It, t.En), IsChecked = t.Id == ring, Margin = new Thickness(0, 0, 6, 6)
            };
            b.Click += (_, _) => { ring = t.Id; preview.Start(t.Id, false); };   // la fa sentire una volta
            RingBox.Children.Add(b);
        }
        Closed += (_, _) => preview.Stop();

        // mascotte
        RowBeat.Text(Loc.L("Balla a tempo", "Dances on the beat"), Loc.L("Ascolta quello che esce dalle casse", "Listens to what comes out of the speakers"));
        RowSleep.Text(Loc.L("Dorme di notte", "Sleeps at night"), Loc.L("Dalle 21:30 alle 6, palpebre abbassate e z z z", "From 21:30 to 6, closed lids and z z z"));
        FBeat.IsChecked = st.BeatDance;
        FSleep.IsChecked = st.NightSleep;

        // lente di ingrandimento
        RowLens.Text(Loc.L("Attiva la lente", "Turn the magnifier on"),
                     Loc.L("Doppio clic sulla mascotte: diventa una lente che segue il cursore e ingrandisce lo schermo. Tieni premuto per sottolineare, rotella per cambiare l'ingrandimento, doppio clic (o clic destro) per toglierla.",
                           "Double-click the mascotte: it becomes a lens that follows the cursor and magnifies the screen. Hold the button to underline, use the wheel to change the zoom, double-click (or right-click) to remove it."));
        RowLensColor.Text(Loc.L("Colore della sottolineatura", "Underline color"));
        RowLensSize.Text(Loc.L("Dimensione della lente", "Lens size"));
        RowLensZoom.Text(Loc.L("Ingrandimento", "Zoom"));
        LensCb.IsChecked = st.LensOn;
        LensHex.Text = st.LensColor;
        LensSizeSl.Value = Math.Clamp(st.LensSize, 200, 700);
        LensZoomSl.Value = Math.Clamp(st.LensZoom, 1.5, 6);
        foreach (var hex in new[] { "#FFE600", "#FFB020", "#9BE564", "#FF7AC6", "#4DD2FF", "#FF5C5C" })
            LensSw.Children.Add(Swatch(hex, () => LensHex.Text = hex));

        // traduttore
        TrNote.Text = Loc.L("Puoi usare DeepL, LibreTranslate o entrambi (si prova prima DeepL). Le chiavi restano sul tuo PC e non vengono condivise con nessun altro.",
                            "You can use DeepL, LibreTranslate or both (DeepL is tried first). Keys stay on your PC and are not shared with anyone.");
        RowDeepL.Text(Loc.L("Chiave API di DeepL", "DeepL API key"), Loc.L("Le chiavi gratuite finiscono con :fx", "Free keys end with :fx"));
        RowLibre.Text(Loc.L("Indirizzo del server LibreTranslate", "LibreTranslate server address"), Loc.L("Es. https://libretranslate.tuo-sito.it", "E.g. https://libretranslate.your-site.com"));
        RowLibreKey.Text(Loc.L("Chiave API di LibreTranslate", "LibreTranslate API key"), Loc.L("Solo se il server la richiede", "Only if the server requires one"));
        DeepLIn.Text = st.DeepLKey;
        LibreUrlIn.Text = st.LibreUrl;
        LibreKeyIn.Text = st.LibreKey;

        // info e aggiornamenti
        RowVersion.Text(Actions.AppName, Loc.L($"Versione {App.Version}", $"Version {App.Version}"));
        RowUpd.Text(Loc.L("Controlla da solo se ci sono aggiornamenti", "Check for updates on its own"), Loc.L("Qualche minuto dopo l'avvio", "A few minutes after start"));
        UpdCb.IsChecked = st.AutoUpdate;
        RowCount.Text(Loc.L($"Contami tra chi usa {Actions.AppName}", $"Count me among {Actions.AppName} users"),
                      Loc.L("È anonimo: parte solo un codice a caso, niente su di te o sul PC. Se lo spegni vengo a toglierti dal conteggio.",
                            "It's anonymous: only a random code is sent, nothing about you or your PC. If you turn it off, you're removed from the count."));
        CountCb.IsChecked = st.CountMe == true;
        RowUninstall.Text(Loc.L($"Disinstalla {Actions.AppName}", $"Uninstall {Actions.AppName}"), Loc.L("Ollama e i modelli scaricati restano sul PC", "Ollama and the downloaded models stay on your PC"));
        BUninstall.Content = Loc.L("Disinstalla", "Uninstall");

        // due strade per l'ia: il modello sul pc oppure un servizio online con la chiave dell'utente
        RowAi.Text(Loc.L("Quale IA uso", "Which AI I use"), Loc.L("Sul tuo PC con Ollama, oppure online con la tua chiave (OpenAI, Gemini, Claude…)", "On your PC with Ollama, or online with your key (OpenAI, Gemini, Claude…)"));
        RLocalAi.Content = Loc.L("Sul mio PC (Ollama)", "On my PC (Ollama)");
        RApiAi.Content = Loc.L("Online con la mia chiave", "Online with my key");
        RowModel.Text(Loc.L("Modello attuale", "Current model"), st.Model);
        Ai.Finished += m => RowModel.Note = m;
        BChange.Content = Loc.L("Cambia modello / installa Ollama", "Change model / install Ollama");
        RowWeb.Text(Loc.L("Permetti all'IA di cercare sul web", "Let the AI search the web"), Loc.L("Le domande vanno su DuckDuckGo/Wikipedia", "Queries go to DuckDuckGo/Wikipedia"));
        WebCb.IsChecked = st.WebSearch;
        RLocalAi.IsChecked = !Llm.OnApi;
        RApiAi.IsChecked = Llm.OnApi;
        void ShowAi()
        {
            bool api = RApiAi.IsChecked == true;
            ApiBox.Visibility = api ? Visibility.Visible : Visibility.Collapsed;
            LocalBox.Visibility = api ? Visibility.Collapsed : Visibility.Visible;
            if (api) AiBox.Visibility = Visibility.Collapsed;
        }
        RLocalAi.Checked += (_, _) => ShowAi();
        RApiAi.Checked += (_, _) => ShowAi();
        ShowAi();

        Nav.SelectedIndex = 0;
        start = State();
    }

    // ---- modifiche non salvate ----
    string ring;                       // la suoneria scelta
    readonly Alarm preview = new();    // per ascoltarla
    readonly string start;   // com'erano i comandi all'apertura

    // tutto quello che "Salva" scriverebbe. l'aspetto e l'ia online si confrontano a parte
    string State() => string.Join("\n",
        NameIn.Text.Trim(), CityIn.Text.Trim(), REn.IsChecked, AutoStart.IsChecked,
        RApiAi.IsChecked, WebCb.IsChecked, UpdCb.IsChecked, CountCb.IsChecked,
        RBubble.IsChecked, BubbleSl.Value, resetPos,
        FChat.IsChecked, FHolder.IsChecked, FAsk.IsChecked, FCalc.IsChecked, FTr.IsChecked, FWiki.IsChecked, FWeather.IsChecked, FRemind.IsChecked, WClassic.IsChecked, ring, FTrophies.IsChecked,
        K24.IsChecked, K7.IsChecked, K30.IsChecked,
        FBeat.IsChecked, FSleep.IsChecked,
        LensCb.IsChecked, LensHex.Text.Trim(), LensSizeSl.Value, LensZoomSl.Value,
        DeepLIn.Text.Trim(), LibreUrlIn.Text.Trim(), LibreKeyIn.Text.Trim());

    bool Edited
    {
        get
        {
            var st = Settings.Current;
            return State() != start || Api.Edited || (st.Theme, st.Accent, st.MascotColor, st.Opacity, st.Outline) != snap;
        }
    }

    // una sezione alla volta: la voce scelta a sinistra e la pagina con lo stesso numero
    void Nav_Changed(object s, SelectionChangedEventArgs e)
    {
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == Nav.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        HTitle.Text = (Nav.SelectedItem as ListBoxItem)?.Content as string;
        Scroller.ScrollToTop();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        TitleBar.Paint(this);
    }

    // ---- aspetto: ogni scelta si vede subito, e se annulli torna tutto com'era ----
    void Changed()
    {
        Theme.Apply();
        TitleBar.Paint(this);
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
                Nav.SelectedIndex = 0;   // la città è in Generale: se non la trovo si deve vedere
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
        bool countChanged = (CountCb.IsChecked == true) != (st.CountMe == true);
        if (countChanged) st.CountMe = CountCb.IsChecked == true;
        st.Style = RBubble.IsChecked == true ? "bubble" : "notch";
        st.BubbleSize = BubbleSl.Value;
        if (resetPos) st.NotchX = st.NotchY = st.BubbleX = st.BubbleY = null;
        st.ChatOn = FChat.IsChecked == true; st.HolderOn = FHolder.IsChecked == true; st.AskFileOn = FAsk.IsChecked == true;
        st.CalcOn = FCalc.IsChecked == true; st.TranslateOn = FTr.IsChecked == true; st.WikiOn = FWiki.IsChecked == true; st.WeatherOn = FWeather.IsChecked == true;
        st.HolderKeepDays = K24.IsChecked == true ? 0 : K7.IsChecked == true ? 7 : 30;
        st.BeatDance = FBeat.IsChecked == true;
        st.RemindOn = FRemind.IsChecked == true;
        st.RemindClassic = WClassic.IsChecked == true;
        st.Ringtone = ring;
        st.TrophiesOn = FTrophies.IsChecked == true;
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
        if (countChanged) Count.Sync();
        DialogResult = true;
    }

    // ---- esporta e importa ----
    void Say(string text)
    {
        DataStatus.Text = text;
        DataStatus.Visibility = Visibility.Visible;
    }

    void Export_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.SaveFileDialog
        {
            FileName = $"YourLittleFriend-{DateTime.Now:yyyy-MM-dd}.zip", Filter = Loc.L("Dati di YourLittleFriend|*.zip", "YourLittleFriend data|*.zip"),
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (d.ShowDialog(this) != true) return;
        try
        {
            DataFile.Export(d.FileName, KeysCb.IsChecked == true);
            Say(Loc.L($"Salvato in {d.FileName}", $"Saved to {d.FileName}"));
        }
        catch (Exception ex) { Say(Loc.L("Non sono riuscito a salvarlo: ", "I couldn't save it: ") + ex.Message); }
    }

    void Import_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = Loc.L("Dati di YourLittleFriend|*.zip", "YourLittleFriend data|*.zip") };
        if (d.ShowDialog(this) == true) ImportFrom(d.FileName);
    }

    void ImportFrom(string file)
    {
        try
        {
            var data = DataFile.Read(file);
            if (Ask.Show(this, Loc.L("Importa i dati", "Import data"), Loc.L("Sostituisco i dati di adesso?", "Replace the current data?"),
                         Loc.L("Al loro posto ci saranno quelli del file e l'app si riavvia. Dei dati di adesso resta una copia nella cartella dell'app.",
                               "The ones from the file will take their place and the app will restart. A copy of the current data stays in the app's folder."),
                         Loc.L("Importa", "Import"), Loc.L("Annulla", "Cancel")) != true) return;
            DataFile.Apply(data);
            App.Restart();
        }
        catch (Exception ex) { Say(ex.Message); }
    }

    void Cancel_Click(object s, RoutedEventArgs e) => DialogResult = false;

    async void Uninstall_Click(object s, RoutedEventArgs e)
    {
        if (App.Uninstall() is not { } p)
        {
            Ask.Show(this, Actions.AppName, Loc.L("Non c'è nulla da disinstallare", "There's nothing to uninstall"),
                     Loc.L("Questa copia non è stata installata con l'installer: basta cancellare la cartella.",
                           "This copy wasn't installed with the installer: just delete its folder."), "OK", "");
            return;
        }
        // finché la domanda è aperta sta davanti a questa finestra, e non se ne apre una seconda. se si annulla torna tutto com'era
        BUninstall.IsEnabled = Topmost = false;
        await p.WaitForExitAsync();
        BUninstall.IsEnabled = Topmost = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // chiusa con la x: se c'è qualcosa di non salvato si chiede. "annulla" qui vuol dire come nella finestra: butta via le modifiche
        if (DialogResult == null && !App.Quitting && Edited)
        {
            var save = Unsaved.Ask(this);
            if (save != false)
            {
                e.Cancel = true;   // si resta aperti: ci pensa il salvataggio a chiudere (se la città non si trova si deve vedere)
                base.OnClosing(e);
                if (save == true && BSave.IsEnabled) Dispatcher.BeginInvoke(new Action(() => Save_Click(this, new RoutedEventArgs())));
                return;
            }
        }
        Ai.Abort();
        if (DialogResult != true) { RestoreLook(); Settings.Current.ApiProvider = snapApi; }   // chiuso senza salvare: torna tutto com'era
        base.OnClosing(e);
    }
}
