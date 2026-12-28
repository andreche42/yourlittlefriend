using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace YourLittleFriend;

// "contami": quante persone usano l'app, solo se dicono sì. al contatore (cartella contatore) va un codice
// inventato a caso e nient'altro. chi lo spegne viene tolto. se il contatore non risponde si riprova al prossimo avvio.
public static class Count
{
    const string Url = "https://yourlittlefriend.INDIRIZZO.workers.dev/persone";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    static readonly SemaphoreSlim one = new(1);

    // la domanda dopo un aggiornamento (o dopo aver importato i dati): una volta sola, chiuderla vale come un no
    public static void Offer()
    {
        var st = Settings.Current;
        if (st.CountMe != null || App.Quitting) return;
        st.CountMe = Ask.Show(null, Actions.AppName, Title, Text, Yes, No, enter: false) == true;
        st.Save();
        Sync();
    }

    public static string Title => Loc.L($"Vuoi aiutare {Actions.AppName}?", $"Want to help {Actions.AppName}?");
    public static string Yes => Loc.L("Sì, contami", "Yes, count me");
    public static string No => Loc.L("No, grazie", "No, thanks");
    public static string Text => Loc.L(
        "Se dici sì ti conto tra le persone che mi usano, e il numero si vede sul sito. È anonimo: parte solo un codice inventato a caso, niente su di te o sul tuo PC.\n\nPuoi cambiare idea quando vuoi da Impostazioni → Info e aggiornamenti.",
        "If you say yes, I'll count you among the people who use me, and the number is shown on the website. It's anonymous: only a made-up random code is sent, nothing about you or your PC.\n\nYou can change your mind anytime in Settings → Info and updates.");

    // mette d'accordo il contatore con la scelta fatta: aggiunge o toglie questa persona, se non è già a posto
    public static async void Sync()
    {
        var st = Settings.Current;
        await one.WaitAsync();
        try
        {
            if (st.CountMe == true && !st.Counted)
            {
                if (st.CountId == "")
                {
                    st.CountId = Guid.NewGuid().ToString("N");
                    st.Save();   // prima di mandarlo: se l'app si chiude a metà si riprova con lo stesso codice
                }
                if (await Send(HttpMethod.Post, st.CountId)) { st.Counted = true; st.Save(); }
            }
            else if (st.CountMe != true && st.CountId != "")
            {
                if (await Send(HttpMethod.Delete, st.CountId)) { (st.CountId, st.Counted) = ("", false); st.Save(); }
            }
        }
        finally { one.Release(); }
    }

    static async Task<bool> Send(HttpMethod method, string id)
    {
        try
        {
            using var body = JsonContent.Create(new { codice = id });
            await body.LoadIntoBufferAsync();   // così parte con la sua lunghezza
            using var req = new HttpRequestMessage(method, Url) { Content = body };
            using var res = await Http.SendAsync(req);
            return res.StatusCode == HttpStatusCode.NoContent;
        }
        catch { return false; }
    }
}
