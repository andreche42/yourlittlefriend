using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace YourLittleFriend;

// esporta e importa i dati dell'app: un file .zip con impostazioni, portafile, promemoria, calcoli e trofei
public static class DataFile
{
    const string Mark = "yourlittlefriend", InfoName = "info.json";
    static readonly string[] Lists = { "holder.json", "calc.json", "reminders.json", "trophies.json", "missed.json" };
    static readonly string[] Folders = { "clips", "screenshots" };          // le immagini nostre che stanno nel portafile
    static readonly string[] Keys = { nameof(Settings.ApiKey), nameof(Settings.DeepLKey), nameof(Settings.LibreKey) };

    public static string BackupPath => Path.Combine(Settings.Dir, "backup-prima-di-importare.zip");

    static string In(string name) => Path.Combine(Settings.Dir, name);

    // le chiavi dei servizi online restano fuori, a meno che non si chieda di metterle
    public static void Export(string path, bool withKeys)
    {
        var tmp = path + ".tmp";
        using (var zip = new ZipArchive(File.Create(tmp), ZipArchiveMode.Create))
        {
            void Put(string name, string text)
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open());
                w.Write(text);
            }
            Put(InfoName, new JsonObject { ["app"] = Mark, ["format"] = 1, ["version"] = App.Version }.ToJsonString());
            var st = JsonNode.Parse(File.ReadAllText(In("settings.json")))!.AsObject();
            if (!withKeys) foreach (var k in Keys) st.Remove(k);
            Put("settings.json", st.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            foreach (var f in Lists) if (File.Exists(In(f))) Put(f, File.ReadAllText(In(f)));

            if (File.Exists(In("holder.json")))
                foreach (var i in JsonSerializer.Deserialize<List<HolderItem>>(File.ReadAllText(In("holder.json"))) ?? new())
                    if (i.Kind == "file" && Ours(i.Value) is var (dir, name) && File.Exists(i.Value))
                        zip.CreateEntryFromFile(i.Value, $"files/{dir}/{name}", CompressionLevel.NoCompression);   // sono png, già compressi
        }
        File.Move(tmp, path, true);
    }

    // se il percorso è di un'immagine salvata da noi: cartella e nome (la cartella dell'utente cambia da un pc all'altro)
    static (string Dir, string Name)? Ours(string path)
    {
        var p = path.Replace('/', '\\').Split('\\');
        if (p.Length < 3 || !p[^3].Equals("yourlittlefriend", StringComparison.OrdinalIgnoreCase)) return null;
        var dir = Array.Find(Folders, f => f.Equals(p[^2], StringComparison.OrdinalIgnoreCase));
        return dir == null || p[^1] is "" or "." or ".." ? null : (dir, p[^1]);
    }

    public sealed class Content
    {
        internal readonly Dictionary<string, string> Text = new();
        internal readonly List<(string Dir, string Name, byte[] Data)> Files = new();
    }

    // legge e controlla tutto prima di toccare qualcosa. se il file non va bene lancia un errore da mostrare
    public static Content Read(string path)
    {
        var bad = new Exception(Loc.L("Questo file non contiene dati di YourLittleFriend, oppure è rovinato.", "This file doesn't contain YourLittleFriend data, or it's damaged."));
        var c = new Content();
        int format;
        try
        {
            using var zip = ZipFile.OpenRead(path);
            string Get(ZipArchiveEntry e) { using var r = new StreamReader(e.Open()); return r.ReadToEnd(); }
            var info = JsonNode.Parse(Get(zip.GetEntry(InfoName) ?? throw bad))!;
            if ((string?)info["app"] != Mark) throw bad;
            format = (int)info["format"]!;
            c.Text["settings.json"] = Get(zip.GetEntry("settings.json") ?? throw bad);
            foreach (var f in Lists) if (zip.GetEntry(f) is { } e) c.Text[f] = Get(e);
            // si prendono solo file nelle nostre due cartelle, con il nome semplice
            foreach (var e in zip.Entries)
            {
                var p = e.FullName.Split('/');
                if (p.Length != 3 || p[0] != "files" || !Folders.Contains(p[1]) || p[2] == "" || p[2].IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !p[2].EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                using var s = e.Open();
                var mem = new MemoryStream();
                s.CopyTo(mem);
                c.Files.Add((p[1], p[2], mem.ToArray()));
            }
            // ogni parte deve potersi leggere davvero
            if (JsonSerializer.Deserialize<Settings>(c.Text["settings.json"]) == null) throw bad;
            Check<List<HolderItem>>("holder.json");
            Check<List<CalcEntry>>("calc.json");
            Check<List<Reminder>>("reminders.json");
            Check<List<MissedItem>>("missed.json");
            Check<TrophyState>("trophies.json");
            void Check<T>(string f) { if (c.Text.TryGetValue(f, out var t) && JsonSerializer.Deserialize<T>(t) == null) throw bad; }
        }
        catch { throw bad; }
        if (format > 1) throw new Exception(Loc.L("Questo file viene da una versione più nuova: aggiorna YourLittleFriend e riprova.", "This file comes from a newer version: update YourLittleFriend and try again."));
        return c;
    }

    // mette i dati al posto di quelli di adesso (di cui resta una copia). dopo l'app va riavviata: fino ad allora non salva più niente
    // ritocca: per cambiare qualcosa nelle impostazioni del file prima di salvarle. restituisce le impostazioni salvate
    public static Settings Apply(Content c, Action<Settings>? ritocca = null)
    {
        Export(BackupPath, true);

        var now = Settings.Current;
        var st = JsonSerializer.Deserialize<Settings>(c.Text["settings.json"])!;
        var raw = JsonNode.Parse(c.Text["settings.json"])!.AsObject();
        // nel file non ci sono chiavi: restano quelle che hai qui, ma solo se vanno allo stesso indirizzo di prima
        if (!raw.ContainsKey(nameof(Settings.ApiKey)) && st.ApiProvider == now.ApiProvider && st.ApiBase == now.ApiBase) st.ApiKey = now.ApiKey;
        if (!raw.ContainsKey(nameof(Settings.DeepLKey))) st.DeepLKey = now.DeepLKey;
        if (!raw.ContainsKey(nameof(Settings.LibreKey)) && st.LibreUrl == now.LibreUrl) st.LibreKey = now.LibreKey;
        // se qui ha già scelto se farsi contare vale la scelta di qui, col suo codice: il file non deve toccarla
        if (now.CountMe != null || now.CountId != "") (st.CountMe, st.CountId, st.Counted) = (now.CountMe, now.CountId, now.Counted);
        st.Onboarded = true;
        st.LastVersion = App.Version;   // niente "cosa c'è di nuovo" per colpa di un file vecchio
        ritocca?.Invoke(st);

        Settings.Frozen = true;
        try
        {
            foreach (var (dir, name, data) in c.Files)
            {
                Directory.CreateDirectory(In(dir));
                File.WriteAllBytes(Path.Combine(In(dir), name), data);
            }
            foreach (var f in Lists)
            {
                if (!c.Text.TryGetValue(f, out var text)) { File.Delete(In(f)); continue; }
                if (f == "holder.json")
                    text = JsonSerializer.Serialize(JsonSerializer.Deserialize<List<HolderItem>>(text)!
                        .Select(i => i.Kind == "file" && Ours(i.Value) is var (dir, name) ? i with { Value = Path.Combine(In(dir), name) } : i));
                File.WriteAllText(In(f), text);
            }
            File.WriteAllText(In("settings.json"), JsonSerializer.Serialize(st, new JsonSerializerOptions { WriteIndented = true }));
            return st;
        }
        catch { Settings.Frozen = false; throw; }
    }
}
