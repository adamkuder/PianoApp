using ColorStateList = Android.Content.Res.ColorStateList;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using PianoApp.Core;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private ViewFlipper pages = null!;
    private TextView chordHint = null!;
    private int currentPage, playerOrigin;
    private LinearLayout playerDetails = null!;
    private LinearLayout playerControls = null!;
    private ImageButton collapseButtons = null!;
    private readonly Color accent = Color.Rgb(144, 228, 199);
    private readonly Color panelColor = Color.Rgb(29, 43, 61);
    private readonly Color buttonColor = Color.Rgb(37, 53, 71);
    private readonly Color accentInk = Color.Rgb(15, 35, 34);

    private GradientDrawable Surface(int color, int radius = 20)
    {
        var background = new GradientDrawable();
        background.SetColor(color);
        background.SetCornerRadius(D(radius));
        background.SetStroke(D(1), Color.Argb(32, 190, 215, 236));
        return background;
    }

    private GradientDrawable AccentSurface()
    {
        var fill = Surface(accent, 13);
        fill.SetOrientation(GradientDrawable.Orientation.LeftRight!);
        fill.SetColors([Color.Rgb(157, 238, 199), Color.Rgb(126, 219, 218)]);
        return fill;
    }

    private LinearLayout Column(int padding = 20)
    {
        var column = new LinearLayout(this) { Orientation = Orientation.Vertical };
        column.SetPadding(D(padding), D(padding), D(padding), D(padding));
        return column;
    }

    private Button ActionButton(string text, Action action, bool primary = false)
    {
        var button = Button(text, action);
        button.TextSize = 15;
        StyleButton(button, primary);
        button.SetMinimumHeight(D(54));
        button.SetPadding(D(14), D(9), D(14), D(9));
        button.LayoutParameters = new LinearLayout.LayoutParams(-1, -2) { TopMargin = D(10) };
        return button;
    }

    private RippleDrawable ButtonRipple(Drawable background)
        => new(ColorStateList.ValueOf(Color.Argb(32, 190, 215, 236)), background, null);

    private void StyleButton(Button button, bool primary = false, bool selectable = false)
    {
        int[][] states = [[-global::Android.Resource.Attribute.StateEnabled], [global::Android.Resource.Attribute.StateSelected], []];
        button.SetAllCaps(false);
        button.SetMinHeight(D(48));
        button.SetMinWidth(0);
        button.SetMinimumWidth(0);
        button.SetPadding(D(6), 0, D(6), 0);
        button.SetTextColor(new ColorStateList(states, [muted, selectable || primary ? accentInk : foreground, primary ? accentInk : foreground]));
        var background = new StateListDrawable();
        background.AddState(states[0], Surface(panelColor, 13));
        if (selectable) background.AddState(states[1], AccentSurface());
        background.AddState(states[2], primary ? AccentSurface() : Surface(buttonColor, 13));
        button.Background = ButtonRipple(background);
        button.BackgroundTintList = null;
        button.StateListAnimator = global::Android.Animation.AnimatorInflater.LoadStateListAnimator(this, Resource.Animator.press);
    }

    private Func<T> AddChoices<T>(LinearLayout parent, T selected, (T Value, string Label)[] options, Action<T>? changed = null)
    {
        var group = new RadioGroup(this) { Orientation = Orientation.Horizontal, Background = Surface(catalogBase, 13) };
        group.SetPadding(D(3), D(3), D(3), D(3));
        parent.AddView(group);
        var values = new Dictionary<int, T>();
        int[][] states = [[global::Android.Resource.Attribute.StateChecked], []];
        foreach (var (value, label) in options)
        {
            var button = new RadioButton(this) { Id = View.GenerateViewId(), Text = label, TextSize = 13, Gravity = GravityFlags.Center };
            button.SetAllCaps(false);
            button.SetMinimumWidth(0);
            button.SetMinWidth(0);
            button.SetMinimumHeight(D(48));
            button.SetMinHeight(D(48));
            button.SetButtonDrawable((Drawable?)null);
            button.SetPadding(D(4), D(6), D(4), D(6));
            button.SetTextColor(new ColorStateList(states, [accent, catalogSub]));
            button.CheckedChange += (_, e) => button.Typeface = e.IsChecked ? Typeface.DefaultBold : Typeface.Default;
            var background = new StateListDrawable();
            var selectedFill = Surface(catalogTint, 11);
            selectedFill.SetStroke(D(1), Color.Argb(92, 144, 228, 199));
            background.AddState(states[0], selectedFill);
            background.AddState(states[1], new ColorDrawable(Color.Transparent));
            button.BackgroundTintList = null;
            button.Background = ButtonRipple(background);
            button.StateListAnimator = global::Android.Animation.AnimatorInflater.LoadStateListAnimator(this, Resource.Animator.press);
            values.Add(button.Id, value);
            group.AddView(button, new RadioGroup.LayoutParams(0, -1, 1));
            if (EqualityComparer<T>.Default.Equals(value, selected)) group.Check(button.Id);
        }
        if (group.CheckedRadioButtonId == View.NoId) group.Check(group.GetChildAt(0)!.Id);
        group.LayoutChange += (_, _) =>
        {
            if (group.Width == 0) return;
            var stack = PopupLayout.StackChoices(group.Width / Resources!.DisplayMetrics!.Density,
                group.ChildCount, Resources.Configuration!.FontScale);
            var direction = stack ? Orientation.Vertical : Orientation.Horizontal;
            if (group.Orientation == direction) return;
            group.Orientation = direction;
            for (var i = 0; i < group.ChildCount; i++)
                group.GetChildAt(i)!.LayoutParameters = stack
                    ? new RadioGroup.LayoutParams(-1, -2) : new RadioGroup.LayoutParams(0, -1, 1);
        };
        group.CheckedChange += (_, args) =>
        {
            if (values.TryGetValue(args.CheckedId, out var value)) changed?.Invoke(value);
        };
        T Current() => values[group.CheckedRadioButtonId];
        changed?.Invoke(Current());
        return Current;
    }

    private void BuildScreen()
    {
        var frame = new FrameLayout(this);
        frame.SetFitsSystemWindows(true);
        frame.SetBackgroundColor(catalogBase);
        var root = Column(0);
        frame.AddView(root, new FrameLayout.LayoutParams(-1, -1));
        root.AddView(BuildNavigation());
        pages = new ViewFlipper(this);
        pages.AddView(BuildHome());
        pages.AddView(BuildLibrary());
        pages.AddView(BuildPlayer());
        pages.AddView(BuildLessons());
        // Pages share the same MIDI connection, score and practice session.
        root.AddView(pages, new LinearLayout.LayoutParams(-1, 0, 1));
        notice = Label("", 14);
        notice.Visibility = ViewStates.Gone;
        notice.AccessibilityLiveRegion = AccessibilityLiveRegion.Polite;
        notice.SetPadding(D(15), D(11), D(15), D(11));
        notice.CompoundDrawablePadding = D(10);
        notice.Elevation = D(8);
        frame.AddView(notice, new FrameLayout.LayoutParams(-2, -2, GravityFlags.Bottom | GravityFlags.CenterHorizontal)
            { LeftMargin = D(14), RightMargin = D(14), BottomMargin = D(66) });
        SetContentView(frame);
        AdaptPlayerLayout();
        AdaptCatalogLayout();
        UpdateNavigation();
    }

    public override void OnConfigurationChanged(global::Android.Content.Res.Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        foreach (var popup in popups) popup.Resize();
        practice.ResetNotationPan();
        AdaptPlayerLayout();
        AdaptCatalogLayout();
    }

    private void OpenPlayer()
    {
        ShowPage(2);
        playback.Reset();
        TogglePlay();
    }

    private void ShowPage(int page)
    {
        DismissCompletion();
        if (page == 2 && currentPage != 2) playerOrigin = currentPage;
        if (currentPage == 1 && page != 1) CloseLibraryKeyboard();
        if (currentPage == 2 && page != 2) Pause();
        else StopPlayback();
        session?.ClearHeld();
        holds.Clear();
        var changingPage = currentPage != page;
        var returning = currentPage == 2 || page == 0;
        currentPage = page;
        UpdateNavigation();
        if (page == 0) RefreshHome();
        if (page == 1) RefreshLibrary();
        if (page == 3) RefreshLessons(focusNext: !returning);
        pages.DisplayedChild = page;
        if (changingPage) EnterPage(pages.CurrentView!, back: returning);
        if (session != null) UpdateFeedback();
    }

    private void DismissCompletion()
    {
        var dialog = completionMenu;
        completionMenu = null;
        dialog?.Dismiss();
    }

    private void DismissMeasureRetry()
    {
        if (retryMenu is not { } popup) return;
        retryMenu = null;
        practice.ClearRetryFeedback();
        pianoSamples?.Retry.Stop();
        popup.Dismiss();
    }

    private void ShowMeasureRetry(MeasureRetry retry)
    {
        if (currentPage != 2 || !playback.Running || retryMenu != null || IsDestroyed || IsFinishing) return;
        Pause();
        var (first, firstMistake) = retry.DisplayRange(score, section);
        var title = Localizer.Format("Pierwszy błąd w takcie {0}", firstMistake);
        var popup = new StudioPopup(this, title, Resource.Drawable.studio_repeat);
        retryMenu = popup;
        PopupMessage(popup.Body, $"{Localizer.Text("Błędne nuty z rzędu")}  ×{retry.Mistakes}  •  {HandLabel(retry.Hand)}");

        void Resume(bool repeat)
        {
            if (retryMenu != popup || currentPage != 2 || IsDestroyed || IsFinishing) return;
            DismissMeasureRetry();
            if (repeat)
            {
                var start = retry.Measure.Start;
                playback.Reset();
                practice.FollowStaffPlayback();
                PrepareSession(start, start, wholeLessonRun, session.RepeatMeasure(retry));
                SaveLessonBookmark();
                SavePracticeBookmark();
            }
            StartPlayback();
        }

        popup.Cancelled = () => Resume(false);
        popup.Secondary(Localizer.Text("Graj dalej"), () => Resume(false));
        popup.Primary(Localizer.Format("Powtórz od taktu {0}", first), () => Resume(true));
        pianoSamples?.Retry.Play(retryVolumePercent);
        practice.PlayRetryFeedback(retry, () =>
        {
            if (retryMenu == popup && currentPage == 2) popup.Show();
        });
    }

    private void ShowCompletion()
    {
        if (completionMenu != null || currentPage != 2 || IsDestroyed) return;
        var popup = new StudioPopup(this, Localizer.Text("Utwór zakończony ♪"), Resource.Drawable.dialog_trophy,
            Localizer.PieceTitle(score));
        completionMenu = popup;
        popup.Closed = () => { if (completionMenu == popup) completionMenu = null; };
        var results = RowLayout();
        void Metric(string title, string value, Color color)
        {
            var block = Column(0);
            block.Background = Surface(panelColor, 13);
            block.SetPadding(D(4), D(8), D(4), D(8));
            var amount = Label(value, 19);
            amount.Typeface = Typeface.DefaultBold;
            amount.Gravity = GravityFlags.Center;
            amount.SetTextColor(color);
            block.AddView(amount);
            var label = Label(title, 12);
            label.SetTextColor(catalogSub);
            label.Gravity = GravityFlags.Center;
            block.AddView(label);
            results.AddView(block, new LinearLayout.LayoutParams(0, -1, 1) { LeftMargin = results.ChildCount == 0 ? 0 : D(6) });
        }
        Metric(Localizer.Text("Trafione"), $"{session.Correct}/{session.Notes.Count}", accent);
        Metric(Localizer.Text("Błędne"), session.Wrong.ToString(), session.Wrong > 0 ? coral : foreground);
        Metric(Localizer.Text("Pominięte"), session.Missed.ToString(), catalogSub);
        popup.Body.AddView(results);
        var result = SaveLessonResult().Trim();
        if (result.Length > 0) PopupMessage(popup.Body, result);
        popup.Secondary(Localizer.Text("Od początku"), () => { Reset(); TogglePlay(); });
        popup.Primary(PianoLessons.Next(score.Source) != null ? Localizer.Text("Następna lekcja") : Localizer.Text("Następny utwór"), PlayNextSong);
        popup.Show();
    }

    private void PlayNextSong()
    {
        DismissCompletion();
        var lesson = PianoLessons.Next(score.Source);
        if (lesson != null)
        {
            var nextPartHand = lesson.Fragment != null && PianoLessons.Find(score.Source)?.Piece == lesson.Piece
                ? hand : lesson.SuggestedHand;
            var popup = LessonPopup(lesson, nextPartHand, value => nextPartHand = value);
            popup.Secondary(Localizer.Text("Wróć"));
            popup.Primary(Localizer.Text("Ćwicz"), () => StartLesson(lesson, nextPartHand));
            popup.Show();
            return;
        }
        var next = SongQueue.Next(score, library);
        if (next == null)
        {
            ShowPage(1);
            return;
        }
        if (next.LibraryId == Score.DemoId) next = demo;
        var nextHand = next.Notes.Any(n => hand == Hand.Both || n.Hand == hand) ? hand : Hand.Both;
        SetScore(next, save: false, showNotice: false, initialHand: nextHand, initialMode: mode);
    }

    private void LeavePlayer() => ShowPage(playerOrigin);

    public override void OnBackPressed()
    {
        if (currentPage == 2) LeavePlayer();
        else if (currentPage == 1 && librarySearch.Visibility == ViewStates.Visible) CloseSearch();
        else if (currentPage != 0) ShowPage(0);
        else base.OnBackPressed();
    }
}
