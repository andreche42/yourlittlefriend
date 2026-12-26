using System.Windows;

namespace YourLittleFriend;

// "ci sono modifiche non salvate": si vede chiudendo le impostazioni con la x
public static class Unsaved
{
    // true = salva, false = annulla le modifiche, null = popup chiuso con la x o con Esc (si torna alle impostazioni)
    public static bool? Ask(Window owner) => YourLittleFriend.Ask.Show(owner, Loc.L("Impostazioni", "Settings"),
        Loc.L("Ci sono delle modifiche non salvate", "There are unsaved changes"),
        Loc.L("Se annulli, tornano com'erano prima.", "If you cancel, they go back to how they were."),
        Loc.L("Salva", "Save"), Loc.L("Annulla", "Cancel"));
}
