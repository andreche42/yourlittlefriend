using System.Windows.Media.Animation;

namespace YourLittleFriend;

public static class Anim
{
    // per le animazioni che non finiscono mai (galleggiare, dondolare, meteo): 30 fotogrammi al secondo invece di
    // quelli dello schermo. l'occhio non se ne accorge e il processore lavora circa la metà.
    // quelle brevi (aprire, chiudere, salutare) restano a piena velocità
    public static T Light<T>(this T a) where T : Timeline
    {
        Timeline.SetDesiredFrameRate(a, 30);
        return a;
    }
}
