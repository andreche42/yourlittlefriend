using System.IO;
using System.Media;

namespace YourLittleFriend;

// una suoneria: le note (quando partono e quale nota, come numero midi), come suonano e quanto dura un giro, pausa compresa
public sealed record Tune(string Id, string It, string En, double Length, double Peak, Func<double, double, double> Voice, (double At, int Note)[] Notes);

// la suoneria dei promemoria. non c'è nessun file audio: le note si calcolano quando serve e si buttano appena smette
public sealed class Alarm
{
    const int Rate = 16000;
    SoundPlayer? player;

    public bool Ringing => player != null;

    // le voci: a = frequenza in radianti al secondo, t = secondi da quando è partita la nota
    static double Bell(double a, double t) => Math.Exp(-6 * t) * (Math.Sin(a * t) + .3 * Math.Exp(-6 * t) * Math.Sin(2.76 * a * t));
    static double MusicBox(double a, double t) => Math.Exp(-3.5 * t) * (Math.Sin(a * t) + .35 * Math.Exp(-5 * t) * Math.Sin(3 * a * t));
    static double Wood(double a, double t) => Math.Exp(-11 * t) * (Math.Sin(a * t) + .5 * Math.Exp(-25 * t) * Math.Sin(4 * a * t));
    static double Beep(double a, double t) => t > .09 ? 0 : Math.Min(1, (.09 - t) / .008) * (Math.Sin(a * t) + .33 * Math.Sin(3 * a * t) + .2 * Math.Sin(5 * a * t));
    static double Soft(double a, double t) => Math.Min(1, t / .12) * Math.Exp(-1.9 * t) * (Math.Sin(a * t) + .4 * Math.Sin(a * 1.004 * t) + .15 * Math.Sin(2 * a * t));
    static double Laser(double a, double t) => Math.Exp(-7 * t) * Math.Sin(a * (t + .05 * (1 - Math.Exp(-12 * t))) + 2 * Math.Sin(38 * t));

    public static readonly Tune[] Tunes =
    {
        new("bell",    "Campanella",  "Bell",        2.6, .7,  Bell,     new[] { (0, 84), (.14, 88), (.28, 91), (.42, 96), (.9, 84), (1.04, 88), (1.18, 91), (1.32, 96) }),
        new("box",     "Carillon",    "Music box",   4.2, .7,  MusicBox, new[] { (0, 79), (.3, 84), (.6, 88), (.9, 86), (1.2, 84), (1.5, 81), (1.8, 79), (2.4, 81), (2.7, 84), (3.0, 84) }),
        new("marimba", "Marimba",     "Marimba",     2.4, .75, Wood,     new[] { (0, 72), (.15, 76), (.3, 79), (.6, 76), (.75, 79), (.9, 84), (1.2, 81), (1.35, 79), (1.5, 76), (1.65, 72) }),
        new("clock",   "Sveglia",     "Alarm clock", 1.2, .45, Beep,     new[] { (0, 88), (.13, 88), (.26, 88), (.39, 88) }),
        new("soft",    "Dolce",       "Gentle",      4.0, .7,  Soft,     new[] { (0, 60), (.25, 67), (.5, 72), (.75, 76), (2.0, 65), (2.25, 69), (2.5, 72), (2.75, 77) }),
        new("space",   "Astronave",   "Spaceship",   2.2, .65, Laser,    new[] { (0, 72), (.18, 79), (.36, 76), (.54, 84), (1.0, 72), (1.18, 79), (1.36, 88) }),
    };

    // loop = va avanti finché non la si ferma; altrimenti un giro solo, per ascoltarla
    public void Start(string id, bool loop = true)
    {
        Stop();
        try
        {
            player = new SoundPlayer(new MemoryStream(Wav(Array.Find(Tunes, t => t.Id == id) ?? Tunes[0])));
            if (loop) player.PlayLooping(); else player.Play();
        }
        catch { Stop(); }   // pc senza audio: resta la campanellina
    }

    public void Stop()
    {
        var p = player;
        player = null;
        if (p == null) return;
        try { p.Stop(); } catch { }
        p.Stream?.Dispose();
        p.Dispose();
    }

    // un piccolo wav mono a 16 bit
    static byte[] Wav(Tune tune)
    {
        int n = (int)(Rate * tune.Length);
        var mix = new float[n];
        foreach (var (at, note) in tune.Notes)
        {
            double a = 2 * Math.PI * 440 * Math.Pow(2, (note - 69) / 12.0);
            for (int i = (int)(at * Rate); i < n; i++)
            {
                double t = i / (double)Rate - at;
                if (t >= 0) mix[i] += (float)(Math.Min(t / .004, 1) * tune.Voice(a, t));   // parte secca, ma senza "clic"
            }
        }
        double top = .001;
        foreach (var v in mix) top = Math.Max(top, Math.Abs(v));
        double gain = tune.Peak * 32767 / top;

        var wav = new byte[44 + n * 2];
        using var w = new BinaryWriter(new MemoryStream(wav));
        w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(n * 2);
        for (int i = 0; i < n; i++)
            w.Write((short)(mix[i] * gain * Math.Min(1, (n - i) / (Rate * .05))));   // sfuma in fondo, così ricominciando non si sente lo stacco
        return wav;
    }
}
