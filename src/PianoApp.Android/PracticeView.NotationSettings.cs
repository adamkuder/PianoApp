using Android.Content;
using Android.Views;
using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed partial class PracticeView
{
    internal bool IsLandscape => Resources!.Configuration!.Orientation == Android.Content.Res.Orientation.Landscape;
    private bool settingsLoaded;
    private StaffViewScale portraitScale, landscapeScale;
    private float staffPanY;
    private readonly StaffViewport staffViewport = new();
    private bool staffGesture, staffDragging;
    private float lastStaffTouchX;
    private bool pinching;
    private float pinchDistance, pinchNoteScale, pinchY, pinchPan;
    public StaffViewScale StaffScale
    {
        get { LoadNotationSettings(); return IsLandscape ? landscapeScale : portraitScale; }
    }
    public (StaffViewScale Portrait, StaffViewScale Landscape) StaffScales
    {
        get { LoadNotationSettings(); return (portraitScale, landscapeScale); }
    }

    public void RestoreStaffScales(StaffViewScale portrait, StaffViewScale landscape)
    {
        portraitScale = portrait.Clamped();
        landscapeScale = landscape.Clamped();
        settingsLoaded = true;
        ResetNotationPan();
    }

    private void LoadNotationSettings()
    {
        if (settingsLoaded) return;
        var prefs = Context!.GetSharedPreferences("notationView", FileCreationMode.Private)!;
        portraitScale = ReadNotationScale(prefs, "portrait");
        landscapeScale = ReadNotationScale(prefs, "landscape");
        settingsLoaded = true;
    }

    private static StaffViewScale ReadNotationScale(ISharedPreferences prefs, string orientation)
    {
        var legacy = StaffViewScale.FromLegacy(prefs.GetFloat(orientation + "Zoom", 1),
            prefs.GetFloat(orientation + "Spacing", 1));
        return new StaffViewScale(
            prefs.GetFloat(orientation + "NoteScale", legacy.Notes),
            prefs.GetFloat(orientation + "LineScale", legacy.Lines),
            prefs.GetFloat(orientation + "HorizontalSpacing", legacy.Spacing)).Clamped();
    }

    public void SetStaffView(StaffViewScale scale, bool? landscape = null)
    {
        LoadNotationSettings();
        var changeLandscape = landscape ?? IsLandscape;
        scale = scale.Clamped();
        var previous = changeLandscape ? landscapeScale : portraitScale;
        if (changeLandscape) landscapeScale = scale;
        else portraitScale = scale;
        if (changeLandscape == IsLandscape && previous.Lines != scale.Lines) staffPanY = 0;
        Invalidate();
    }

    public bool IsBrowsingStaff => DisplayMode == NoteDisplay.Staff && staffViewport.IsBrowsing;
    public event Action? StaffBrowsingChanged;

    public void FollowStaffPlayback()
    {
        if (!staffViewport.IsBrowsing) return;
        staffViewport.FollowPlayback();
        StaffBrowsingChanged?.Invoke();
        Invalidate();
    }

    private void ScrollStaff(double delta)
    {
        if (Session == null) return;
        PrepareNotation();
        var wasBrowsing = staffViewport.IsBrowsing;
        staffViewport.Scroll(delta, Timeline.Beat, staffScoreLength);
        if (wasBrowsing != staffViewport.IsBrowsing) StaffBrowsingChanged?.Invoke();
        Invalidate();
    }

    private bool HandleStaffTouch(MotionEvent e)
    {
        if (e.ActionMasked == MotionEventActions.Down)
        {
            if (e.GetY() >= KeyTop) return false;
            staffGesture = true;
            staffDragging = false;
            pinching = false;
            lastStaffTouchX = e.GetX();
            Parent?.RequestDisallowInterceptTouchEvent(true);
            return true;
        }
        if (!staffGesture) return false;
        if (e.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel)
        {
            staffGesture = false;
            Parent?.RequestDisallowInterceptTouchEvent(false);
            if (!staffDragging && !pinching && e.ActionMasked == MotionEventActions.Up) PerformClick();
            return true;
        }
        if (e.ActionMasked == MotionEventActions.PointerDown && e.PointerCount == 2
            && e.GetY(0) < KeyTop && e.GetY(1) < KeyTop)
        {
            pinching = true;
            pinchDistance = Math.Max(1,PointerDistance(e));
            pinchNoteScale = StaffScale.Notes;
            pinchY = (e.GetY(0)+e.GetY(1))/2;
            pinchPan = staffPanY;
        }
        if (!pinching && e.ActionMasked == MotionEventActions.PointerUp && e.PointerCount == 2)
            lastStaffTouchX = e.GetX(e.ActionIndex == 0 ? 1 : 0);
        if (e.ActionMasked == MotionEventActions.Move && e.PointerCount == 2)
        {
            if (!pinching) return true;
            var scale = StaffScale;
            var center = (e.GetY(0) + e.GetY(1)) / 2;
            staffPanY = Math.Clamp(pinchPan + center - pinchY, -KeyTop * scale.Lines, KeyTop / 2);
            SetStaffView(scale with { Notes = pinchNoteScale * PointerDistance(e) / pinchDistance });
        }
        else if (!pinching && e.ActionMasked == MotionEventActions.Move && e.PointerCount == 1)
        {
            var x = e.GetX();
            var distance = lastStaffTouchX - x;
            if (staffDragging || Math.Abs(distance) > staffTouchSlop)
            {
                staffDragging = true;
                lastStaffTouchX = x;
                ScrollStaff(distance / StaffBeatWidth);
            }
        }
        return true;
    }
    private static float PointerDistance(MotionEvent e)
        => MathF.Sqrt(MathF.Pow(e.GetX(1)-e.GetX(0),2)+MathF.Pow(e.GetY(1)-e.GetY(0),2));
    public void ResetNotationPan() { staffPanY = 0; Invalidate(); }
}
