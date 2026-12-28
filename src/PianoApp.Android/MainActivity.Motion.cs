using Android.Views;
using Android.Views.Animations;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private readonly DecelerateInterpolator easeOut = new();
    // Bookmarks and rapid taps need the requested state, even during an exit.
    private bool playerControlsVisible = true;
    private bool quickControlsVisible;

    private void EnterPage(View page, bool back)
    {
        var motion = page.Animate()!;
        motion.Cancel();
        page.Alpha = .5f;
        page.TranslationX = D(back ? -16 : 16);
        motion.Alpha(1)!.TranslationX(0)!.SetDuration(145)!.SetInterpolator(easeOut)!.Start();
    }

    private void SetPanelVisible(View panel, bool visible, bool animate)
    {
        var motion = panel.Animate()!;
        motion.Cancel();
        var offset = -D(panel == playerControls ? 26 : 14);
        if (!animate)
        {
            panel.Visibility = visible ? ViewStates.Visible : ViewStates.Gone;
            panel.Alpha = 1;
            panel.TranslationY = 0;
            return;
        }
        if (panel.Visibility != ViewStates.Visible)
        {
            if (!visible) return;
            panel.Alpha = 0;
            panel.TranslationY = offset;
            panel.Visibility = ViewStates.Visible;
        }
        motion.TranslationY(visible ? 0 : offset)!.Alpha(visible ? 1 : 0)!
            .SetDuration(visible ? 145 : 110)!.SetInterpolator(easeOut);
        if (!visible)
            motion.WithEndAction(new Java.Lang.Runnable(() => panel.Visibility = ViewStates.Gone));
        motion.Start();
    }

    private void SetPlayerControlsVisible(bool visible, bool animate = false)
    {
        playerControlsVisible = visible;
        footerKeyboard.Visibility = visible ? ViewStates.Gone : ViewStates.Visible;
        SetPanelVisible(playerControls, visible, animate);
        collapseButtons.Animate()!.Cancel();
        if (animate)
            collapseButtons.Animate()!.Rotation(visible ? 0 : 180)!.SetDuration(145)!.SetInterpolator(easeOut)!.Start();
        else collapseButtons.Rotation = visible ? 0 : 180;
        collapseButtons.ContentDescription = visible ? Core.Localizer.Text("Ukryj przyciski gry") : Core.Localizer.Text("Pokaż przyciski gry");
    }
}
