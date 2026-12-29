using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace YourLittleFriend;

public enum MascotMode { Idle, Working, Dance }

// reazioni di sistema: la cpu che scalda troppo e la batteria scarica
public enum MascotReaction { None, Hot, Battery }

// come reagisce al tempo: sole = occhiali da sole, pioggia = ombrello, temporale = paura, nuvoloso = "boh", freddo/neve = sciarpa, notte = sonno
public enum WeatherMood { None, Sun, Rain, Storm, Cloud, Snow, Night }

// la mascotte: sbatte gli occhi, ogni tanto va in giro, lavora mentre l'ia pensa, balla con la musica e sorride quando glielo chiedi
public partial class Mascot : UserControl
{
    double wander;
    public double WanderRange   // quanto può camminare (px). 0 = sta ferma e fa solo saltelli
    {
        get => wander;
        set { wander = value; if (value <= 0) GoHome(); }   // se non può più passeggiare torna al centro (altrimenti resta dov'era, magari fuori dalla bolla)
    }

    // dopo aver cambiato tema dalle impostazioni: il cappellino di Natale compare o sparisce subito
    public void RefreshLook()
    {
        XmasHat.Visibility = Theme.HatOn && !quiet ? Visibility.Visible : Visibility.Collapsed;
        ApplyGear();
    }

    // l'accessorio vinto con un trofeo. se il meteo o il Natale vogliono lo stesso posto, vincono loro
    string gear = "";
    void ApplyGear()
    {
        var id = Gear.Worn;
        if (id != gear)
        {
            gear = id;
            GearBox.Children.Clear();
            foreach (var el in Gear.Draw(id)) GearBox.Children.Add(el);
            if (mode == MascotMode.Idle) EyeTr.BeginAnimation(TranslateTransform.XProperty, null);   // se li metti mentre guarda di lato, gli occhi tornano al centro
        }
        FrameworkElement[] rivals = Gear.Spot(id) switch
        {
            GearSpot.Eyes => new FrameworkElement[] { Shades },
            GearSpot.Neck => new FrameworkElement[] { Scarf },
            _ => new FrameworkElement[] { XmasHat, Umbrella }
        };
        GearBox.Visibility = id != "" && !quiet && rivals.All(r => r.Visibility != Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
    }

    // riporta l'omino al centro, subito
    public void Home()
    {
        walking = false;
        flip.ScaleX = 1;
        walk.BeginAnimation(TranslateTransform.XProperty, null);
        walk.X = 0;
    }

    readonly DispatcherTimer idle = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly DispatcherTimer blink = new() { Interval = TimeSpan.FromMilliseconds(3300) };    // ogni quanto sbatte gli occhi
    readonly DispatcherTimer cheerEnd = new() { Interval = TimeSpan.FromMilliseconds(1700) };
    readonly DispatcherTimer coolEnd = new() { Interval = TimeSpan.FromMilliseconds(3400) };
    readonly DispatcherTimer armEnd = new() { Interval = TimeSpan.FromMilliseconds(1000) };    // fine del saluto / delle mani in alto
    readonly DispatcherTimer pokeEnd = new() { Interval = TimeSpan.FromMilliseconds(700) };    // fine della reazione al clic
    readonly DispatcherTimer dance = new() { Interval = TimeSpan.FromMilliseconds(33) };       // ballo: un fotogramma per volta (30 fps bastano per un dondolio), così la velocità cambia senza strappi
    readonly Random rnd = new();
    readonly ScaleTransform flip = new(1, 1);
    readonly TranslateTransform walk = new();
    MascotMode mode;
    WeatherMood weather;
    bool cheering, walking, windy, cool;
    bool waving, celebrating, alert;
    double danceMs;                          // durata di un dondolio: 0 = quella di sempre, altrimenti segue il battito
    double dancePhase;                       // a che punto è il dondolio (0..1)
    double dancePeriod = 350, danceTarget = 350;   // ms di un dondolio: quello attuale e quello che chiede il battito
    double danceAmp;                         // quanto è "entrato" nel ballo (0..1): sale piano, così non scatta
    DateTime danceLast;
    DateTime walkUntil;   // rete di sicurezza: se la camminata viene interrotta, "walking" non resta bloccato

    public MascotMode Mode
    {
        get => mode;
        set { if (mode == value) return; mode = value; Apply(); }
    }

    // non disturbare: l'omino sta fermo (si muovono solo gli occhi), niente ballo né meteo
    bool quiet;
    public bool Quiet
    {
        get => quiet;
        set
        {
            if (quiet == value) return;
            quiet = value;
            if (value)
            {
                if (Eating) StopEating();
                walking = false;
                dance.Stop();
                Rot.BeginAnimation(RotateTransform.AngleProperty, null);
                Tr.BeginAnimation(TranslateTransform.YProperty, null);
                Rot.Angle = 0;
                Tr.Y = 0;
                reaction = MascotReaction.None;
                reactionEnd.Stop();
            }
            Apply();
        }
    }

    // dorme quando è notte: si può spegnere dalle impostazioni, e allora di notte si comporta come di giorno
    bool sleepAtNight = true;
    public bool SleepAtNight
    {
        get => sleepAtNight;
        set { if (sleepAtNight == value) return; sleepAtNight = value; Apply(); }
    }

    // il sonno vale solo a tarda sera: dalle 21:30 alle 6, prima non dorme nemmeno se fuori è buio
    static readonly TimeSpan SleepFrom = new(21, 30, 0);
    static readonly TimeSpan SleepTo = new(6, 0, 0);
    static bool IsSleepTime => DateTime.Now.TimeOfDay >= SleepFrom || DateTime.Now.TimeOfDay < SleepTo;
    bool napTime = IsSleepTime;   // se ora è ora del sonno: si aggiorna da solo mentre la mascotte è visibile
    readonly DispatcherTimer sleepEdge = new();   // scatta alle 21:30 e alle 6 in punto: alle 6 deve essere già sveglio

    public WeatherMood Weather
    {
        get => weather;
        set
        {
            if (weather == value) return;
            weather = value;
            Apply();
            if (value == WeatherMood.Sun)   // gli occhiali cadono dall'alto
                ShadesTr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-18, 0, TimeSpan.FromMilliseconds(600)) { EasingFunction = new BounceEase { Bounces = 2, Bounciness = 3 } });
        }
    }

    // pallino rosso sull'omino: c'è un aggiornamento (pulsa piano per farsi notare)
    public bool Alert
    {
        get => alert;
        set
        {
            if (alert == value) return;
            alert = value;
            AlertDot.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            if (value)
            {
                AlertSc.BeginAnimation(ScaleTransform.ScaleXProperty, Pulse());
                AlertSc.BeginAnimation(ScaleTransform.ScaleYProperty, Pulse());
            }
            else
            {
                AlertSc.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                AlertSc.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                AlertSc.ScaleX = AlertSc.ScaleY = 1;
            }
        }
    }

    static DoubleAnimation Pulse() => new DoubleAnimation(1, 1.3, TimeSpan.FromMilliseconds(700))
    { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }.Light();

    // vento forte: con la pioggia l'omino vola via appeso all'ombrello
    public bool Windy
    {
        get => windy;
        set { if (windy == value) return; windy = value; Apply(); }
    }

    public Mascot()
    {
        InitializeComponent();
        RenderTransformOrigin = new Point(.5, .5);
        RenderTransform = new TransformGroup { Children = { flip, walk } };

        blink.Tick += (_, _) => Blink();
        sleepEdge.Tick += (_, _) => { sleepEdge.Stop(); napTime = IsSleepTime; Apply(); ScheduleEdge(); };
        ScheduleEdge();

        idle.Tick += (_, _) => { idle.Interval = TimeSpan.FromSeconds(rnd.Next(4, 10)); IdleTick(); };
        cheerEnd.Tick += (_, _) => { cheerEnd.Stop(); cheering = false; Apply(); };
        coolEnd.Tick += (_, _) => { coolEnd.Stop(); cool = false; Apply(); };
        armEnd.Tick += (_, _) => ArmDone();
        pokeEnd.Tick += (_, _) => { pokeEnd.Stop(); if (mode == MascotMode.Dance && !cheering) Apply(); };   // se stava ballando, il dondolio riparte
        chewEnd.Tick += (_, _) => { StopEating(); Cheer(); };
        dance.Tick += (_, _) => TickDance();
        reactionEnd.Tick += (_, _) => { reactionEnd.Stop(); reaction = MascotReaction.None; Apply(); };
        IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue) { idle.Start(); blink.Start(); }
            else { idle.Stop(); blink.Stop(); }
        };
    }

    // sveglia puntuale: aspetta il prossimo cambio d'ora (21:30 o 6) e scatta in quell'istante,
    // così alle 6 non è ancora addormentato in attesa del prossimo giro del timer
    void ScheduleEdge()
    {
        var now = DateTime.Now;
        var tod = now.TimeOfDay;
        DateTime next = tod < SleepTo ? now.Date + SleepTo              // notte fonda: si sveglia stamattina alle 6
                       : tod < SleepFrom ? now.Date + SleepFrom          // giorno: si addormenta stasera alle 21:30
                       : now.Date.AddDays(1) + SleepTo;                  // già sera: si sveglia domani alle 6
        var wait = next - now;
        if (wait < TimeSpan.FromSeconds(1)) wait = TimeSpan.FromSeconds(1);
        sleepEdge.Stop();
        sleepEdge.Interval = wait + TimeSpan.FromMilliseconds(250);
        sleepEdge.Start();
    }

    // ---- utilità per le animazioni ----
    static DoubleAnimationUsingKeyFrames Keys(bool loop, params (double ms, double v)[] frames)
    {
        var k = new DoubleAnimationUsingKeyFrames { RepeatBehavior = loop ? RepeatBehavior.Forever : new RepeatBehavior(1) };
        foreach (var (ms, v) in frames)
            k.KeyFrames.Add(new EasingDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)), new SineEase { EasingMode = EasingMode.EaseInOut }));
        return loop ? k.Light() : k;
    }

    static DoubleAnimation Swing(double from, double to, double ms) => new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
    { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }.Light();

    // sbatte gli occhi, sempre. un'animazione infinita terrebbe windows a ridisegnare anche a occhi fermi:
    // così invece parte solo per quei due decimi di secondo
    void Blink() =>
        EyeSc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(false, (0, 1), (80, .1), (200, 1)));

    // ---- stati ----
    public void Cheer()
    {
        cheering = true;
        cheerEnd.Stop();
        cheerEnd.Start();
        Apply();
    }

    // occhiali da sole e pollice in su per qualche secondo
    public void Cool()
    {
        cool = true;
        coolEnd.Stop();
        coolEnd.Start();
        Cheer();
        var pop = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .7 };
        ThumbSc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = pop });
        ThumbSc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = pop });
        ShadesTr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-18, 0, TimeSpan.FromMilliseconds(600)) { EasingFunction = new BounceEase { Bounces = 2, Bounciness = 3 } });
    }

    // ferma tutto e fa partire l'animazione dello stato attuale
    void Apply()
    {
        napTime = IsSleepTime;   // alle 21:30 si addormenta, alle 6 si sveglia, anche se nessuno tocca niente
        // dove stava il corpo e se stava ballando: uscendo dal ballo ci torna piano, senza saltare al centro
        double settleAngle = Rot.Angle, settleY = Tr.Y;
        bool wasDancing = dance.IsEnabled;
        // se si sta ancora ballando il dondolio non si tocca: altrimenti ogni rinfresco della finestra
        // lo faceva ripartire dal centro (era il "reset" che si vedeva)
        bool keepDancing = mode == MascotMode.Dance && !cheering && !quiet && !Eating && reaction == MascotReaction.None;
        if (!keepDancing) dance.Stop();
        Tr.BeginAnimation(TranslateTransform.YProperty, null);
        Rot.BeginAnimation(RotateTransform.AngleProperty, null);
        // il ballo scrive l'inclinazione e lo spostamento come valori veri, non come animazioni:
        // fermandolo restavano lì e l'omino rimaneva piegato pure da fermo
        Rot.Angle = 0;
        Tr.Y = 0;
        Sc.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        EyeTr.BeginAnimation(TranslateTransform.XProperty, null);
        EyeTr.Y = 0;
        PallinoTr.BeginAnimation(TranslateTransform.XProperty, null);
        PallinoTr.BeginAnimation(TranslateTransform.YProperty, null);
        PallinoSc.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        PallinoSc.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        PallinoTr.X = PallinoTr.Y = 0;
        PallinoSc.ScaleX = PallinoSc.ScaleY = 1;
        foreach (var d in new[] { D1, D2, D3 }) d.BeginAnimation(OpacityProperty, null);
        ApplyWeatherLook();
        ThumbSc.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        ThumbSc.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        ThumbSc.ScaleX = ThumbSc.ScaleY = cool ? 1 : 0;
        Thumb.Visibility = cool ? Visibility.Visible : Visibility.Collapsed;
        Arm.Visibility = cool ? Visibility.Collapsed : Visibility.Visible;   // il pollice prende il posto del braccio: niente terzo arto

        bool scared = weather == WeatherMood.Storm && !cheering && !quiet && reaction == MascotReaction.None;
        Eyes.Visibility = cheering || scared ? Visibility.Collapsed : Visibility.Visible;
        HappyEyes.Visibility = cheering ? Visibility.Visible : Visibility.Collapsed;
        ScaredEyes.Visibility = scared ? Visibility.Visible : Visibility.Collapsed;
        Cheeks.Opacity = cheering ? 1 : 0;
        Dots.Visibility = !cheering && mode == MascotMode.Working ? Visibility.Visible : Visibility.Collapsed;

        // sta mangiando: viene prima di tutto il resto
        if (Eating && !quiet) { PlayEating(); return; }

        // reazione di sistema (cpu calda, batteria scarica): un momento e poi torna com'era
        if (reaction != MascotReaction.None && !quiet)
        {
            GoHome();
            Eyes.Visibility = Visibility.Collapsed;
            HappyEyes.Visibility = ScaredEyes.Visibility = Visibility.Collapsed;
            Cheeks.Opacity = 0;
            Dots.Visibility = Visibility.Collapsed;
            Mouth.Visibility = Visibility.Collapsed;
            if (reaction == MascotReaction.Hot) PlayHot(); else PlayTired();
            return;
        }

        if (mode != MascotMode.Idle) GoHome();

        // dalla 1.1.4 uscire dal ballo (musica in pausa, fine del ballo) faceva scattare il corpo a zero:
        // adesso ci torna in un quarto di secondo
        if (wasDancing && mode != MascotMode.Dance && (Math.Abs(settleAngle) > .05 || Math.Abs(settleY) > .05))
        {
            var ease = new SineEase { EasingMode = EasingMode.EaseOut };
            Rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(settleAngle, 0, TimeSpan.FromMilliseconds(280)) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
            Tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(settleY, 0, TimeSpan.FromMilliseconds(280)) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        }

        // non disturbare: fermo del tutto, si muovono solo le palpebre
        if (quiet)
        {
            GoHome();
            return;
        }

        if (cheering)
        {
            Tr.BeginAnimation(TranslateTransform.YProperty, Keys(false, (0, 0), (170, -14), (340, 0), (510, -14), (680, 0)));
            Rot.BeginAnimation(RotateTransform.AngleProperty, Keys(false, (0, 0), (170, -7), (340, 0), (510, 7), (680, 0)));
            return;
        }

        switch (mode)
        {
            case MascotMode.Working:   // guarda a destra e sinistra come se leggesse, respira, e i tre puntini si accendono a turno
                EyeTr.BeginAnimation(TranslateTransform.XProperty, Swing(-Eye(5), Eye(5), 600));
                Sc.BeginAnimation(ScaleTransform.ScaleYProperty, Swing(1, .96, 500));
                var dots = new[] { D1, D2, D3 };
                for (int i = 0; i < dots.Length; i++)
                    dots[i].BeginAnimation(OpacityProperty, new DoubleAnimation(.15, 1, TimeSpan.FromMilliseconds(400))
                    { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromMilliseconds(i * 150) }.Light());
                break;
            case MascotMode.Dance:     // dondola e saltella a tempo
                ApplyDance();
                break;
            default:                   // a riposo: il corpo reagisce al tempo
                switch (weather)
                {
                    case WeatherMood.Storm:   // trema dalla paura
                        Rot.BeginAnimation(RotateTransform.AngleProperty, Keys(true, (0, -2.2), (45, 2.2), (90, -2.2)));
                        break;
                    case WeatherMood.Snow:    // ha freddo
                        Rot.BeginAnimation(RotateTransform.AngleProperty, Keys(true, (0, -1.3), (70, 1.3), (140, -1.3)));
                        break;
                    case WeatherMood.Cloud:   // "boh": inclina la testa e alza le spalle
                        Rot.BeginAnimation(RotateTransform.AngleProperty, Keys(true, (0, 0), (900, 4), (2400, 4), (3300, 0), (5200, 0)));
                        Tr.BeginAnimation(TranslateTransform.YProperty, Keys(true, (0, 0), (900, -2.5), (2400, -2.5), (3300, 0), (5200, 0)));
                        break;
                    case WeatherMood.Night:   // respira piano, dorme (se il sonno è acceso e è tarda sera)
                        if (!sleepAtNight || !napTime) { Sc.BeginAnimation(ScaleTransform.ScaleYProperty, null); Sc.ScaleY = 1; break; }
                        Sc.BeginAnimation(ScaleTransform.ScaleYProperty, Swing(1, .97, 1700));
                        break;
                    case WeatherMood.Rain when windy:   // vola con l'ombrello
                        Tr.BeginAnimation(TranslateTransform.YProperty, Swing(0, -10, 1100));
                        Rot.BeginAnimation(RotateTransform.AngleProperty, Swing(-4, 4, 1300));
                        break;
                }
                break;
        }
    }

    // costumi e animazioni del meteo che non dipendono dallo stato (ombrello, gocce, sudore, zzz): partono sempre
    void ApplyWeatherLook()
    {
        // le note del ballo sono già in volo: a ogni rinfresco non devono ripartire da capo
        bool dancing = mode == MascotMode.Dance && !cheering;
        bool notesFlying = dancing && Notes.Visibility == Visibility.Visible;

        UmbRot.BeginAnimation(RotateTransform.AngleProperty, null);
        SweatTr.BeginAnimation(TranslateTransform.YProperty, null);
        Sweat.BeginAnimation(OpacityProperty, null);
        var drops = new[] { R1, R2, R3, R4 };
        foreach (var r in drops) { r.BeginAnimation(Canvas.TopProperty, null); r.Opacity = 0; }
        foreach (var z in new[] { Z1, Z2 }) { z.BeginAnimation(OpacityProperty, null); z.BeginAnimation(Canvas.TopProperty, null); }
        if (!notesFlying) foreach (var n in new[] { N1, N2 }) { n.BeginAnimation(OpacityProperty, null); n.BeginAnimation(Canvas.TopProperty, null); }

        // il cappellino di Natale è un costume fisso del tema, non dipende dal meteo (è un'immagine sola, non pesa)
        RefreshLook();

        // non disturbare: niente costumi né emozioni del meteo
        if (quiet)
        {
            foreach (var el in new FrameworkElement[] { Shades, Umbrella, RainDrops, Scarf, Sweat, Zzz, Notes, Lids, ScaredEyes, Mouth })
                el.Visibility = Visibility.Collapsed;
            return;
        }

        bool rain = weather == WeatherMood.Rain, storm = weather == WeatherMood.Storm && !cheering;
        // con la musica l'omino è sveglio: spariscono solo palpebre del sonno e z. Tutti gli altri effetti
        // del meteo (occhiali, ombrello, sciarpa, sudore) restano anche mentre balla
        bool night = weather == WeatherMood.Night && sleepAtNight && napTime && !cheering && mode != MascotMode.Dance;
        bool boh = weather == WeatherMood.Cloud && !cheering;

        Shades.Visibility = weather == WeatherMood.Sun || cool ? Visibility.Visible : Visibility.Collapsed;
        Umbrella.Visibility = RainDrops.Visibility = rain ? Visibility.Visible : Visibility.Collapsed;
        Scarf.Visibility = weather == WeatherMood.Snow ? Visibility.Visible : Visibility.Collapsed;
        ApplyGear();
        Sweat.Visibility = storm ? Visibility.Visible : Visibility.Collapsed;
        Zzz.Visibility = night ? Visibility.Visible : Visibility.Collapsed;
        Notes.Visibility = dancing ? Visibility.Visible : Visibility.Collapsed;
        Lids.Visibility = boh || night ? Visibility.Visible : Visibility.Collapsed;
        LidSc.ScaleY = night ? .85 : .5;

        // bocca: spalancata dalla paura, una riga se "boh", tremolante dal freddo
        string? mouth = cheering ? null : weather switch
        {
            WeatherMood.Storm => "M46.5,60 A3.5,4 0 1 1 53.5,60 A3.5,4 0 1 1 46.5,60 Z",
            WeatherMood.Cloud => "M44,61 L56,61",
            WeatherMood.Snow => "M42.5,61 Q46.2,57 50,61 T57.5,61",
            _ => null
        };
        if (mouth == null) Mouth.Visibility = Visibility.Collapsed;
        else
        {
            Mouth.Data = Geometry.Parse(mouth);
            if (weather == WeatherMood.Storm) Mouth.SetResourceReference(Shape.FillProperty, "MascotEyeBrush"); else Mouth.Fill = null;
            Mouth.Visibility = Visibility.Visible;
        }

        if (rain)
        {
            UmbRot.BeginAnimation(RotateTransform.AngleProperty, Swing(-3, 3, windy ? 500 : 1500));
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i].Opacity = .85;
                drops[i].BeginAnimation(Canvas.TopProperty, new DoubleAnimation(16, 60, TimeSpan.FromMilliseconds(750)) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromMilliseconds(i * 190) }.Light());
            }
        }
        if (storm)
        {
            SweatTr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 14, TimeSpan.FromMilliseconds(1100)) { RepeatBehavior = RepeatBehavior.Forever }.Light());
            Sweat.BeginAnimation(OpacityProperty, Keys(true, (0, 0), (150, 1), (800, 1), (1100, 0)));
        }
        if (night)
        {
            var zs = new[] { Z1, Z2 };
            for (int i = 0; i < zs.Length; i++)
            {
                var delay = TimeSpan.FromMilliseconds(i * 800);
                var fade = Keys(true, (0, 0), (500, 1), (1500, 1), (2200, 0)); fade.BeginTime = delay;
                var rise = new DoubleAnimation(i == 0 ? 24 : 12, i == 0 ? 12 : 0, TimeSpan.FromMilliseconds(2200)) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = delay }.Light();
                zs[i].BeginAnimation(OpacityProperty, fade);
                zs[i].BeginAnimation(Canvas.TopProperty, rise);
            }
        }
        if (dancing && !notesFlying) AnimateNotes();
    }

    // le note salgono e svaniscono sopra la testa, come le z del sonno ma colorate
    void AnimateNotes()
    {
        var notes = new[] { N1, N2 };
        for (int i = 0; i < notes.Length; i++)
        {
            var delay = TimeSpan.FromMilliseconds(i * 900);
            var fade = Keys(true, (0, 0), (550, 1), (1350, 1), (2100, 0)); fade.BeginTime = delay;
            var rise = new DoubleAnimation(i == 0 ? 26 : 15, i == 0 ? 12 : 1, TimeSpan.FromMilliseconds(2100)) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = delay }.Light();
            notes[i].BeginAnimation(OpacityProperty, fade);
            notes[i].BeginAnimation(Canvas.TopProperty, rise);
        }
    }

    // torna al centro (quando smette di girare per lavorare o ballare)
    void GoHome()
    {
        walking = false;
        flip.ScaleX = 1;
        double from = walk.X;
        walk.BeginAnimation(TranslateTransform.XProperty, null);
        walk.X = 0;
        if (from != 0)
            walk.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(350)) { FillBehavior = FillBehavior.Stop });
    }

    // ---- ballo a tempo: la velocità del dondolio arriva dal battito della canzone ----
    // 0 = quella di sempre (testo di prima), altrimenti i millisecondi di un dondolio
    public double DanceSpeed
    {
        get => danceMs <= 0 ? 350 : danceMs;
        set
        {
            double v = value <= 0 ? 0 : Math.Clamp(value, 240, 900);   // il dondolio segue il battito, come all'inizio
            if (Math.Abs(v - danceMs) < 15) return;   // differenze minime: il dondolio non si tocca
            danceMs = v;
            if (v > 0) danceTarget = v;               // nuovo tempo: il ballo ci arriva piano, senza ripartire da capo
            if (v > 0 && mode == MascotMode.Dance && !cheering && !Eating && !dance.IsEnabled) ApplyDance();
        }
    }

    void ApplyDance()
    {
        danceTarget = DanceSpeed;
        if (dancePeriod < 120) dancePeriod = danceTarget;
        // se stava già ballando il dondolio continua da dov'è invece di ripartire da capo (era l'altro scatto)
        if (!dance.IsEnabled)
        {
            // via l'eventuale ritorno al centro ancora in corso: il ballo comanda lui il corpo
            Rot.BeginAnimation(RotateTransform.AngleProperty, null);
            Tr.BeginAnimation(TranslateTransform.YProperty, null);
            danceAmp = 0;
            danceLast = DateTime.UtcNow;
            dance.Start();
        }
        TickDance();
    }

    // un fotogramma del ballo: il corpo oscilla da una parte all'altra e saltella, e il periodo scivola piano
    // verso quello del battito. L'ampiezza sale da 0, così entrare nel ballo non è uno scatto.
    void TickDance()
    {
        var now = DateTime.UtcNow;
        double dt = Math.Clamp((now - danceLast).TotalMilliseconds, 0, 80);
        danceLast = now;
        if (dt <= 0) return;
        dancePeriod += (danceTarget - dancePeriod) * Math.Min(1, dt / 400);
        dancePhase = (dancePhase + dt / dancePeriod) % 1;
        danceAmp = Math.Min(1, danceAmp + dt / 300);
        double a = 2 * Math.PI * dancePhase;
        Rot.Angle = 8 * danceAmp * Math.Sin(a);        // dondolio, come nella prima versione
        Tr.Y = -3 * danceAmp + 3 * danceAmp * Math.Cos(a);   // saltello, uno per ogni dondolio
    }

    // sul ritornello (l'audio "si apre"): alza le due mani
    public void Celebrate()
    {
        if (celebrating) return;
        celebrating = true;
        // le due mani: il pallino (la destra) e il braccino in alto a destra (la sinistra)
        PallinoTr.BeginAnimation(TranslateTransform.YProperty, Keys(false, (0, 0), (200, -9), (520, -7), (840, -9), (1100, 0)));
        PallinoSc.BeginAnimation(ScaleTransform.ScaleXProperty, Keys(false, (0, 1), (240, 1.2), (840, 1.2), (1100, 1)));
        PallinoSc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(false, (0, 1), (240, 1.2), (840, 1.2), (1100, 1)));
        ArmRot.BeginAnimation(RotateTransform.AngleProperty, Keys(false, (0, -35), (200, -80), (520, -72), (840, -80), (1100, -35)));
        // niente pollice qui: sul ritornello alza le due mani, il pollice è solo per la calcolatrice
        armEnd.Interval = TimeSpan.FromMilliseconds(1200);
        armEnd.Stop();
        armEnd.Start();
    }

    // un trofeo nuovo: salta di gioia con le mani in alto
    public void Party()
    {
        if (quiet) return;
        Cheer();
        Celebrate();
    }

    // saluta con la mano (quando riapri il notch dopo un po')
    public void Wave()
    {
        if (waving || celebrating) return;
        waving = true;
        // la mano destra (il pallino) si alza e fa ciao: su e giù e un po' più grande, così si vede anche nel notch piccolo
        PallinoTr.BeginAnimation(TranslateTransform.YProperty, Keys(false, (0, 0), (120, -7), (900, -7), (1060, 0)));
        PallinoTr.BeginAnimation(TranslateTransform.XProperty, Keys(false, (0, 0), (130, -2), (250, 3), (370, -2), (490, 3), (610, -2), (730, 0)));
        PallinoSc.BeginAnimation(ScaleTransform.ScaleXProperty, Keys(false, (0, 1), (140, 1.25), (760, 1.25), (980, 1)));
        PallinoSc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(false, (0, 1), (140, 1.25), (760, 1.25), (980, 1)));
        armEnd.Interval = TimeSpan.FromMilliseconds(1000);
        armEnd.Stop();
        armEnd.Start();
    }

    // fine del saluto / delle mani in alto: il braccio rientra e torna tutto come prima
    void ArmDone()
    {
        armEnd.Stop();
        waving = celebrating = false;
        ArmRot.BeginAnimation(RotateTransform.AngleProperty, null);
        ArmRot.Angle = -35;
        Apply();   // rimette a posto anche la mano / il pallino
    }

    // gli hai cliccato sopra: saltella e arrossisce
    public void Poke()
    {
        if (quiet) return;   // non disturbare: niente saltelli, nemmeno se ci clicchi
        dance.Stop();   // il saltello prende il posto del ballo, poi riparte da solo
        Tr.BeginAnimation(TranslateTransform.YProperty, Keys(false, (0, 0), (140, -10), (280, 0), (400, -5), (520, 0)));
        Cheeks.BeginAnimation(OpacityProperty, Keys(false, (0, 0), (180, 1), (900, 1), (1300, 0)));
        pokeEnd.Stop();
        pokeEnd.Start();
    }

    // ---- mangia quello che metti nel portafile ----
    // la bocca si disegna solo quando serve e poi sparisce: a riposo non pesa niente
    readonly DispatcherTimer chewEnd = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    readonly ScaleTransform maw = new(0, 0, 50, 61);
    bool hungry, chewing;
    double mawOpen;
    bool Eating => hungry || chewing;

    // bocca aperta: da 0 (chiusa) a 1 (spalancata)
    public void Hungry(double open)
    {
        if (quiet) return;
        if (!hungry)
        {
            chewEnd.Stop();
            cheerEnd.Stop();
            chewing = cheering = false;
            hungry = true;
            mawOpen = 0;
            maw.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            maw.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            MawBox.Children.Clear();
            var mouth = new Canvas { RenderTransform = maw };
            mouth.Children.Add(Oval(50, 61, 11.5, 8.5, "#4A1420"));
            mouth.Children.Add(Oval(50, 66, 7, 3.2, "#FF7B8E"));   // la lingua
            MawBox.Children.Add(mouth);
            Apply();
        }
        if (Math.Abs(open - mawOpen) < .04) return;
        mawOpen = open;
        var to = new DoubleAnimation(open, TimeSpan.FromMilliseconds(140));
        maw.BeginAnimation(ScaleTransform.ScaleXProperty, to);
        maw.BeginAnimation(ScaleTransform.ScaleYProperty, to);
    }

    // niente da mangiare: richiude la bocca
    public void Calm()
    {
        if (!hungry) return;
        StopEating();
        Apply();
    }

    // l'ha preso: mastica, con le briciole che cadono, e poi è contento
    public void Chew()
    {
        if (quiet || !hungry) return;
        hungry = false;
        chewing = true;
        chewEnd.Stop();
        chewEnd.Start();
        for (int i = 0; i < 6; i++)
        {
            double side = i % 2 == 0 ? -1 : 1, ms = 520 + rnd.Next(260);
            var bit = Oval(50 + side * 5, 65, 1.7 + rnd.NextDouble(), 1.7, "#FFFFFF");
            bit.SetResourceReference(Shape.FillProperty, "AccentBrush");
            bit.Opacity = 0;
            var fall = new TranslateTransform();
            bit.RenderTransform = fall;
            var delay = TimeSpan.FromMilliseconds(i * 170);
            fall.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, side * (8 + rnd.Next(18)), TimeSpan.FromMilliseconds(ms)) { BeginTime = delay });
            fall.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 24, TimeSpan.FromMilliseconds(ms)) { BeginTime = delay, EasingFunction = new BackEase { EasingMode = EasingMode.EaseIn, Amplitude = .5 } });
            var fade = Keys(false, (0, 1), (ms * .7, 1), (ms, 0));
            fade.BeginTime = delay;
            bit.BeginAnimation(OpacityProperty, fade);
            MawBox.Children.Add(bit);
        }
        Apply();
    }

    void StopEating()
    {
        chewEnd.Stop();
        hungry = chewing = false;
        maw.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        maw.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        MawBox.Children.Clear();
        MawBox.Visibility = Visibility.Collapsed;
    }

    void PlayEating()
    {
        GoHome();
        MawBox.Visibility = Visibility.Visible;
        Eyes.Visibility = chewing ? Visibility.Collapsed : Visibility.Visible;
        HappyEyes.Visibility = chewing ? Visibility.Visible : Visibility.Collapsed;
        ScaredEyes.Visibility = Lids.Visibility = Mouth.Visibility = Dots.Visibility = Visibility.Collapsed;
        Cheeks.Opacity = chewing ? 1 : 0;
        if (!chewing) { EyeTr.Y = Glasses ? 0 : -3; return; }   // gli occhi fanno posto alla bocca
        maw.BeginAnimation(ScaleTransform.ScaleXProperty, Keys(true, (0, .5), (130, .62), (260, .5)));
        maw.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(true, (0, .12), (130, .55), (260, .12)));
        Sc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(true, (0, .95), (130, 1.02), (260, .95)));
    }

    static Ellipse Oval(double cx, double cy, double rx, double ry, string hex)
    {
        var e = new Ellipse { Width = 2 * rx, Height = 2 * ry, Fill = new SolidColorBrush(Theme.TryParse(hex)!.Value) };
        Canvas.SetLeft(e, cx - rx);
        Canvas.SetTop(e, cy - ry);
        return e;
    }

    // ---- reazioni di sistema ----
    readonly DispatcherTimer reactionEnd = new() { Interval = TimeSpan.FromMilliseconds(2000) };
    MascotReaction reaction;

    // mostra una reazione per un paio di secondi, poi torna com'era
    public void React(MascotReaction r)
    {
        if (quiet || r == MascotReaction.None) return;
        reaction = r;
        reactionEnd.Stop();
        reactionEnd.Start();
        Apply();
    }

    // la cpu scalda troppo: suda e si lamenta
    void PlayHot()
    {
        Sweat.Visibility = Visibility.Visible;
        Sweat.BeginAnimation(OpacityProperty, Keys(false, (0, 0), (180, 1), (1500, 1), (2000, 0)));
        SweatTr.BeginAnimation(TranslateTransform.YProperty, Keys(false, (0, 0), (260, 7), (900, 13), (1500, 8), (2000, 2)));
        Rot.BeginAnimation(RotateTransform.AngleProperty, Keys(false, (0, 0), (150, -3), (330, 3), (510, -2), (700, 2), (900, 0), (2000, 0)));
        Sc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(false, (0, 1), (400, .97), (900, 1), (2000, 1)));
    }

    // batteria scarica: occhi assonnati e testa che ciondola
    void PlayTired()
    {
        Lids.Visibility = Visibility.Visible;
        LidSc.ScaleY = .8;
        Mouth.Visibility = Visibility.Visible;
        Mouth.Data = Geometry.Parse("M44,61 Q50,59 56,61");
        Mouth.Fill = null;
        Rot.BeginAnimation(RotateTransform.AngleProperty, Keys(false, (0, 0), (500, -2.5), (1300, -2.5), (2000, 0)));
        Sc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(false, (0, 1), (700, .96), (1400, .99), (2000, 1)));
    }

    // ---- vita da mascotte: ogni tanto fa qualcosa da sola ----
    void IdleTick()
    {
        if (napTime != IsSleepTime) Apply();   // è scattata l'ora del sonno (o è finita): si addormenta o si sveglia subito
        if (walking && DateTime.UtcNow > walkUntil) walking = false;
        if (mode != MascotMode.Idle || cheering || walking || quiet || Eating || reaction != MascotReaction.None) return;
        // con la paura, il freddo, il sonno o il volo sta fermo: ci pensano già le animazioni del tempo
        if (weather is WeatherMood.Storm or WeatherMood.Snow || (weather == WeatherMood.Night && sleepAtNight && napTime) || (weather == WeatherMood.Rain && windy)) return;
        switch (rnd.Next(4))
        {
            case 0: if (WanderRange > 0) Wander(); else Hop(); break;
            case 1: Look(); break;
            case 2: Peek(); break;
            default: Hop(); break;
        }
    }

    void Hop() =>
        Tr.BeginAnimation(TranslateTransform.YProperty, Keys(false, (0, 0), (160, -12), (320, 0), (480, -8), (640, 0)));

    // quanto si spostano gli occhi: con gli occhiali di meno, altrimenti escono dalle lenti
    bool Glasses => Shades.Visibility == Visibility.Visible || (GearBox.Visibility == Visibility.Visible && Gear.Spot(gear) == GearSpot.Eyes);
    double Eye(double far) => Glasses ? Math.Min(far, 4) : far;

    void Look() =>
        EyeTr.BeginAnimation(TranslateTransform.XProperty, Keys(false, (0, 0), (250, -Eye(5)), (1000, -Eye(5)), (1250, Eye(5)), (1900, Eye(5)), (2150, 0)));

    // si guarda intorno con curiosità: solo gli occhi, così non disturba le animazioni del meteo
    void Peek() =>
        EyeTr.BeginAnimation(TranslateTransform.XProperty, Keys(false, (0, 0), (450, -Eye(9)), (1500, -Eye(9)), (1800, Eye(9)), (2800, Eye(9)), (3100, 0)));

    // va a spasso fino a un punto a caso, saltellando
    void Wander()
    {
        double from = walk.X, target = (rnd.NextDouble() * 2 - 1) * WanderRange, dx = target - from;
        if (Math.Abs(dx) < 20) return;
        walking = true;
        walkUntil = DateTime.UtcNow.AddMilliseconds(Math.Abs(dx) / 45 * 1000 + 1500);
        flip.ScaleX = dx > 0 ? 1 : -1;
        double ms = Math.Abs(dx) / 45 * 1000;   // 45 px al secondo
        walk.X = target;
        var go = new DoubleAnimation(from, target, TimeSpan.FromMilliseconds(ms))
        { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
        go.Completed += (_, _) => walking = false;
        walk.BeginAnimation(TranslateTransform.XProperty, go);
        Tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -8, TimeSpan.FromMilliseconds(170))
        { AutoReverse = true, RepeatBehavior = new RepeatBehavior(TimeSpan.FromMilliseconds(ms)) });
    }
}
