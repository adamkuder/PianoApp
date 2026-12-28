using Android.Graphics;
using Android.Text;
using Android.Views;
using Android.Widget;
using PianoApp.Core;
using ColorStateList = Android.Content.Res.ColorStateList;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private TextView playerTitle = null!, playerSubtitle = null!, elapsedLabel = null!;
    private ImageButton nightToggle = null!;
    private Button loopButton = null!, followStaffButton = null!;
    private LinearLayout positionInfo = null!, transport = null!, transportPanel = null!;
    private LinearLayout countdownInfo = null!;
    private TextView countdownLabel = null!;
    private int displayedSeconds;
    private View transportSpacer = null!;

    private TextView PlayerLine(int size, bool secondary = false)
    {
        var line = Label("", size, secondary);
        line.SetSingleLine();
        line.Ellipsize = TextUtils.TruncateAt.End;
        line.SetPadding(0, 0, 0, 0);
        return line;
    }

    private View BuildPlayer()
    {
        var page = Column(0);
        practice = new PracticeView(this)
        {
            KeyboardVisible = GetPreferences(global::Android.Content.FileCreationMode.Private)!.GetBoolean("keyboardVisible",true),
            DisplayMode = GetPreferences(global::Android.Content.FileCreationMode.Private)!.GetBoolean("staffView", true) ? NoteDisplay.Staff : NoteDisplay.Bars,
            KeyChanged = NoteChanged, Holds = holds, SeekRequested = SeekTo,
            SeekStarted = BeginScrub, SeekEnded = EndScrub
        };

        playerControls = Column(0);
        var toolbar = RowLayout();
        playerControls.AddView(toolbar);
        toolbar.AddView(Icon(Resource.Drawable.back_arrow, Localizer.Text("Wróć"), LeavePlayer), IconSize());
        var title = Column(0);
        playerTitle = PlayerLine(16);
        playerTitle.Typeface = Typeface.DefaultBold;
        playerSubtitle = PlayerLine(12, true);
        title.AddView(playerTitle);
        title.AddView(playerSubtitle);
        toolbar.AddView(title, new LinearLayout.LayoutParams(0, -2, 1));
        nightToggle = Icon(Resource.Drawable.studio_moon, "", () =>
        {
            practice.NightMode = !practice.NightMode;
            practice.Invalidate();
            RefreshQuickControls();
            SavePracticeBookmark();
        });
        toolbar.AddView(nightToggle, IconSize());
        AddQuickControls(playerControls, toolbar);
        toolbar.AddView(Icon(Resource.Drawable.studio_gear, Localizer.Text("Opcje ćwiczenia"), ShowOptions), IconSize());
        page.AddView(playerControls);
        page.AddView(practice, new LinearLayout.LayoutParams(-1, 0, 1));
        chordHint = Label("", 16);
        chordHint.SetTextColor(accent);
        chordHint.Gravity = GravityFlags.Center;
        chordHint.Visibility = ViewStates.Gone;
        page.AddView(chordHint);
        page.AddView(BuildTransport());
        target = Label("", 15);
        target.SetMaxLines(2);
        target.Typeface = Typeface.DefaultBold;
        holdLabel = Label("", 12);
        holdLabel.SetMaxLines(2);
        stats = Label("", 11, true);
        stats.SetMaxLines(2);
        playerDetails = Column(10);
        playerDetails.Background = Surface(panelColor, 14);
        playerDetails.AddView(target);
        playerDetails.AddView(holdLabel);
        playerDetails.AddView(stats);
        page.AddView(playerDetails);
        return page;
    }

    private View BuildTransport()
    {
        transportPanel = Column(0);
        transport = RowLayout();
        transportPanel.AddView(transport);
        transport.SetPadding(D(8), D(4), D(4), D(4));
        play = Icon(Resource.Drawable.studio_play, Localizer.Text("Rozpocznij grę"), TogglePlay);
        play.Background = ButtonRipple(Surface(accent, 24));
        transport.AddView(play, IconSize());
        positionInfo = Column(0);
        positionLabel = PlayerLine(14);
        positionLabel.Typeface = Typeface.DefaultBold;
        elapsedLabel = PlayerLine(11, true);
        positionInfo.AddView(positionLabel);
        positionInfo.AddView(elapsedLabel);
        transport.AddView(positionInfo, new LinearLayout.LayoutParams(-2, -2) { LeftMargin = D(10) });

        countdownInfo = Column(0);
        countdownInfo.Visibility = ViewStates.Gone;
        countdownLabel = PlayerLine(15);
        countdownLabel.SetTextColor(accent);
        countdownLabel.Typeface = Typeface.DefaultBold;
        countdownInfo.AddView(countdownLabel);
        var hint = Label(Localizer.Text("lub naciśnij klawisz"), 12, true);
        hint.SetPadding(0, 0, 0, 0);
        hint.SetMaxLines(2);
        countdownInfo.AddView(hint);
        transport.AddView(countdownInfo, new LinearLayout.LayoutParams(-2, -2) { LeftMargin = D(8) });

        followStaffButton = Button(Localizer.Text("Wróć do gry"), practice.FollowStaffPlayback);
        followStaffButton.ContentDescription = Localizer.Text("Pokaż aktualną pozycję gry na pięciolinii");
        followStaffButton.Visibility = ViewStates.Gone;
        StyleButton(followStaffButton);
        transport.AddView(followStaffButton, new LinearLayout.LayoutParams(-2, D(48)) { LeftMargin = D(6) });
        practice.StaffBrowsingChanged += RefreshStaffFollowButton;
        positionSlider = new SeekBar(this) { Max = 1000, ContentDescription = Localizer.Text("Pozycja utworu") };
        positionSlider.StartTrackingTouch += (_, _) => BeginScrub();
        positionSlider.StopTrackingTouch += (_, _) => EndScrub();
        positionSlider.ProgressChanged += (_, e) =>
        {
            if (!e.FromUser) return;
            SeekTo(practiceScore.Length * e.Progress / 1000);
            if (!scrub.Active) SavePracticeBookmark();
        };
        positionSlider.ProgressTintList = ColorStateList.ValueOf(accent);
        positionSlider.ThumbTintList = ColorStateList.ValueOf(accent);
        transportSpacer = new View(this);
        transport.AddView(transportSpacer, new LinearLayout.LayoutParams(0, 0, 1));

        loopButton = Button("", ShowLoopOptions);
        StyleButton(loopButton);
        loopButton.SetCompoundDrawablesWithIntrinsicBounds(Resource.Drawable.studio_repeat, 0, 0, 0);
        loopButton.CompoundDrawablePadding = D(6);
        loopButton.SetPadding(D(12), 0, D(12), 0);
        loopButton.SetMinimumWidth(D(48));
        loopButton.SetSingleLine();
        loopButton.Ellipsize = TextUtils.TruncateAt.End;
        transport.AddView(loopButton, new LinearLayout.LayoutParams(-2, D(48)));
        footerKeyboard = Icon(Resource.Drawable.keyboard_hide, "", ToggleKeyboard);
        footerKeyboard.Visibility = ViewStates.Gone;
        transport.AddView(footerKeyboard, IconSize());
        // This control stays available when both the header and keyboard are hidden.
        collapseButtons = Icon(Resource.Drawable.chevron_up, Localizer.Text("Ukryj przyciski gry"), () =>
        {
            SetPlayerControlsVisible(!playerControlsVisible, animate: true);
            SavePracticeBookmark();
        });
        transport.AddView(collapseButtons, IconSize());
        return transportPanel;
    }

    private void RefreshPlayerHeader()
    {
        playerTitle.Text = Localizer.PieceTitle(score);
        playerSubtitle.Text = $"{tempo} BPM  •  {HandLabel(hand)}  •  {ModeLabel(mode)}";
        nightToggle.Visibility = practice.DisplayMode == NoteDisplay.Staff ? ViewStates.Visible : ViewStates.Gone;
        nightToggle.SetImageResource(practice.NightMode ? Resource.Drawable.studio_sun : Resource.Drawable.studio_moon);
        nightToggle.ContentDescription = practice.NightMode ? Localizer.Text("Włącz jasne tło") : Localizer.Text("Włącz tryb nocny");
        var offset = PianoLessons.MeasureOffset(score);
        loopButton.Text = section == null ? "" : section.FirstMeasure == section.LastMeasure
            ? (offset + section.FirstMeasure).ToString() : $"{offset + section.FirstMeasure}–{offset + section.LastMeasure}";
        loopButton.ContentDescription = section == null ? Localizer.Text("Pętla taktów")
            : Localizer.Format("Pętla obejmuje takty {0}–{1}", offset + section.FirstMeasure, offset + section.LastMeasure);
        loopButton.Background = ButtonRipple(Surface(section == null ? buttonColor : Color.Rgb(32, 75, 74), 14));
        loopButton.SetTextColor(accent);
    }

    private void UpdateCountdown(double now)
    {
        var seconds = playback.SecondsLeft(now);
        if (seconds == displayedSeconds) return;
        displayedSeconds = seconds;
        countdownLabel.Text = Localizer.Format("Start za {0} s", seconds);
    }

    private void RefreshStaffFollowButton()
    {
        if (followStaffButton == null) return;
        countdownInfo.Visibility = playback.CountingDown ? ViewStates.Visible : ViewStates.Gone;
        followStaffButton.Visibility = !playback.CountingDown && practice.IsBrowsingStaff ? ViewStates.Visible : ViewStates.Gone;
        positionInfo.Visibility = playback.CountingDown || practice.IsBrowsingStaff ? ViewStates.Gone : ViewStates.Visible;
    }

    private void AdaptPlayerLayout()
    {
        var config = Resources!.Configuration!;
        AdaptHomeLayout(config);
        var wide = config.ScreenWidthDp >= 550;
        quickControls.Orientation = wide ? Orientation.Horizontal : Orientation.Vertical;
        for (var i = 0; i < quickControls.ChildCount; i++)
            quickControls.GetChildAt(i)!.LayoutParameters = wide
                ? new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = D(i * 12) }
                : new LinearLayout.LayoutParams(-1, -2) { TopMargin = D(i * 4) };
        // Keep enough room to scrub on small phones, even with both restore buttons visible.
        var stacked = config.ScreenWidthDp < 450;
        var sliderParent = stacked ? transportPanel : transport;
        if (positionSlider.Parent != sliderParent)
        {
            (positionSlider.Parent as ViewGroup)?.RemoveView(positionSlider);
            sliderParent.AddView(positionSlider, stacked ? 0 : transport.IndexOfChild(transportSpacer),
                stacked ? new LinearLayout.LayoutParams(-1, D(40)) : new LinearLayout.LayoutParams(0, D(48), 1));
        }
        transportSpacer.Visibility = stacked ? ViewStates.Visible : ViewStates.Gone;
        var infoWidth = wide ? 126 : 82;
        positionInfo.LayoutParameters = new LinearLayout.LayoutParams(D(infoWidth), -2) { LeftMargin = D(8) };
        countdownInfo.LayoutParameters = new LinearLayout.LayoutParams(
            D(wide ? 148 : Math.Clamp(config.ScreenWidthDp - 252, 94, 120)), -2) { LeftMargin = D(8) };
        followStaffButton.SetMaxWidth(D(infoWidth));
        loopButton.SetMaxWidth(D(stacked ? Math.Clamp(config.ScreenWidthDp - infoWidth - 164, 48, 124) : 114));
        playerDetails.Visibility = practice.IsLandscape || config.ScreenHeightDp < 540 ? ViewStates.Gone : ViewStates.Visible;
    }
}
