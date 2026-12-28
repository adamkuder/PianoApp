using Android.Content;
using Android.Content.PM;
using Android.Widget;
using PianoApp.Core;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private ScreenOrientation PreferredOrientation => (ScreenOrientation)GetPreferences(FileCreationMode.Private)!
        .GetInt("screenOrientation", (int)ScreenOrientation.SensorLandscape);

    private void ShowOrientationSettings()
    {
        var popup = new StudioPopup(this, Localizer.Text("Orientacja ekranu"), Resource.Drawable.nav_orientation);
        var form = OptionsCard(popup.Body);
        var selection = AddChoices(form, PreferredOrientation,
        [
            (ScreenOrientation.SensorLandscape, Localizer.Text("Poziomo")),
            (ScreenOrientation.SensorPortrait, Localizer.Text("Pionowo")),
            (ScreenOrientation.Unspecified, Localizer.Text("Automatycznie"))
        ]);
        popup.Secondary(Localizer.Text("Anuluj"));
        popup.Primary(Localizer.Text("Zastosuj"), () =>
        {
            var orientation = selection();
            GetPreferences(FileCreationMode.Private)!.Edit()!.PutInt("screenOrientation", (int)orientation)!.Apply();
            RequestedOrientation = orientation;
        });
        popup.Show();
    }
}
