using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Widget;
using PianoApp.Core;
using Orientation = Android.Widget.Orientation;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private LinearLayout navigation = null!, brandRow = null!, tabs = null!, courses = null!;
    private FrameLayout homeCard = null!;
    private LinearLayout heroText = null!;
    private TextView homeSong = null!, homeDetail = null!, homeEyebrow = null!;
    private Button homeContinue = null!, homeCurrentSong = null!;
    private Score? homeResumeSong;
    private string midiStatus = "";
    private readonly Dictionary<int, (Button Tab, View Underline)> navigationTabs = [];
    private readonly Dictionary<LessonFilter, (TextView Count, ProgressBar Bar)> courseProgress = [];

    private ImageButton Icon(int drawable, string description, Action action)
    {
        var button = new ImageButton(this) { ContentDescription = description, BackgroundTintList = null };
        button.SetImageResource(drawable);
        button.SetPadding(0, 0, 0, 0);
        var background = new StateListDrawable();
        background.AddState([global::Android.Resource.Attribute.StateSelected], Surface(Color.Rgb(36, 63, 69), 13));
        background.AddState([], new ColorDrawable(Color.Transparent));
        button.Background = ButtonRipple(background);
        button.StateListAnimator = global::Android.Animation.AnimatorInflater.LoadStateListAnimator(this, Resource.Animator.press);
        button.Click += (_, _) => action();
        return button;
    }

    private LinearLayout.LayoutParams IconSize() => new(D(48), D(48));

    private LinearLayout RowLayout()
    {
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        return row;
    }

    private View BuildNavigation()
    {
        navigation = Column(0);
        navigation.SetPadding(D(16), D(2), D(6), D(2));
        brandRow = RowLayout();
        navigation.AddView(brandRow);
        var logo = Label("PianoApp", 19);
        logo.Typeface = Typeface.DefaultBold;
        logo.CompoundDrawablePadding = D(8);
        logo.SetCompoundDrawablesWithIntrinsicBounds(Resource.Drawable.studio_logo, 0, 0, 0);
        logo.SetSingleLine();
        brandRow.AddView(logo, new LinearLayout.LayoutParams(0, -2, 1));
        tabs = RowLayout();
        foreach (var (index, label) in new[] { (0, Localizer.Text("Start")), (1, Localizer.Text("Biblioteka")), (3, Localizer.Text("Lekcje")) })
        {
            var tab = Button(label, () =>
            {
                if (index == currentPage) return;
                if (index == 3) OpenLessons(lessonFilter);
                else ShowPage(index);
            });
            StyleButton(tab);
            tab.TextSize = 14;
            tab.Background = ButtonRipple(new ColorDrawable(Color.Transparent));
            tab.SetPadding(D(6), 0, D(6), 0);
            var cell = Column(0);
            cell.AddView(tab, new LinearLayout.LayoutParams(-1, -2));
            var underline = new View(this) { Background = Surface(accent, 2) };
            navigationTabs.Add(index, (tab, underline));
            cell.AddView(underline, new LinearLayout.LayoutParams(-1, D(3)) { LeftMargin = D(14), RightMargin = D(14) });
            tabs.AddView(cell, new LinearLayout.LayoutParams(0, -2, 1));
        }
        navigation.AddView(tabs);
        connection = Label("", 12);
        connection.Gravity = GravityFlags.Center;
        connection.Click += (_, _) => { midi?.Refresh(); Alert("MIDI", midiStatus, Resource.Drawable.nav_sound); };
        brandRow.AddView(connection, new LinearLayout.LayoutParams(D(68), D(48)));
        UpdateMidiStatus(Localizer.Text("Szukam pianina MIDI…"));
        brandRow.AddView(Icon(Resource.Drawable.studio_gear, Localizer.Text("Ustawienia"), ShowHomeSettings), IconSize());
        return navigation;
    }

    private void UpdateMidiStatus(string status)
    {
        midiStatus = status;
        var connected = midi?.Connected == true;
        connection.Text = connected ? "●  MIDI" : "○  MIDI";
        connection.SetTextColor(connected ? accent : muted);
        connection.ContentDescription = status;
    }

    private void UpdateNavigation()
    {
        navigation.Visibility = currentPage == 2 ? ViewStates.Gone : ViewStates.Visible;
        foreach (var (index, (tab, underline)) in navigationTabs)
        {
            tab.Selected = currentPage == index;
            tab.SetTextColor(tab.Selected ? accent : muted);
            underline.Visibility = tab.Selected ? ViewStates.Visible : ViewStates.Invisible;
        }
    }

    private void ShowHomeSettings()
    {
        var popup = new StudioPopup(this, Localizer.Text("Ustawienia"), Resource.Drawable.studio_gear);
        var countdown = AddCountdownSlider(OptionsCard(popup.Body));
        countdown.ProgressChanged += (_, args) => CountdownSeconds = args.Progress;
        AddRetrySliders(popup, popup.Body, saveImmediately: true);
        var orientation = PreferredOrientation switch
        {
            global::Android.Content.PM.ScreenOrientation.SensorLandscape => Localizer.Text("Poziomo"),
            global::Android.Content.PM.ScreenOrientation.SensorPortrait => Localizer.Text("Pionowo"),
            _ => Localizer.Text("Automatycznie")
        };
        popup.Item(Resource.Drawable.nav_orientation, Localizer.Text("Orientacja ekranu"), ShowOrientationSettings, orientation);
        popup.Item(Resource.Drawable.nav_help, Localizer.Text("Jak zacząć"), Help, Localizer.Text("Pianino MIDI, nuty i tryby gry"));
        popup.Item(Resource.Drawable.nav_sound, Localizer.Text("Brzmienie fortepianu • informacje"), () => ShowGuide("Salamander Grand Piano",
            Localizer.Text("Nagrania fortepianu Yamaha C5: Alexander Holm. Salamander Grand Piano, próbki z kolekcji Tone.js audio.\n\nLicencja CC BY 3.0: https://creativecommons.org/licenses/by/3.0/\nŹródło: https://github.com/Tonejs/audio/tree/master/salamander\n\nAdaptacja w PianoApp: mono PCM 22,05 kHz, maks. 20 s, łagodne wyciszenie końcówki oraz transpozycja skrajnych dźwięków. Próbki są dołączone do aplikacji i działają offline."), Resource.Drawable.nav_sound), "Salamander Grand Piano");
        popup.Show();
    }

    private View BuildHome()
    {
        var scroll = new ScrollView(this) { FillViewport = true };
        var body = Column(0);
        body.SetPadding(D(16), D(6), D(16), D(12));
        scroll.AddView(body);
        homeCard = new FrameLayout(this) { Background = Surface(Color.Rgb(17, 32, 55), 18), ClipToOutline = true };
        homeCard.AddView(new StudioArtwork(this), new FrameLayout.LayoutParams(-1, -1));
        heroText = Column(0);
        homeEyebrow = Label("", 11);
        homeEyebrow.LetterSpacing = .1f;
        homeEyebrow.SetTextColor(accent);
        homeEyebrow.SetAllCaps(true);
        homeEyebrow.SetPadding(0, 0, 0, D(4));
        heroText.AddView(homeEyebrow);
        homeSong = Label("", 30);
        homeSong.Typeface = Typeface.Serif;
        homeSong.SetTextColor(Color.Rgb(255, 249, 239));
        homeSong.SetPadding(0, 0, 0, 0);
        homeSong.SetMaxLines(2);
        homeSong.Ellipsize = TextUtils.TruncateAt.End;
        heroText.AddView(homeSong);
        homeDetail = Label("", 13);
        homeDetail.SetPadding(0, D(6), 0, D(10));
        heroText.AddView(homeDetail);
        homeContinue = ActionButton("", () =>
        {
            if (homeResumeSong != null) ResumeFromHome();
            else OpenPlayer();
        }, primary: true);
        homeContinue.Typeface = Typeface.DefaultBold;
        homeContinue.Background = ButtonRipple(Surface(accent, 26));
        homeContinue.SetCompoundDrawablesWithIntrinsicBounds(Resource.Drawable.studio_play, 0, 0, 0);
        homeContinue.CompoundDrawablePadding = D(6);
        homeContinue.SetPadding(D(16), 0, D(20), 0);
        heroText.AddView(homeContinue, new LinearLayout.LayoutParams(-2, D(48)));
        homeCard.AddView(heroText, new FrameLayout.LayoutParams(-1, -2, GravityFlags.CenterVertical));
        body.AddView(homeCard);

        var heading = RowLayout();
        var title = Label(Localizer.Text("Twoje lekcje"), 18);
        title.Typeface = Typeface.DefaultBold;
        heading.AddView(title, new LinearLayout.LayoutParams(0, -2, 1));
        var all = Button(Localizer.Text("Wszystkie"), () => OpenLessons(LessonFilter.All));
        StyleButton(all);
        all.Background = ButtonRipple(new ColorDrawable(Color.Transparent));
        all.SetTextColor(accent);
        all.TextSize = 13;
        all.CompoundDrawablePadding = D(5);
        all.SetCompoundDrawablesWithIntrinsicBounds(0, 0, Resource.Drawable.studio_next, 0);
        heading.AddView(all);
        body.AddView(heading);
        courses = RowLayout();
        courses.AddView(CourseCard(LessonFilter.Reading, Localizer.Text("Czytanie nut"), Resource.Drawable.nav_lessons, accent));
        courses.AddView(CourseCard(LessonFilter.Chords, Localizer.Text("Akordy"), Resource.Drawable.studio_chord, Color.Rgb(163, 191, 255)));
        courses.AddView(CourseCard(LessonFilter.Songs, Localizer.Text("Utwory"), Resource.Drawable.dialog_score, Color.Rgb(249, 194, 139)));
        body.AddView(courses);
        homeCurrentSong = ActionButton("", OpenPlayer);
        body.AddView(homeCurrentSong);
        return scroll;
    }

    private void RefreshHome()
    {
        var recent = LibrarySongs().Select(song => song.LibraryId).Concat(PianoLessons.All.Select(lesson => lesson.Source))
            .Distinct().Select(id => (Id: id, Bookmark: FindBookmark(id)))
            .Where(item => item.Bookmark is { LastPlayed: > 0 })
            .OrderByDescending(item => item.Bookmark!.LastPlayed).FirstOrDefault();
        homeResumeSong = score.LibraryId == recent.Id ? score
            : LibrarySongs().FirstOrDefault(song => song.LibraryId == recent.Id);
        if (homeResumeSong == null && recent.Id != null && PianoLessons.Find(recent.Id) is { } lesson)
            homeResumeSong = LessonScore(lesson);
        var resumeSong = homeResumeSong;
        var bookmark = recent.Bookmark;
        homeSong.Text = Localizer.PieceTitle(resumeSong ?? score);
        homeCurrentSong.Visibility = resumeSong != null && resumeSong.LibraryId != score.LibraryId && score.LibraryId != Score.DemoId
            ? ViewStates.Visible : ViewStates.Gone;
        homeCurrentSong.Text = Localizer.Format("Otwórz: {0}", Localizer.PieceTitle(score));
        if (resumeSong != null && bookmark != null)
        {
            homeEyebrow.Text = Localizer.Text("Ostatnio grane");
            homeDetail.Text = $"{BookmarkLabel(resumeSong, bookmark)} • {HandLabel(bookmark.Hand)}";
            homeContinue.Text = bookmark.Completed ? Localizer.Text("Zagraj ponownie") : Localizer.Text("Kontynuuj");
        }
        else
        {
            homeEyebrow.Text = Localizer.Text("Na dobry początek");
            homeDetail.Text = $"{tempo} BPM • {HandLabel(hand)}";
            homeContinue.Text = Localizer.Text("Przejdź do gry");
        }

        var prefs = LessonPrefs;
        foreach (var (filter, card) in courseProgress)
        {
            var lessons = LessonsFor(filter);
            var done = lessons.Count(lesson => LessonDone(prefs, lesson));
            card.Count.Text = Localizer.Format("{0} z {1} lekcji", done, lessons.Length);
            card.Bar.Max = lessons.Length;
            card.Bar.Progress = done;
        }
    }

    private void ResumeFromHome()
    {
        if (homeResumeSong is not { } song) return;
        if (ReferenceEquals(score, song) && session != null && !session.Finished && !songCompleted) OpenPlayer();
        else SetScore(song, save: false, showNotice: false);
    }

    private LinearLayout CourseCard(LessonFilter filter, string title, int icon, Color color)
    {
        var card = RowLayout();
        card.SetPadding(D(12), D(10), D(10), D(10));
        card.Background = ButtonRipple(Surface(panelColor, 15));
        card.Focusable = true;
        card.Click += (_, _) => OpenLessons(filter);
        var image = new ImageView(this) { Background = Surface(Color.Argb(30, color.R, color.G, color.B), 12) };
        image.SetImageResource(icon);
        image.SetPadding(D(9), D(9), D(9), D(9));
        card.AddView(image, new LinearLayout.LayoutParams(D(44), D(44)));
        var text = Column(0);
        var name = Label(title, 15);
        name.SetPadding(0, 0, 0, 0);
        name.Typeface = Typeface.DefaultBold;
        text.AddView(name);
        var count = Label("", 12, true);
        count.SetPadding(0, D(2), 0, D(5));
        text.AddView(count);
        var progress = new ProgressBar(this, null, global::Android.Resource.Attribute.ProgressBarStyleHorizontal)
        {
            ProgressTintList = ColorStateList.ValueOf(color),
            ProgressBackgroundTintList = ColorStateList.ValueOf(Color.Rgb(65, 81, 103))
        };
        text.AddView(progress, new LinearLayout.LayoutParams(-1, D(6)));
        courseProgress.Add(filter, (count, progress));
        card.AddView(text, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = D(12), RightMargin = D(8) });
        var next = new ImageView(this);
        next.SetImageResource(Resource.Drawable.studio_right);
        card.AddView(next);
        return card;
    }

    private void AdaptHomeLayout(Configuration config)
    {
        bool wide = config.ScreenWidthDp >= 550;
        bool compact = config.ScreenHeightDp < 420;
        if (wide && tabs.Parent != brandRow)
        {
            navigation.RemoveView(tabs);
            brandRow.AddView(tabs, 1);
        }
        if (!wide && tabs.Parent != navigation)
        {
            brandRow.RemoveView(tabs);
            navigation.AddView(tabs, new LinearLayout.LayoutParams(-1, -2));
        }
        if (wide)
            tabs.LayoutParameters = new LinearLayout.LayoutParams(D(Math.Clamp(config.ScreenWidthDp - 260, 270, 360)), -2);
        homeSong.TextSize = compact ? 25 : wide ? 34 : 27;
        homeCard.SetMinimumHeight(D(compact ? Math.Clamp(config.ScreenHeightDp - 205, 158, 204) : 234));
        heroText.SetPadding(D(wide ? 24 : 16), D(compact ? 9 : 20), D(wide ? config.ScreenWidthDp * .41f : 16), D(compact ? 9 : 20));
        var horizontal = wide && config.ScreenWidthDp >= 550 * Math.Max(1f, config.FontScale);
        courses.Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
        for (var i = 0; i < courses.ChildCount; i++)
        {
            var card = (LinearLayout)courses.GetChildAt(i)!;
            var narrow = horizontal && config.ScreenWidthDp < 740 * Math.Max(1f, config.FontScale);
            card.GetChildAt(0)!.Visibility = narrow ? ViewStates.Gone : ViewStates.Visible;
            card.LayoutParameters = horizontal
                ? new LinearLayout.LayoutParams(0, -1, 1) { LeftMargin = i == 0 ? 0 : D(10) }
                : new LinearLayout.LayoutParams(-1, -2) { TopMargin = i == 0 ? 0 : D(10) };
        }
    }
}

internal sealed class StudioArtwork(global::Android.Content.Context context) : View(context)
{
    private readonly Drawable scene = context.GetDrawable(Resource.Drawable.studio_dusk)!;
    private readonly GradientDrawable shade = new(GradientDrawable.Orientation.LeftRight!,
        [Color.Argb(210, 17, 32, 55), Color.Argb(155, 17, 32, 55), Color.Argb(30, 17, 32, 55)]);

    protected override void OnDraw(Canvas canvas)
    {
        // Keep the piano in frame on panoramic screens, with extra contrast behind narrow titles.
        var scale = Math.Max(Height / 265f, Math.Min(Width / 660f, Height / 222f));
        var width = (int)(660 * scale);
        var top = (Height - (int)(265 * scale)) / 2;
        scene.SetBounds(Width - width, top, Width, Height - top);
        scene.Draw(canvas);
        if (Width < 2 * Height)
        {
            shade.SetBounds(0, 0, Width, Height);
            shade.Draw(canvas);
        }
    }
}
