using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using PianoApp.Core;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private enum LessonFilter { All, Reading, Chords, Songs }
    private LessonFilter lessonFilter = LessonFilter.Reading;
    private readonly Dictionary<LessonFilter, Button> lessonFilters = [];
    private LinearLayout lessonHeader = null!, lessonTabs = null!;
    private ListView lessonList = null!;
    private TextView lessonCount = null!;
    private LessonAdapter lessonRows = null!;
    private string? expandedPiece;
    private Hand? lessonHand;
    private string sessionLesson = "";
    private Hand sessionLessonHand;
    private bool wholeLessonRun, lessonResultSaved;
    private ISharedPreferences LessonPrefs => GetSharedPreferences("lessonProgress",FileCreationMode.Private)!;
    private static string ProgressKey(string source,Hand selected,PracticeMode selectedMode) => $"{source}|{selected}|{selectedMode}";

    private static string StageRequirement(PianoLesson lesson) =>
        Localizer.Format("Aby zaliczyć ten etap, wybierz „{0}”.", Localizer.Text(RepertoirePiece.Step(lesson.SuggestedHand)));

    private void OpenLessons(LessonFilter filter)
    {
        lessonFilter = filter;
        if (currentPage == 3) RefreshLessons(focusNext: true);
        else ShowPage(3);
    }

    private void OpenPieceLessons(Score song)
    {
        if (PianoLessons.Find(song.Source)?.Piece is not { } piece) return;
        expandedPiece = piece.Id;
        OpenLessons(LessonFilter.Songs);
        ScrollToPiece(piece);
    }

    private void TogglePiece(RepertoirePiece piece)
    {
        expandedPiece = expandedPiece == piece.Id ? null : piece.Id;
        RefreshLessons();
        ScrollToPiece(piece);
    }

    private void ScrollToPiece(RepertoirePiece piece)
    {
        for (var i = 0; i < lessonRows.Count; i++)
            if (lessonRows[i].Progress.Lesson.Piece == piece)
            {
                lessonList.SetSelection(i);
                break;
            }
    }

    private View BuildLessons()
    {
        var page = CatalogPage();
        var tools = RowLayout();
        lessonTabs = RowLayout();
        lessonTabs.Background = Surface(panelColor, 13);
        foreach (var (filter, title) in new[]
        {
            (LessonFilter.Reading, Localizer.Text("Czytanie nut")),
            (LessonFilter.Chords, Localizer.Text("Akordy")),
            (LessonFilter.Songs, Localizer.Text("Utwory")),
            (LessonFilter.All, Localizer.Text("Wszystkie"))
        })
        {
            var button = CatalogToggle(title, () => OpenLessons(filter));
            lessonFilters[filter] = button;
            lessonTabs.AddView(button);
        }
        tools.AddView(lessonTabs);
        tools.AddView(Icon(Resource.Drawable.studio_shortcuts, Localizer.Text("Opcje lekcji"), ShowLessonOptions), IconSize());
        lessonCount = CatalogText(false);
        lessonHeader = CatalogHeader(page, Label(Localizer.Text("Lekcje"), 23), tools, lessonCount);
        lessonRows = new LessonAdapter(this);
        lessonList = CatalogList(lessonRows);
        page.AddView(lessonList, new LinearLayout.LayoutParams(-1, 0, 1));
        return page;
    }

    private void ShowLessonOptions()
    {
        var popup = new StudioPopup(this, Localizer.Text("Opcje lekcji"), Resource.Drawable.studio_shortcuts);
        var form = OptionsCard(popup.Body, Localizer.Text("Ręka do ćwiczenia"));
        var selection = AddChoices<Hand?>(form, lessonHand,
            [(null, Localizer.Text("Zalecana")), (Hand.Left, Localizer.Text("Lewa")),
             (Hand.Both, Localizer.Text("Obie")), (Hand.Right, Localizer.Text("Prawa"))]);
        PopupMessage(popup.Body, Localizer.Text("Zaliczenie: co najmniej 90% za pełny przebieg bez przewijania i pętli. Lekcje rytmu zaliczamy w trybie Rytm. Wynik ocenia poprawność naciśnięć; długość, technika i użyty palec nie są oceniane. Postęp jest lokalny, osobny dla ręki i trybu."), true);
        popup.Secondary(Localizer.Text("Anuluj"));
        popup.Primary(Localizer.Text("Zastosuj"), () =>
        {
            lessonHand = selection();
            RefreshLessons();
        });
        popup.Show();
    }

    private static bool LessonDone(ISharedPreferences prefs, PianoLesson lesson) =>
        Enum.GetValues<Hand>().Any(h => Enum.GetValues<PracticeMode>().Any(m =>
            prefs.GetBoolean("done:" + ProgressKey(lesson.Source, h, m), false)));

    private static PianoLesson[] LessonsFor(LessonFilter filter) =>
        PianoLessons.All.Where(lesson => filter switch
        {
            LessonFilter.Reading => lesson.Group == PianoLessons.ReadingGroup,
            LessonFilter.Songs => lesson.Group is PianoLessons.PreparationGroup or PianoLessons.RepertoireGroup,
            LessonFilter.Chords => lesson.Group is PianoLessons.ChordsGroup or PianoLessons.InversionsGroup or PianoLessons.ChordPracticeGroup,
            _ => true
        }).ToArray();

    private sealed record LessonEntry(LessonProgress Progress, int Number, bool Current, string? Group,
        int Best, string BestDetails, string? Overview = null);

    private PracticeBookmark? LessonBookmark(ISharedPreferences prefs, PianoLesson lesson)
    {
        var bookmark = FindBookmark(lesson.Source);
        if (bookmark != null || prefs.GetString("lastSource", "") != lesson.Source) return bookmark;
        // Older versions saved a single lesson position without a per-song bookmark.
        var view = defaultPracticeView with
        {
            Display = lesson.PreferredDisplay ?? (lesson.Group == PianoLessons.ReadingGroup ? NoteDisplay.Staff : defaultPracticeView.Display)
        };
        return new PracticeBookmark(prefs.GetFloat("lastBeat", 0), null,
            (Hand)prefs.GetInt("lastHand", (int)lesson.SuggestedHand), (PracticeMode)prefs.GetInt("lastMode", (int)lesson.Mode),
            prefs.GetInt("lastTempo", lesson.Tempo), 0, 0, view, LastPlayed: 1);
    }

    private void RefreshLessons(bool focusNext = false)
    {
        foreach (var (filter, button) in lessonFilters)
        {
            button.Selected = lessonFilter == filter;
            button.Typeface = button.Selected ? Typeface.DefaultBold : Typeface.Default;
        }

        var prefs = LessonPrefs;
        var course = LessonsFor(lessonFilter).Select(lesson =>
            new LessonProgress(lesson, LessonDone(prefs, lesson), LessonBookmark(prefs, lesson))).ToArray();
        var next = LessonProgress.Next(course);
        if (lessonFilter == LessonFilter.Songs && focusNext && next?.CanResume == true && expandedPiece == null)
            expandedPiece = next.Lesson.Piece?.Id;
        var count = Localizer.Format("{0} z {1} lekcji", course.Count(item => item.Passed), course.Length);
        lessonCount.Text = lessonHand is { } selected ? $"{count} • {HandLabel(selected)}" : count;
        var rows = new List<LessonEntry>(course.Length);
        string? group = null;
        var number = 0;
        var nextIndex = 0;
        var pieces = course.Where(item => item.Lesson.Piece != null).ToLookup(item => item.Lesson.Piece!);
        var pieceNumber = 0;
        foreach (var item in course)
        {
            string? heading = null;
            if (lessonFilter == LessonFilter.Songs && item.Lesson.Piece is { } piece)
            {
                if (group != piece.Id)
                {
                    group = piece.Id;
                    var steps = pieces[piece];
                    var complete = steps.Count(s => s.Passed);
                    var total = steps.Count();
                    var progress = Localizer.Format("{0} z {1} lekcji", complete, total);
                    var overview = $"{Localizer.Text(piece.Composer)}  ·  {progress}";
                    var current = next?.Lesson.Piece == piece;
                    if (current) nextIndex = rows.Count;
                    rows.Add(new(item with { Passed = complete == total }, ++pieceNumber, current, null, -1, "", overview));
                    number = 0;
                }
                if (expandedPiece != piece.Id) continue;
            }
            else if ((lessonFilter is LessonFilter.All or LessonFilter.Songs) && item.Lesson.Group != group)
            {
                group = item.Lesson.Group;
                heading = Localizer.Text(group);
                number = 0;
            }
            var best = -1;
            var details = "";
            foreach (var h in Enum.GetValues<Hand>())
            foreach (var m in Enum.GetValues<PracticeMode>())
            {
                if (!item.Lesson.AcceptsHand(h)) continue;
                var key = ProgressKey(item.Lesson.Source, h, m);
                var value = prefs.GetInt("best:" + key, -1);
                if (value <= best) continue;
                best = value;
                details = Localizer.Format("Najlepiej {0}% • {1} • {2} • {3} BPM", best,
                    HandLabel(h), ModeLabel(m), prefs.GetInt("bpm:" + key, item.Lesson.Tempo));
            }
            if (item == next) nextIndex = rows.Count;
            rows.Add(new(item, ++number, item == next, heading, best, details));
        }
        lessonRows.Items = rows;
        lessonRows.NotifyDataSetChanged();
        if (focusNext)
        {
            var start = Math.Max(0, nextIndex - 1);
            lessonList.SetSelection(start);
        }
    }

    private void PracticeLesson(LessonProgress progress, bool resume)
    {
        var lesson = progress.Lesson;
        if (resume && progress.CanResume)
        {
            Pause();
            LoadSong(LessonScore(lesson), progress.Bookmark);
            OpenPlayer();
        }
        else StartLesson(lesson, lessonHand ?? lesson.SuggestedHand);
    }

    private StudioPopup LessonPopup(PianoLesson lesson, Hand selected, Action<Hand>? chooseHand = null)
    {
        var popup = new StudioPopup(this, Localizer.LessonTitle(lesson), Resource.Drawable.nav_lessons, width: 540);
        var summary = OptionsCard(popup.Body);
        var canChoose = lesson.Fragment != null && chooseHand != null;
        var info = $"{ModeLabel(lesson.Mode)}  •  {lesson.Tempo} BPM";
        var line = Label(canChoose ? info : $"{HandLabel(selected)}  •  {info}", 14);
        line.SetTextColor(accent);
        line.Typeface = Typeface.DefaultBold;
        summary.AddView(line);
        if (canChoose)
            AddChoices(summary, selected, [(Hand.Left, Localizer.Text("Lewa ręka")), (Hand.Both, Localizer.Text("Obie ręce")),
                (Hand.Right, Localizer.Text("Prawa ręka"))], chooseHand);
        PopupMessage(summary, Localizer.LessonInstructions(lesson));
        if (!lesson.AcceptsHand(selected)) PopupMessage(summary, StageRequirement(lesson), true);
        if (lesson.Piece is { } piece)
            popup.Item(Resource.Drawable.dialog_score, Localizer.Text("Nuty źródłowe"), () =>
            {
                try { StartActivity(new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(piece.SheetUrl))); }
                catch (ActivityNotFoundException) { Alert(Localizer.Text("Nuty źródłowe"), piece.SheetUrl); }
            }, $"{Localizer.Text(piece.Composer)}  ·  {piece.Edition}");
        return popup;
    }

    private void ShowLessonDetails(LessonEntry entry)
    {
        var progress = entry.Progress;
        var lesson = progress.Lesson;
        var selected = lessonHand ?? lesson.SuggestedHand;
        var popup = progress.CanResume ? LessonPopup(lesson, progress.Bookmark!.Hand)
            : LessonPopup(lesson, selected, value => selected = value);
        if (entry.Best >= 0) PopupMessage(popup.Body, entry.BestDetails, true);
        if (progress.CanResume)
        {
            var saved = progress.Bookmark!;
            var place = BookmarkLabel(LessonScore(lesson), saved);
            PopupMessage(popup.Body, $"{place}  •  {HandLabel(saved.Hand)}").SetTextColor(accent);
            popup.Secondary(Localizer.Text("Od początku"), () => PracticeLesson(progress, resume: false));
        }
        else popup.Secondary(Localizer.Text("Wróć"));
        if (progress.CanResume) popup.Primary(Localizer.Text("Kontynuuj"), () => PracticeLesson(progress, true));
        else popup.Primary(Localizer.Text("Ćwicz"), () => StartLesson(lesson, selected));
        popup.Show();
    }

    private sealed class LessonAdapter(MainActivity host) : BaseAdapter<LessonEntry>
    {
        public IReadOnlyList<LessonEntry> Items { get; set; } = [];
        public override int Count => Items.Count;
        public override LessonEntry this[int position] => Items[position];
        public override long GetItemId(int position) => position;
        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var card = convertView as LessonCard ?? new LessonCard(host);
            card.Bind(Items[position]);
            return card;
        }
    }

    private sealed class LessonCard : LinearLayout
    {
        private readonly MainActivity host;
        private readonly TextView heading, level, title, detail;
        private readonly ImageView check, arrow;
        private readonly View stripe;
        private readonly Button action;
        private LessonEntry entry = null!;

        public LessonCard(MainActivity owner) : base(owner)
        {
            host = owner;
            Orientation = Orientation.Vertical;
            heading = owner.Label("", 15);
            heading.SetTextColor(owner.accent);
            heading.Typeface = Typeface.DefaultBold;
            heading.SetPadding(owner.D(2), owner.D(6), 0, owner.D(6));
            AddView(heading);

            var card = owner.RowLayout();
            card.Background = owner.ButtonRipple(owner.Surface(owner.panelColor, 14));
            card.ClipToOutline = true;
            card.Focusable = true;
            card.SetMinimumHeight(owner.D(64));
            card.Click += (_, _) =>
            {
                if (entry.Overview != null) owner.TogglePiece(entry.Progress.Lesson.Piece!);
                else owner.ShowLessonDetails(entry);
            };
            AddView(card);
            stripe = new View(owner);
            stripe.SetBackgroundColor(owner.accent);
            card.AddView(stripe, new LayoutParams(owner.D(4), -1));
            level = owner.Label("", 14);
            level.Gravity = GravityFlags.Center;
            level.Typeface = Typeface.DefaultBold;
            level.SetPadding(0, 0, 0, 0);
            check = new ImageView(owner) { Background = owner.Surface(owner.catalogTint, 18) };
            check.SetImageResource(Resource.Drawable.studio_check);
            check.SetPadding(owner.D(7), owner.D(7), owner.D(7), owner.D(7));
            foreach (var badge in new View[] { level, check })
                card.AddView(badge, new LayoutParams(owner.D(36), owner.D(36)) { LeftMargin = owner.D(12) });
            title = owner.CatalogText(true);
            detail = owner.CatalogText(false);
            title.SetPadding(0, owner.D(10), 0, 0);
            detail.SetPadding(0, owner.D(3), 0, owner.D(10));
            owner.AddCatalogText(card, title, detail);
            action = owner.Button("", () => owner.PracticeLesson(entry.Progress, entry.Progress.CanResume));
            owner.StyleButton(action);
            action.Background = owner.ButtonRipple(new ColorDrawable(Color.Transparent));
            action.SetTextColor(owner.accent);
            action.Typeface = Typeface.DefaultBold;
            card.AddView(action, new LayoutParams(-2, owner.D(48)));
            arrow = new ImageView(owner);
            arrow.SetImageResource(Resource.Drawable.studio_right);
            card.AddView(arrow, new LayoutParams(owner.D(18), owner.D(18)) { LeftMargin = owner.D(5), RightMargin = owner.D(12) });
        }

        public void Bind(LessonEntry item)
        {
            entry = item;
            var progress = entry.Progress;
            var lesson = progress.Lesson;
            heading.Text = item.Group;
            heading.Visibility = item.Group == null ? ViewStates.Gone : ViewStates.Visible;
            stripe.Visibility = item.Current ? ViewStates.Visible : ViewStates.Invisible;
            level.Visibility = progress.Passed ? ViewStates.Gone : ViewStates.Visible;
            check.Visibility = progress.Passed ? ViewStates.Visible : ViewStates.Gone;
            level.Text = item.Number.ToString();
            level.Background = host.Surface(item.Current ? host.accent : host.catalogBase, 18);
            level.SetTextColor(item.Current ? host.accentInk : host.catalogSub);
            var expanded = item.Overview != null && host.expandedPiece == lesson.Piece?.Id;
            arrow.Rotation = expanded ? 90 : 0;
            var nested = host.lessonFilter == LessonFilter.Songs && lesson.Piece != null && item.Overview == null;
            SetPadding(nested ? host.D(18) : 0, 0, 0, 0);
            if (item.Overview != null)
            {
                title.Text = Localizer.Text(lesson.Piece!.Title);
                detail.Text = item.Overview;
                action.Visibility = ViewStates.Gone;
                return;
            }
            var name = Localizer.LessonTitle(lesson);
            // The course number is already in the circular badge.
            if (lesson.Group == PianoLessons.ChordPracticeGroup && name.Length > 3 && char.IsDigit(name[0]) && name[1] == '.')
                name = name[2..].TrimStart();
            title.Text = nested ? Localizer.RepertoireStep(lesson) : name;
            var status = progress.Passed ? Localizer.Text("Zaliczone")
                : progress.CanResume ? Localizer.Text("W trakcie")
                : item.Current ? Localizer.Text("Następna lekcja") : Localizer.Text("Do przećwiczenia");
            var bpm = progress.CanResume ? progress.Bookmark!.Tempo : lesson.Tempo;
            detail.Text = progress.Passed && item.Best >= 0 ? $"{status}  ·  {item.Best}%" : $"{status}  ·  {bpm} BPM";
            var compact = host.Resources!.Configuration!.ScreenWidthDp < 480;
            action.Visibility = item.Current && !compact ? ViewStates.Visible : ViewStates.Gone;
            action.Text = progress.CanResume ? Localizer.Text("Kontynuuj") : Localizer.Text("Ćwicz");
            action.ContentDescription = $"{action.Text} • {name}";
        }
    }

    private static string HandLabel(Hand h) => h==Hand.Left?Localizer.Text("lewa ręka"):h==Hand.Right?Localizer.Text("prawa ręka"):Localizer.Text("obie ręce");
    private static string ModeLabel(PracticeMode m) => m==PracticeMode.Wait?Localizer.Text("Czekaj"):m==PracticeMode.Rhythm?Localizer.Text("Rytm"):Localizer.Text("Bez czekania");
    private void StartLesson(PianoLesson lesson,Hand chosen)
    {
        SetScore(LessonScore(lesson), save: false, showNotice: false, restore: false,
            initialHand: chosen, initialMode: lesson.Mode,
            initialDisplay: lesson.PreferredDisplay ?? (lesson.Group == PianoLessons.ReadingGroup ? NoteDisplay.Staff : null));
    }

    private void TrackLessonSession(bool fromStart)
    {
        var lesson = PianoLessons.Find(score.Source);
        sessionLesson = lesson?.Source ?? "";
        practice.HidePitchHints = lesson?.HidePitchHints == true;
        sessionLessonHand=hand;
        wholeLessonRun=fromStart && section==null;
        lessonResultSaved=false;
    }

    private void SaveLessonBookmark()
    {
        if(session==null || practice==null || sessionLesson.Length==0 || score.Source!=sessionLesson) return;
        var beat=session.Finished && section==null ? 0 : Math.Max(0,practice.Timeline.Beat)+(section?.Start ?? 0);
        LessonPrefs.Edit()!.PutString("lastSource",sessionLesson)!.PutInt("lastHand",(int)sessionLessonHand)!
            .PutInt("lastMode",(int)session.Mode)!.PutInt("lastTempo",session.Tempo)!
            .PutFloat("lastBeat",(float)Math.Min(beat,score.Length))!.Apply();
    }

    private string SaveLessonResult()
    {
        var lesson=PianoLessons.Find(sessionLesson);
        if(lesson==null) return "";
        if(!wholeLessonRun || section!=null) return Localizer.Text("\nĆwiczony fragment. Zagraj lekcję od początku bez przewijania, aby zapisać wynik.");
        var percent=LessonAssessment.Accuracy(session.Notes.Count,session.Correct,session.Wrong);
        var correctHand = lesson.AcceptsHand(sessionLessonHand);
        var passed=correctHand && LessonAssessment.Passed(percent,session.Finished,wholeLessonRun,session.Mode,lesson.Mode);
        if(!lessonResultSaved)
        {
            lessonResultSaved=true;
            var prefs=LessonPrefs;var key=ProgressKey(sessionLesson,sessionLessonHand,session.Mode);var edit=prefs.Edit()!;
            if(percent>prefs.GetInt("best:"+key,-1) || percent==prefs.GetInt("best:"+key,-1) && session.Tempo>prefs.GetInt("bpm:"+key,0))
                edit.PutInt("best:"+key,percent)!.PutInt("bpm:"+key,session.Tempo);
            edit.PutInt("attempts:"+key,prefs.GetInt("attempts:"+key,0)+1);
            if(passed)edit.PutBoolean("done:"+key,true);
            edit.Apply();
        }
        return Localizer.Format("\nWynik: {0}% • {1} • {2}\n", percent, HandLabel(sessionLessonHand), ModeLabel(session.Mode))
            +(!correctHand ? StageRequirement(lesson) : passed ? Localizer.Text("Lekcja zaliczona ✓")
                : lesson.Mode==PracticeMode.Rhythm && session.Mode!=PracticeMode.Rhythm
                    ? Localizer.Text("Do zaliczenia wybierz tryb Rytm.") : Localizer.Text("Spróbuj ponownie — cel to co najmniej 90%."));
    }
}
