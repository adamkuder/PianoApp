using Android.Animation;
using Android.Content;
using Android.Graphics;
using Android.Views;
using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed partial class PracticeView(Context context) : View(context)
{
    private readonly Paint paint = new(PaintFlags.AntiAlias);
    private readonly Paint keyLabel = new(PaintFlags.AntiAlias)
    {
        Color = Color.Rgb(44, 61, 68), TextAlign = Paint.Align.Center
    };
    public PracticeSession? Session { get; set; }
    public KeyboardRange Range { get; set; } = new(60, 71);
    public HoldGuide Holds { get; set; } = new();
    private NoteDisplay displayMode;
    public NoteDisplay DisplayMode
    {
        get => displayMode;
        set
        {
            if (displayMode != value)
            {
                displayMode = value;
                FollowStaffPlayback();
            }
            ContentDescription = value == NoteDisplay.Staff
                ? Localizer.Text("Pięciolinia. Przeciągnij w bok, aby obejrzeć zapis.")
                : Localizer.Text("Opadające nuty. Przeciągnij, aby przewinąć utwór.");
            Invalidate();
        }
    }
    public bool NightMode { get; set; }
    public bool PlaybackActive { get; set; }
    public bool HidePitchHints { get; set; }
    public bool ShowPitchHints => DisplayMode != NoteDisplay.Staff || !HidePitchHints;
    public FallingTimeline Timeline { get; } = new();
    public Action<int, bool>? KeyChanged { get; set; }
    public Action<double>? SeekRequested { get; set; }
    public Action? SeekStarted { get; set; }
    public Action? SeekEnded { get; set; }
    private readonly Dictionary<int, int> pointers = [];
    private readonly List<(RectF rect, int pitch)> touchKeys = [];
    private readonly Color mint = Color.Rgb(154, 230, 193), blue = Color.Rgb(142, 184, 243);
    private bool scrubbing;
    private float dragY;
    private double dragBeat;
    private readonly float density = context.Resources!.DisplayMetrics!.Density;
    private readonly int staffTouchSlop = ViewConfiguration.Get(context)!.ScaledTouchSlop;
    private float D(float value) => value * density;
    private KeyboardRange? cachedRange;
    private IReadOnlyList<PianoKey> cachedLayout = [];
    private Dictionary<int,PianoKey> cachedLanes = [];
    private PracticeSession? windowSession;
    private NoteWindow noteWindow = new(Array.Empty<Note>());
    private readonly Dictionary<int,Hand> keyTargets = [];
    private readonly RectF noteRect = new();
    private readonly string[] pitchNames = Enumerable.Range(0,128).Select(Localizer.NoteName).ToArray();
    private bool keyboardVisible = true;
    private float keyboardReveal = 1;
    private ValueAnimator? keyboardSlide;
    public bool KeyboardVisible
    {
        get => keyboardVisible;
        set => SetKeyboardVisible(value, animate: false);
    }

    internal void SetKeyboardVisible(bool visible, bool animate)
    {
        keyboardSlide?.Cancel();
        if (keyboardVisible != visible)
        {
            keyboardVisible = visible;
            foreach (var pitch in pointers.Values.Distinct()) KeyChanged?.Invoke(pitch, false);
            pointers.Clear();
            touchKeys.Clear();
            Parent?.RequestDisallowInterceptTouchEvent(false);
        }
        var target = visible ? 1f : 0f;
        var start = keyboardReveal;
        if (!animate || start == target || !IsShown)
        {
            SetKeyboardReveal(target);
            return;
        }
        var slide = ValueAnimator.OfFloat(0, 1)!;
        keyboardSlide = slide;
        slide.SetDuration((long)Math.Max(60, 165 * Math.Abs(target - start)));
        slide.SetInterpolator(new global::Android.Views.Animations.DecelerateInterpolator());
        slide.Update += (_, _) => SetKeyboardReveal(start + (target - start) * slide.AnimatedFraction);
        slide.Start();
    }
    private void SetKeyboardReveal(float value)
    {
        keyboardReveal = value;
        Invalidate();
    }
    protected override void OnDetachedFromWindow()
    {
        ClearRetryFeedback();
        keyboardSlide?.Cancel();
        keyboardReveal = keyboardVisible ? 1 : 0;
        base.OnDetachedFromWindow();
    }
    private KeyboardFrame Keyboard => KeyboardFrame.At(Height, Math.Min(D(70), Height * .42f), keyboardReveal);
    private float KeyTop => Keyboard.Top;
    private float PixelsPerBeat => Math.Max(1, KeyTop / 5);
    private Color HandColor(Hand hand) => hand == Hand.Left ? blue : mint;

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        canvas.DrawColor(DisplayMode == NoteDisplay.Staff ? StaffPaper : Color.Rgb(21, 34, 41));
        if (Session == null) return;
        if (cachedRange != Range)
        {
            cachedRange = Range;
            cachedLayout = PianoLayout.Create(Range);
            cachedLanes = cachedLayout.ToDictionary(k => k.Pitch);
        }
        if (windowSession != Session)
        {
            windowSession = Session;
            noteWindow = new NoteWindow(Session.Notes);
        }
        var layout = cachedLayout;
        var lanes = cachedLanes;
        var now = Timeline.Beat;
        var scale = PixelsPerBeat;
        canvas.Save();
        canvas.ClipRect(0, 0, Width, KeyTop);
        if (DisplayMode == NoteDisplay.Staff)
        {
            canvas.Translate(D(retryFrame.OffsetDp), 0);
            DrawStaff(canvas);
        }
        else
        {
        foreach (var key in layout.Where(k => !k.Black))
        {
            paint.Color = Color.Rgb(36, 52, 61);
            paint.StrokeWidth = 1;
            canvas.DrawLine((float)key.Left * Width, 0, (float)key.Left * Width, KeyTop, paint);
        }
        for (var beat = Math.Floor(now); beat <= now + 6; beat++)
        {
            var y = KeyTop - (float)(beat - now) * scale;
            paint.Color = Color.Rgb(43, 61, 70);
            canvas.DrawLine(0, y, Width, y, paint);
        }
        var end = noteWindow.End(now+6);
        for (var i = noteWindow.First(now); i < end; i++)
        {
            var note = Session.Notes[i];
            if (Session.WasHit(i) || note.Beat + note.Duration < now || note.Beat > now + 6) continue;
            if (!lanes.TryGetValue(note.Pitch, out var key)) continue;
            var bounds = PianoLayout.NoteBounds(note, now, KeyTop, scale);
            DrawNote(canvas, key, (float)bounds.Top, (float)bounds.Bottom, note.Hand, retryFeedback?.IsTrigger(note) == true);
        }
        // A played note keeps its tail above its key. As time passes the tail descends
        // into the keyboard, independently of waiting for the next note or other hand.
        foreach (var hold in Holds.Active.Values)
        {
            if (hold.RemainingSeconds <= 0 || !lanes.TryGetValue(hold.Pitch, out var key)) continue;
            var length = (float)(hold.RemainingSeconds * Session.Tempo / 60) * scale;
            DrawNote(canvas, key, KeyTop - length, KeyTop, hold.Hand);
            paint.Color = Color.White;
            paint.StrokeWidth = D(2);
            var left = (float)(key.Left + key.Width * .12) * Width;
            var right = (float)(key.Left + key.Width * .88) * Width;
            canvas.DrawLine(left, KeyTop - length, right, KeyTop - length, paint);
        }
        }
        canvas.Restore();

        if (keyboardReveal <= 0) return;
        var keyboard = Keyboard;
        var targets = keyTargets;
        targets.Clear();
        if (ShowPitchHints)
            foreach (var note in Session.Targets) targets.TryAdd(note.Pitch,note.Hand);
        var keyIndex = 0;
        var keyboardWidth = Width;
        keyLabel.TextSize = Math.Min(D(10), (float)layout[0].Width * keyboardWidth * .4f);
        foreach (var key in layout)
        {
            var left = (float)key.Left * keyboardWidth;
            var width = (float)key.Width * keyboardWidth;
            if (keyIndex == touchKeys.Count) touchKeys.Add((new RectF(),key.Pitch));
            var rect = touchKeys[keyIndex].rect;
            rect.Set(left + 1, keyboard.Top, left + width - 1, keyboard.Bottom(key.Black) - 1);
            touchKeys[keyIndex++] = (rect,key.Pitch);
            var hand = Holds.Active.TryGetValue(key.Pitch, out var hold) ? hold.Hand
                : targets.GetValueOrDefault(key.Pitch, key.Pitch < 60 ? Hand.Left : Hand.Right);
            var held = Session.Held.Contains(key.Pitch);
            var lit = held || targets.ContainsKey(key.Pitch);
            var edge = held ? D(1) : D(3);
            var radius = Math.Min(D(3), width * .22f);
            paint.Color = key.Black ? Color.Rgb(8, 14, 23) : Color.Rgb(148, 166, 178);
            canvas.DrawRoundRect(rect, radius, radius, paint);
            paint.Color = held && Session.HeldHitIndex(key.Pitch) >= 0 ? CorrectPressColor
                : lit ? HandColor(hand) : key.Black ? Color.Rgb(30, 42, 57) : Color.Rgb(241, 245, 246);
            canvas.DrawRoundRect(left + 1, keyboard.Top, left + width - 1, keyboard.Bottom(key.Black) - 1 - edge, radius, radius, paint);
            if (held)
            {
                paint.Color = Color.Argb(150, 16, 51, 61);
                canvas.DrawRoundRect(rect.Left + width * .2f, rect.Top + D(5),
                    rect.Right - width * .2f, rect.Top + D(8), D(1), D(1), paint);
            }
            DrawKeyHold(canvas, rect, key.Pitch);
            if (!key.Black && (width >= D(18) || key.Pitch % 12 == 0))
            {
                canvas.DrawText(pitchNames[key.Pitch], left + width / 2, keyboard.Bottom(false) - D(8), keyLabel);
            }
        }
        if (touchKeys.Count > keyIndex) touchKeys.RemoveRange(keyIndex,touchKeys.Count-keyIndex);
        paint.Color = Color.Rgb(244, 197, 104);
        paint.StrokeWidth = D(2);
        canvas.DrawLine(0, KeyTop, Width, KeyTop, paint);
    }

    private void DrawNote(Canvas canvas, PianoKey key, float top, float bottom, Hand hand, bool retry = false)
    {
        var left = (float)(key.Left + key.Width * .12) * Width;
        var right = (float)(key.Left + key.Width * .88) * Width;
        paint.Color = retry ? RetryColor : HandColor(hand);
        noteRect.Set(left, top, right, Math.Max(top + D(3), bottom));
        canvas.DrawRoundRect(noteRect, D(3), D(3), paint);
        if (right - left >= D(20) && bottom - top >= D(17))
        {
            paint.Color = Color.Rgb(19, 40, 45);
            paint.TextSize = D(9);
            canvas.DrawText(pitchNames[key.Pitch], left + D(2), Math.Min(bottom - D(4), top + D(12)), paint);
        }
    }

    private void DrawKeyHold(Canvas canvas, RectF rect, int pitch)
    {
        if (!Holds.Active.TryGetValue(pitch, out var hold)) return;
        var y = rect.Top + (float)hold.Progress * rect.Height();
        canvas.Save();
        canvas.ClipRect(rect);
        paint.Color = Color.Argb(65, 15, 50, 60);
        canvas.DrawRect(rect.Left, rect.Top, rect.Right, y, paint);
        paint.Color = Color.Rgb(244, 197, 104);
        paint.StrokeWidth = D(2);
        canvas.DrawLine(rect.Left, y, rect.Right, y, paint);
        canvas.Restore();
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e == null) return false;
        if (DisplayMode == NoteDisplay.Staff && HandleStaffTouch(e)) return true;
        if (e.ActionMasked == MotionEventActions.Down && e.GetY() < KeyTop)
        {
            scrubbing = true;
            dragY = e.GetY();
            dragBeat = Timeline.Beat;
            SeekStarted?.Invoke();
            Parent?.RequestDisallowInterceptTouchEvent(true);
            return true;
        }
        if (scrubbing)
        {
            if (e.ActionMasked == MotionEventActions.Move)
            {
                var delta = (e.GetY() - dragY) / PixelsPerBeat;
                SeekRequested?.Invoke(Math.Max(0, dragBeat + delta));
            }
            if (e.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel)
            {
                scrubbing = false;
                SeekEnded?.Invoke();
                Parent?.RequestDisallowInterceptTouchEvent(false);
                PerformClick();
            }
            return true;
        }
        if (e.ActionMasked == MotionEventActions.Cancel)
        {
            foreach (var pitch in pointers.Values.Distinct()) KeyChanged?.Invoke(pitch, false);
            pointers.Clear();
            return true;
        }
        var index = e.ActionIndex;
        var id = e.GetPointerId(index);
        if (KeyboardVisible && e.ActionMasked is MotionEventActions.Down or MotionEventActions.PointerDown)
        {
            var key = touchKeys.LastOrDefault(k => k.rect.Contains(e.GetX(index), e.GetY(index)));
            if (key.rect != null)
            {
                Parent?.RequestDisallowInterceptTouchEvent(true);
                var alreadyHeld = pointers.ContainsValue(key.pitch);
                pointers[id] = key.pitch;
                if (!alreadyHeld) KeyChanged?.Invoke(key.pitch, true);
            }
        }
        if (e.ActionMasked is MotionEventActions.Up or MotionEventActions.PointerUp)
        {
            if (pointers.Remove(id, out var pitch) && !pointers.ContainsValue(pitch)) KeyChanged?.Invoke(pitch, false);
            if (pointers.Count == 0) Parent?.RequestDisallowInterceptTouchEvent(false);
            PerformClick();
        }
        Invalidate();
        return true;
    }

    public override bool PerformClick() { base.PerformClick(); return true; }

    public override bool OnGenericMotionEvent(MotionEvent? e)
    {
        if (e?.ActionMasked == MotionEventActions.Scroll)
        {
            if (DisplayMode == NoteDisplay.Staff)
            {
                if (e.GetY() >= KeyTop) return base.OnGenericMotionEvent(e);
                var horizontal = e.GetAxisValue(Axis.Hscroll);
                var delta = horizontal != 0 ? horizontal : e.GetAxisValue(Axis.Vscroll);
                if (delta != 0) ScrollStaff(-delta);
                return true;
            }
            SeekStarted?.Invoke();
            SeekRequested?.Invoke(Math.Max(0, Timeline.Beat - e.GetAxisValue(Axis.Vscroll)));
            SeekEnded?.Invoke();
            return true;
        }
        return base.OnGenericMotionEvent(e);
    }
}
