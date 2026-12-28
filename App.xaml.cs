using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;

namespace YourLittleFriend;

public partial class App : Application
{
    // versione dell'app (es. 1.1.2-beta): viene dal tag della release, o dal csproj se compili da sorgente
    public static string Version =>
        typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";

    static Mutex? single;   // una sola copia alla volta (anche l'installer lo usa per sapere se l'app è aperta)

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        single = new Mutex(true, "yourlittlefriend-single", out bool first);
        if (!first) { Shutdown(); return; }
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        YourLittleFriend.Startup.Repair();   // se l'app è appena stata aggiornata l'exe ha un altro nome: l'avvio automatico si riallinea
        YourLittleFriend.Update.CleanOldExe();   // e la copia vecchia con il nome minuscolo non resta in giro
        Theme.Apply();

        bool fresh = !Settings.Current.Onboarded;
        if (fresh)
        {
            var hello = new OnboardingWindow();   // primo avvio
            hello.ShowDialog();
            if (hello.Imported) { Restart(); return; }   // i dati importati si leggono ripartendo
            Settings.Current.LastVersion = App.Version;   // appena installata: non c'è niente di nuovo da raccontare
            Settings.Current.Save();
        }

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        if (!fresh) Hello();
        else Count.Sync();
    }

    // se l'app è appena stata aggiornata: cosa c'è di nuovo. poi, se non l'ho mai chiesto, se vuole essere contato
    async void Hello()
    {
        await WhatsNew();
        if (Settings.Current.CountMe == null) { await Task.Delay(1500); Count.Offer(); }
        else Count.Sync();
    }

    // prima apertura dopo un aggiornamento: si aprono le note della release di questa versione,
    // solo nella lingua scelta. se la release non ha note (o si è offline) non si apre niente.
    async Task WhatsNew()
    {
        var st = Settings.Current;
        var seen = st.LastVersion;
        if (seen == App.Version) return;
        st.LastVersion = App.Version;   // in ogni caso non si ripropone
        st.Save();
        if (seen != "") await Task.Delay(1500);   // l'app riparte da sola dopo l'aggiornamento: un attimo per far vedere l'omino
        try
        {
            var notes = await YourLittleFriend.Update.Notes(App.Version);
            var text = notes.Length == 0 ? "" : YourLittleFriend.Update.Pick(notes, Loc.En);
            if (text.Length == 0) return;
            new WhatsNewWindow(App.Version, text).ShowDialog();
        }
        catch { }
    }

    // l'app si sta chiudendo (esci, aggiornamento, disinstallazione, spegnimento del pc): le finestre non devono fermarla con domande
    public static bool Quitting { get; private set; }

    public static void Quit()
    {
        Quitting = true;
        Current.Shutdown();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        Quitting = true;
        base.OnSessionEnding(e);
    }

    // riavvia l'app (serve dopo il cambio di lingua)
    public static void Restart()
    {
        try { single?.ReleaseMutex(); single?.Dispose(); } catch { }   // se resta aperto, la copia nuova crede che ce ne sia già una
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true });
        Quit();
    }

    // apre il disinstallatore dell'installer (unins000.exe): la conferma la chiede lui, e solo dopo il sì chiude l'app.
    // null se l'app non è stata installata con l'installer
    public static Process? Uninstall()
    {
        var unins = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath) ?? "", "unins000.exe");
        return File.Exists(unins) ? Process.Start(new ProcessStartInfo(unins, "/SILENT /CHIEDI") { UseShellExecute = false }) : null;
    }
}
