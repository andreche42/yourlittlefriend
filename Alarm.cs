using System.IO;
using System.Media;

namespace YourLittleFriend;

// la suoneria dei promemoria. non c'è nessun file audio: le note si calcolano quando serve e si buttano appena smette
public sealed class Alarm
{
    const int Rate = 16000;
    const double Length = 2.6;   // secondi di un giro: due volte le quattro note, poi una pausa
    SoundPlayer? player;

    public bool Ringing => player != null;

    public void Start()
    {
        if (player != null) return;
        try
        {
            player = new SoundPlayer(new MemoryStream(Tune()));
            player.PlayLooping();   // suona da sola, in ripetizione, finché non la si ferma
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

    // un piccolo wav mono a 16 bit (83 KB)
    static byte[] Tune()
    {
        int n = (int)(Rate * Length);
        var wav = new byte[44 + n * 2];
        using var w = new BinaryWriter(new MemoryStream(wav));
        w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(n * 2);
        ReadOnlySpan<double> notes = stackalloc double[] { 1046.5, 1318.5, 1568, 2093 };   // do mi sol do
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Rate, v = 0;
            for (int k = 0; k < 8; k++)
            {
                double at = t - (k * .14 + (k >= 4 ? .34 : 0));
                if (at < 0) break;
                double a = 2 * Math.PI * notes[k % 4] * at;
                // il colpo di una campanella: parte secco e si spegne piano
                v += Math.Min(at / .004, 1) * Math.Exp(-6 * at) * (Math.Sin(a) + .3 * Math.Exp(-6 * at) * Math.Sin(2.76 * a));
            }
            double end = Math.Min(1, (Length - t) / .05);   // sfuma in fondo: ricominciando non fa "clic"
            w.Write((short)(Math.Clamp(v * .42 * end, -1, 1) * 32000));
        }
        return wav;
    }
}
