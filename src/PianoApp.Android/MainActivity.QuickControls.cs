using Android.Content;
using Android.Views;
using Android.Widget;
using PianoApp.Core;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private LinearLayout quickControls = null!;
    private Button quickSlower = null!, quickFaster = null!;
    private ImageButton quickToggle = null!, quickKeyboard = null!, footerKeyboard = null!;
    private TextView quickTempo = null!;
    private readonly Dictionary<Hand, Button> quickHands = [];

    private void AddQuickControls(LinearLayout controls, LinearLayout toolbar)
    {
        quickControls = Column(4);
        quickControls.Background = Surface(panelColor, 14);
        quickControlsVisible = GetPreferences(FileCreationMode.Private)!.GetBoolean("quickControls",false);
        quickControls.Visibility = quickControlsVisible ? ViewStates.Visible : ViewStates.Gone;
        var handsRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        foreach (var (value, label, description) in new[] {
            (Hand.Left, Localizer.Text("Lewa"), Localizer.Text("Lewa ręka")), (Hand.Both, Localizer.Text("Obie"), Localizer.Text("Obie ręce")), (Hand.Right, Localizer.Text("Prawa"), Localizer.Text("Prawa ręka")) })
        {
            var button = Button(label, () => ChangeQuickSettings(value, tempo));
            button.ContentDescription = description;
            StyleButton(button, selectable: true);
            quickHands[value] = button;
            handsRow.AddView(button, QuickButtonLayout(handsRow));
        }
        quickControls.AddView(handsRow);
        var tempoRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        quickSlower = Button("−5", () => ChangeQuickSettings(hand, tempo - 5));
        quickSlower.ContentDescription = Localizer.Text("Zmniejsz tempo o 5 BPM");
        quickTempo = Label("", 12);
        quickTempo.Gravity = GravityFlags.Center;
        quickFaster = Button("+5", () => ChangeQuickSettings(hand, tempo + 5));
        quickFaster.ContentDescription = Localizer.Text("Zwiększ tempo o 5 BPM");
        StyleButton(quickSlower);
        StyleButton(quickFaster);
        foreach (var view in new View[] { quickSlower, quickTempo, quickFaster })
            tempoRow.AddView(view, QuickButtonLayout(tempoRow));
        quickControls.AddView(tempoRow, new LinearLayout.LayoutParams(-1, -2) { TopMargin = D(4) });
        quickKeyboard = Icon(Resource.Drawable.keyboard_hide, "", ToggleKeyboard);
        toolbar.AddView(quickKeyboard, IconSize());
        quickToggle = Icon(Resource.Drawable.studio_shortcuts, Localizer.Text("Skróty"), ToggleQuickControls);
        toolbar.AddView(quickToggle, IconSize());
        controls.AddView(quickControls);
    }

    private LinearLayout.LayoutParams QuickButtonLayout(LinearLayout row)
        => new(0, D(48), 1) { LeftMargin = D(row.ChildCount == 0 ? 0 : 4) };

    private void ToggleKeyboard()
    {
        practice.SetKeyboardVisible(!practice.KeyboardVisible, animate: true);
        practice.ResetNotationPan();
        RefreshQuickControls();
        SavePracticeBookmark();
    }

    private void ToggleQuickControls()
    {
        quickControlsVisible = !quickControlsVisible;
        SetPanelVisible(quickControls, quickControlsVisible, animate: true);
        RefreshQuickControls();
        SavePracticeBookmark();
    }

    private void ChangeQuickSettings(Hand selectedHand,int selectedTempo)
    {
        selectedTempo = Math.Clamp(selectedTempo,30,240);
        if (selectedHand == hand && selectedTempo == tempo) return;
        if (!practiceScore.Notes.Any(n => selectedHand == Hand.Both || n.Hand == selectedHand))
        {
            ShowNotice(Localizer.Text("W tym fragmencie nie ma nut dla wybranej ręki."));
            return;
        }
        var resume = playback.Running;
        var position = Math.Max(0,practice.Timeline.Beat);
        var waitTarget = selectedHand == hand ? CurrentWaitTarget() : null;
        if (!playback.CountingDown) Pause();
        hand = selectedHand; tempo = selectedTempo;
        ReconfigureSession(position, waitTarget);
        if (resume && !session.Finished) StartPlayback();
        else SavePracticeBookmark();
    }

    private void RefreshQuickControls()
    {
        if (quickControls == null || practice == null) return;
        RefreshPlayerHeader();
        RefreshStaffFollowButton();
        foreach (var (value, button) in quickHands) button.Selected = value == hand;
        quickTempo.Text = $"{tempo} BPM";
        quickTempo.ContentDescription = Localizer.Format("Tempo {0} uderzeń na minutę", tempo);
        quickSlower.Enabled = tempo > 30; quickFaster.Enabled = tempo < 240;
        foreach (var button in new[] { quickKeyboard, footerKeyboard })
        {
            button.Selected = practice.KeyboardVisible;
            button.SetImageResource(practice.KeyboardVisible ? Resource.Drawable.keyboard_hide : Resource.Drawable.keyboard_show);
            button.ContentDescription = practice.KeyboardVisible ? Localizer.Text("Ukryj klawiaturę ekranową") : Localizer.Text("Pokaż klawiaturę ekranową");
        }
        quickToggle.Selected = quickControlsVisible;
        quickToggle.ContentDescription = quickToggle.Selected ? Localizer.Text("Zwiń szybkie przełączniki") : Localizer.Text("Rozwiń szybkie przełączniki");
    }
}
