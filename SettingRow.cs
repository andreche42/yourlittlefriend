using System.Windows;
using System.Windows.Controls;

namespace YourLittleFriend;

// una riga delle impostazioni: icona, titolo, spiegazione e il comando (interruttore, cursore, pulsante...) a destra.
// con Stacked il comando va sotto al testo, a tutta larghezza. il disegno sta in SettingsWindow.xaml
public class SettingRow : ContentControl
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(string), typeof(SettingRow), new PropertyMetadata(""));
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(SettingRow), new PropertyMetadata(""));
    public static readonly DependencyProperty NoteProperty = DependencyProperty.Register(nameof(Note), typeof(string), typeof(SettingRow), new PropertyMetadata(""));
    public static readonly DependencyProperty StackedProperty = DependencyProperty.Register(nameof(Stacked), typeof(bool), typeof(SettingRow), new PropertyMetadata(false));

    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Note { get => (string)GetValue(NoteProperty); set => SetValue(NoteProperty, value); }
    public bool Stacked { get => (bool)GetValue(StackedProperty); set => SetValue(StackedProperty, value); }

    public void Text(string title, string note = "") => (Title, Note) = (title, note);
}
