using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Media;
using Android.OS;
using Android.Provider;
using Android.Views;
using Android.Widget;
using PianoApp.Core;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Text.Json;
using System.Text.Json.Serialization;
using Path = System.IO.Path;
using Orientation = Android.Widget.Orientation;

namespace PianoApp.Mobile;

[Activity(Label = "@string/app_name", MainLauncher = true, ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize)]
public partial class MainActivity : Activity
{
    private Score score = Score.Demo();
    private Score practiceScore = Score.Demo();
    private PracticeSection? section;
    private bool songCompleted;
    private int repetition = 1;
    private PracticeSession session = null!;
    private readonly HoldGuide holds = new();
    private MidiConnection? midi;
    private readonly Handler handler = new(Looper.MainLooper!);
    private readonly Stopwatch timer = new();
    private ToneGenerator? tone;
    private PianoAccompaniment? accompaniment;
    private PianoSampleBank? pianoSamples;
    private double accompanimentStart;
    private readonly PlaybackStart playback = new();
    private RetrySettings retrySettings;
    private int retryVolumePercent;
    private int CountdownSeconds
    {
        get => GetPreferences(FileCreationMode.Private)!.GetInt("countdownSeconds", PlaybackStart.DefaultDelaySeconds);
        set => GetPreferences(FileCreationMode.Private)!.Edit()!.PutInt("countdownSeconds", value)!.Apply();
    }
    private readonly ScrubPlayback scrub = new();
    private double lastTime;
    private int lastClick = int.MinValue;
    private Hand hand;
    private PracticeMode mode;
    private int tempo = 80;
    private TextView connection = null!, target = null!, stats = null!, holdLabel = null!;
    private StudioPopup? completionMenu;
    private StudioPopup? retryMenu;
    private ImageButton play = null!;
    private PracticeView practice = null!;
    private SeekBar positionSlider = null!;
    private TextView positionLabel = null!;
    private readonly List<Score> library = [];
    private Score demo = Score.Demo();
    private bool demoEdited;
    private string LibraryPath => Path.Combine(FilesDir!.AbsolutePath, "library.json");
    private readonly Color foreground = Color.Rgb(235, 243, 240), muted = Color.Rgb(151, 173, 183);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Localizer.SetLanguage(Resources!.Configuration!.Locales!.Get(0)?.ToLanguageTag());
        RequestedOrientation = PreferredOrientation;
        var preferences = GetPreferences(FileCreationMode.Private)!;
        retryVolumePercent = RetrySound.Clamp(preferences.GetInt("retryVolumePercent", RetrySound.DefaultPercent));
        retrySettings = new RetrySettings(
            preferences.GetInt("retryMistakes", RetrySettings.Default.Mistakes),
            preferences.GetInt("retryMeasures", RetrySettings.Default.Measures)).Clamped();
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        LoadLibrary(); BuildScreen();
        defaultPracticeView = CapturePracticeView();
        LoadSong(demo, FindBookmark(demo.LibraryId));
        RefreshHome();
        tone = new ToneGenerator(global::Android.Media.Stream.Music, 55);
        pianoSamples = new PianoSampleBank(this);
        midi = new MidiConnection(this, NoteChanged, UpdateMidiStatus, () =>
        {
            session.ClearHeld(); holds.Clear(); Pause();
            practice.PostInvalidateOnAnimation();
            target.Text = Localizer.Text("Połączenie przerwane. Podłącz pianino i naciśnij Graj.");
        });
        timer.Start(); handler.Post(Tick);
    }
    private int D(float value) => (int)(value * Resources!.DisplayMetrics!.Density + .5f);
    private TextView Label(string text, int size = 14, bool secondary = false)
    {
        var view = new TextView(this) { Text = text, TextSize = size };
        view.SetTextColor(secondary ? muted : foreground); view.SetPadding(0, D(5), 0, D(5)); return view;
    }
    private Button Button(string text, Action action)
    {
        var button = new Button(this) { Text = text, TextSize = 12 };
        button.SetAllCaps(false); button.Click += (_, _) => action(); return button;
    }
    private void Reset(bool repeating = false)
    {
        if (play == null) return;
        StopPlayback();
        if (!repeating)
        {
            playback.Reset();
            practice.FollowStaffPlayback();
        }
        songCompleted = false;
        practiceScore = section?.Extract(score) ?? score;
        PrepareSession(0, null, fromStart: true);
    }
    private void SeekTo(double beat)
    {
        practice.FollowStaffPlayback();
        var resume = playback.Active && !scrub.Active;
        playback.Pause();
        songCompleted = false;
        practiceScore = section?.Extract(score) ?? score;
        var selected = practiceScore.Notes.Where(n => hand == Hand.Both || n.Hand == hand)
            .Select(n => n.Beat).Where(b => b <= Math.Max(0, beat)).DefaultIfEmpty(0).Max();
        PrepareSession(selected, selected, fromStart: beat <= .000001);
        if (resume && !session.Finished) StartPlayback();
        else UpdatePlayButton();
    }
    private void ReconfigureSession(double position, double? waitTarget)
    {
        var beat = Math.Clamp(position, 0, practiceScore.Length);
        var targetBeat = waitTarget ?? beat;
        PrepareSession(targetBeat, beat, fromStart: beat <= .000001 && targetBeat <= .000001);
    }
    private void PrepareSession(double startBeat, double? position, bool fromStart, PracticeSession? replay = null)
    {
        DismissMeasureRetry();
        DismissCompletion();
        holds.Clear();
        // The player handles preparation in real seconds, outside the musical timeline.
        session = replay ?? new PracticeSession(practiceScore, hand, mode, tempo, startBeat, countIn: false)
        {
            RetryOptions = retrySettings
        };
        ResetAccompaniment(position ?? startBeat);
        practice.Session = session;
        practice.SetNotationScore(practiceScore, PianoLessons.MeasureOffset(score) + (section?.FirstMeasure ?? 1));
        chordHint.Visibility = session.Notes.Any(n => !string.IsNullOrEmpty(n.ChordName))
            ? ViewStates.Visible : ViewStates.Gone;
        practice.NotationHand = hand;
        if (position is { } beat) practice.Timeline.Seek(beat);
        else practice.Timeline.Reset(session);
        TrackLessonSession(fromStart);
        RefreshQuickControls();
        lastClick = int.MinValue;
        UpdateFeedback();
    }
    private void BeginScrub()
    {
        DismissMeasureRetry();
        accompaniment?.Pause();
        scrub.Begin(playback.Active);
        playback.Pause();
        UpdatePlayButton();
    }
    private void EndScrub()
    {
        if (scrub.End() && !session.Finished && currentPage == 2) StartPlayback();
        else UpdatePlayButton();
        SavePracticeBookmark();
    }
    private void Pause()
    {
        if (currentPage == 2)
        {
            SaveLessonBookmark();
            SavePracticeBookmark();
        }
        StopPlayback();
    }
    private void StopPlayback()
    {
        DismissMeasureRetry();
        accompaniment?.Pause();
        playback.Pause();
        scrub.Cancel();
        UpdatePlayButton();
    }
    private void UpdatePlayButton()
    {
        if (play == null) return;
        play.SetImageResource(playback.Active ? Resource.Drawable.studio_pause : Resource.Drawable.studio_play);
        practice.PlaybackActive = playback.Active;
        practice.Invalidate();
        play.ContentDescription = playback.Active ? Localizer.Text("Wstrzymaj grę") : Localizer.Text("Rozpocznij grę");
        RefreshStaffFollowButton();
    }
    private void StartPlayback()
    {
        if (retryMenu != null || playback.Active || session.Finished || currentPage != 2) return;
        var now = timer.Elapsed.TotalSeconds;
        playback.Play(now, tempo, CountdownSeconds);
        if (playback.Running) BeginPlaying();
        else
        {
            UpdateCountdown(now);
            UpdatePlayButton();
        }
    }

    private void BeginPlaying()
    {
        accompaniment ??= new PianoAccompaniment(pianoSamples!, practiceScore, hand, accompanimentStart,
            () => ShowNotice(Localizer.Text("Nie udało się odtworzyć akompaniamentu na tym urządzeniu.")));
        lastTime = timer.Elapsed.TotalSeconds;
        accompaniment.Update(session);
        UpdatePlayButton();
        SavePracticeBookmark(markPlayed: true);
        lastPracticeCheckpoint = lastTime;
    }
    private void ResetAccompaniment(double startBeat)
    {
        accompaniment?.Dispose();
        accompaniment = null;
        accompanimentStart = startBeat;
    }
    private void TogglePlay()
    {
        if (playback.Active) { Pause(); return; }
        if (session.Finished || songCompleted) Reset();
        if (session.Notes.Count == 0) { Alert(Localizer.Text("Brak nut"), Localizer.Text("Ten utwór nie zawiera nut dla wybranej ręki."), warning: true); return; }
        StartPlayback();
    }
    private void NoteChanged(int pitch, bool on)
    {
        if (retryMenu != null && on) return;
        var starting = on && playback.TryStart(timer.Elapsed.TotalSeconds, noteOn: true);
        if (starting) BeginPlaying();
        else if (playback.Running) AdvanceTime();
        // During an opening rest the first key is only a start signal.
        if (on && playback.Running && (!starting || session.Targets.Any()))
        {
            var expected = session.Targets.Where(n => n.Pitch == pitch).ToArray();
            var canStartHold = !session.Finished && !session.Held.Contains(pitch) && expected.Length > 0;
            var previousCorrect = session.Correct;
            var retry = session.Press(pitch);
            if (canStartHold && (mode == PracticeMode.Wait || session.Correct > previousCorrect))
                holds.Start(pitch, expected.Max(n => n.Duration), tempo, expected.OrderByDescending(n => n.Duration).First().Hand);
            if (retry is { } suggestion) ShowMeasureRetry(suggestion);
        }
        else if (on) session.Held.Add(pitch);
        else
        {
            session.Release(pitch);
            holds.Release(pitch);
        }
        UpdateFeedback();
    }
    private void AdvanceTime()
    {
        var now = timer.Elapsed.TotalSeconds;
        var seconds = now - lastTime;
        session.Tick(seconds);
        holds.Tick(seconds);
        practice.Timeline.Advance(seconds, session, section == null ? null : practiceScore.Length);
        accompaniment?.Update(session, seconds);
        lastTime = now;
    }
    private void Tick()
    {
        if (IsDestroyed) return;
        var frameStart = timer.Elapsed.TotalMilliseconds;
        if (playback.CountingDown)
        {
            var now = timer.Elapsed.TotalSeconds;
            if (playback.TryStart(now)) BeginPlaying();
            else
            {
                UpdateCountdown(now);
                if (mode != PracticeMode.Wait && playback.TakePulse(now, tempo))
                    tone?.StartTone(Tone.PropBeep, 45);
                practice.PostInvalidateOnAnimation();
            }
        }
        if (playback.Running)
        {
            AdvanceTime();
            var beat = (int)Math.Floor(session.Beat);
            if (mode == PracticeMode.Rhythm && beat != lastClick)
            { lastClick = beat; tone?.StartTone(beat % 4 == 0 ? Tone.PropBeep2 : Tone.PropBeep, 45); }
            if (session.Finished && !holds.HasPending && (accompaniment?.Finished ?? true)
                && (section == null || practice.Timeline.Beat >= practiceScore.Length))
            {
                if (section != null && session.Notes.Count > 0)
                {
                    repetition++;
                    Reset(repeating: true);
                    StartPlayback();
                }
                else
                {
                    songCompleted = true;
                    Pause();
                    ShowCompletion();
                }
            }
            UpdateFeedback(throttled: true);
        }
        handler.PostDelayed(Tick, Math.Max(1,16-(long)(timer.Elapsed.TotalMilliseconds-frameStart)));
    }
    private double lastFeedbackTime = double.NegativeInfinity;
    private void UpdateFeedback(bool throttled = false)
    {
        if (session == null) return;
        practice.PostInvalidateOnAnimation();
        var feedbackTime = timer.Elapsed.TotalSeconds;
        if (throttled && feedbackTime-lastFeedbackTime < .1) return;
        lastFeedbackTime = feedbackTime;
        if (playback.Running && feedbackTime - lastPracticeCheckpoint >= 5)
        {
            SaveLessonBookmark();
            SavePracticeBookmark();
            lastPracticeCheckpoint = feedbackTime;
        }
        var position = Math.Max(0, practice.Timeline.Beat);
        var chord = session.Targets.Select(n => n.ChordName).FirstOrDefault(name => !string.IsNullOrEmpty(name));
        chordHint.Text = session.Finished || chord == null ? "" : sessionLesson.Length > 0 ? Localizer.ChordHint(chord) : chord;
        if (!scrub.Active) positionSlider.Progress = practiceScore.Length > 0 ? (int)(position / practiceScore.Length * 1000) : 0;
        var number = practice.CurrentMeasureNumber;
        positionLabel.Text = Localizer.Format("takt {0}", number) + (section == null ? "" : $"   ×{repetition}");
        static string TimeAt(double seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
        elapsedLabel.Text = $"{TimeAt(position * 60 / tempo)} / {TimeAt(practiceScore.Length * 60 / tempo)}";
        var prompt = Localizer.Text("Pauza w nutach…");
        if (practice.ShowPitchHints)
        {
            var names = string.Join("  +  ", session.Targets.GroupBy(n => n.Pitch)
                .Select(g => $"{Localizer.NoteName(g.Key)} ({g.Max(n => n.Duration) * 60 / tempo:0.00} s)"));
            if (names.Length > 0) prompt = Localizer.Text("Zagraj: ") + names;
        }
        else if (session.Targets.Any()) prompt = Localizer.Text("Czytaj nuty z pięciolinii");
        target.Text = session.Finished ? holds.HasPending ? Localizer.Text("Przytrzymaj ostatnie nuty…") : Localizer.Text("Ćwiczenie zakończone ✓")
            : prompt;
        if (playback.Running && accompaniment is { Ready: false }) target.Text = Localizer.Text("Ładowanie brzmienia fortepianu…");
        holdLabel.Text = string.Join("   •   ", holds.Active.Values.Select(h => h.RemainingSeconds > .000001
            ? Localizer.Format("Trzymaj {0}: {1:0.00} s", Localizer.NoteName(h.Pitch), h.RemainingSeconds) : Localizer.Format("{0} ✓ możesz puścić", Localizer.NoteName(h.Pitch))));
        if (holds.LastRelease is { RemainingSeconds: > .08 } released)
            holdLabel.Text += Localizer.Format("\n{0}: puszczony za wcześnie o {1:0.00} s", Localizer.NoteName(released.Pitch), released.RemainingSeconds);
        stats.Text = Localizer.Format("Trafione {0}/{1}    Błędne {2}    Pominięte {3}", session.Correct, session.Notes.Count, session.Wrong, session.Missed);
        if (mode == PracticeMode.Rhythm && session.Correct > 0) stats.Text += Localizer.Format("\nOstatnie trafienie: {0:+0;-0;0} ms (− za wcześnie, + za późno)", session.LastOffsetMs);
    }
    private void SetScore(Score next, bool save = true, bool showNotice = true, bool restore = true,
        Hand? initialHand = null, PracticeMode? initialMode = null, NoteDisplay? initialDisplay = null)
    {
        Pause();
        if (save)
        {
            var entry = next with { LibraryId = Guid.NewGuid().ToString("N") };
            try
            {
                WriteLibrary(library.Append(entry));
                library.Add(entry);
                next = entry;
            }
            catch (Exception) { Alert(Localizer.Text("Biblioteka"), Localizer.Text("Utwór jest dostępny do ćwiczenia, ale nie udało się go zapisać."), warning: true); }
        }
        LoadSong(next, restore ? FindBookmark(next.LibraryId) : null, initialHand, initialMode, initialDisplay);
        // Imports open for review and may still show a notice. Start them with Play.
        if (save) ShowPage(2);
        else OpenPlayer();
        if (showNotice && !string.IsNullOrWhiteSpace(score.Notice)) Alert(Localizer.Text("Informacje o imporcie"), Localizer.Notice(score.Notice));
    }

    private void WriteLibrary(IEnumerable<Score> songs, Score? updatedDemo = null)
    {
        // Full course scores are bundled. Only persist user-edited copies of those scores.
        var saved = songs.Where(song => !BuiltInScores.IsBundledPerformance(song)).ToList();
        if (updatedDemo != null || demoEdited) saved.Add(updatedDemo ?? demo);
        var temporaryPath = LibraryPath + ".tmp";
        using (var file = File.Create(temporaryPath))
            JsonSerializer.Serialize(file, saved, LibraryJson.Default.ListScore);
        File.Move(temporaryPath, LibraryPath, overwrite: true);
    }

    private void LoadLibrary()
    {
        var migrated = false;
        try
        {
            if (File.Exists(LibraryPath))
            {
                using var file = File.OpenRead(LibraryPath);
                var entries = JsonSerializer.Deserialize(file, LibraryJson.Default.ListScore) ?? [];
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var item in entries)
                {
                    var id = item.LibraryId;
                    if (string.IsNullOrEmpty(id))
                    {
                        id = item.Source == demo.Source ? Score.DemoId
                            : BuiltInScores.RemovalPreference(item.Source) != null || PianoLessons.Find(item.Source) != null
                                ? item.Source : Guid.NewGuid().ToString("N");
                        migrated = true;
                    }
                    if (!ids.Add(id))
                    {
                        id = Guid.NewGuid().ToString("N");
                        ids.Add(id);
                        migrated = true;
                    }
                    var entry = item with { LibraryId = id };
                    if (id == Score.DemoId) { demo = entry; demoEdited = true; }
                    else library.Add(entry);
                }
            }
        }
        catch (Exception) { Alert(Localizer.Text("Biblioteka"), Localizer.Text("Nie udało się odczytać biblioteki. Możesz ponownie importować pliki."), warning: true); }
        if (!GetPreferences(FileCreationMode.Private)!.GetBoolean("pianoManRemoved", false)
            && !library.Any(s => s.Source == BuiltInScores.PianoManSource))
            library.Add(BuiltInScores.PianoMan() with { LibraryId = BuiltInScores.PianoManSource });
        if (!GetPreferences(FileCreationMode.Private)!.GetBoolean("fallingInLoveRemoved", false)
            && !library.Any(s => s.Source == BuiltInScores.FallingInLoveSource))
            library.Add(BuiltInScores.FallingInLove() with { LibraryId = BuiltInScores.FallingInLoveSource });
        var preferences = GetPreferences(FileCreationMode.Private)!;
        library.AddRange(BuiltInScores.MissingRepertoire(library, key => preferences.GetBoolean(key, false)));
        // Older saved copies predate measure metadata; preserve any hand corrections.
        for (var i = 0; i < library.Count; i++)
            if (library[i].Source == BuiltInScores.PianoManSource && library[i].MeasureStarts == null)
            {
                var original = BuiltInScores.PianoMan();
                library[i] = library[i] with { MeasureStarts = original.MeasureStarts, TotalBeats = original.TotalBeats };
            }
        for (var i=0; i<library.Count; i++)
        {
            if (library[i].Notation != null) continue;
            var original = library[i].Source switch {
                BuiltInScores.PianoManSource => BuiltInScores.PianoMan(),
                BuiltInScores.FallingInLoveSource => BuiltInScores.FallingInLove(), _ => null };
            if (original?.Notation == null) continue;
            var saved = library[i];
            var notation = original.Notation with { Notes = original.Notation.Notes.Select(w =>
            {
                var match = saved.Notes.FirstOrDefault(n => n.Pitch == w.Note.Pitch && n.Part == w.Note.Part && n.Staff == w.Note.Staff
                    && n.Beat <= w.Note.Beat+.000001 && n.Beat+n.Duration > w.Note.Beat+.000001);
                return match == null ? w : w with { Note = w.Note with { Hand = match.Hand } };
            }).ToList() };
            library[i] = saved with { Notation = notation };
        }
        if (migrated)
        {
            try { WriteLibrary(library); }
            catch (Exception) { Alert(Localizer.Text("Biblioteka"), Localizer.Text("Nie udało się zapisać aktualizacji biblioteki."), warning: true); }
        }
    }
    private void ConfirmDeleteSong(Score item)
    {
        var popup = new StudioPopup(this, Localizer.Text("Usunąć utwór?"), Resource.Drawable.studio_remove, warning: true);
        PopupMessage(popup.Body, Localizer.Format("Usunąć „{0}” wraz z nutami i zapisanym podziałem rąk z biblioteki? Plik źródłowy w telefonie pozostanie bez zmian.", Localizer.PieceTitle(item)));
        popup.Secondary(Localizer.Text("Anuluj"));
        popup.Primary(Localizer.Text("Usuń"), () => DeleteSong(item), destructive: true);
        popup.Show();
    }

    private void DeleteSong(Score item)
    {
        var index = library.FindIndex(song => ReferenceEquals(song, item));
        if (index < 0) return;
        var updated = library.ToList();
        updated.RemoveAt(index);
        var preferences = GetPreferences(FileCreationMode.Private)!;
        var removalPreference = BuiltInScores.RemovalPreference(item.Source);
        var wasRemoved = removalPreference != null && preferences.GetBoolean(removalPreference, false);
        try
        {
            if (removalPreference != null && !preferences.Edit()!.PutBoolean(removalPreference, true)!.Commit())
                throw new IOException(Localizer.Text("Nie udało się zapamiętać usunięcia utworu wbudowanego."));
            WriteLibrary(updated);
        }
        catch (Exception)
        {
            if (removalPreference != null) preferences.Edit()!.PutBoolean(removalPreference, wasRemoved)!.Commit();
            Alert(Localizer.Text("Biblioteka"), Localizer.Text("Nie udało się zapisać usunięcia. Utwór pozostaje w bibliotece. Spróbuj ponownie."), warning: true);
            return;
        }
        library.RemoveAt(index);
        var edit = SongPrefs.Edit()!.Remove("favorite:" + item.LibraryId)!;
        // The performance is still available in Lessons and shares this bookmark.
        if (PianoLessons.Find(item.LibraryId)?.IsPerformance != true)
        {
            edit.Remove("bookmark:" + item.LibraryId);
            bookmarkCache.Remove(item.LibraryId);
        }
        edit.Apply();
        if (ReferenceEquals(score, item))
            LoadSong(demo, FindBookmark(demo.LibraryId));
        RefreshLibrary();
    }
    private void ImportFile()
    {
        Pause(); var intent = new Intent(Intent.ActionOpenDocument); intent.AddCategory(Intent.CategoryOpenable); intent.SetType("*/*"); StartActivityForResult(intent, 42);
    }
    protected override async void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == BackupRequestCode && resultCode == Result.Ok && data?.Data is { } destination)
        {
            await ExportBackup(destination);
            return;
        }
        if (requestCode != 42 || resultCode != Result.Ok || data?.Data == null) return;
        try
        {
            var uri = data.Data; var name = "Partytura.musicxml";
            using (var cursor = ContentResolver!.Query(uri, [IOpenableColumns.DisplayName], null, null, null))
                if (cursor?.MoveToFirst() == true) name = cursor.GetString(0) ?? name;
            using var input = ContentResolver!.OpenInputStream(uri) ?? throw new IOException(Localizer.Text("Nie można otworzyć pliku."));
            using var output = new MemoryStream(); var buffer = new byte[16384]; int read;
            while ((read = await input.ReadAsync(buffer)) > 0)
            {
                if (output.Length + read > ScoreImporter.MaxBytes) throw new FormatException(Localizer.Text("Maksymalny rozmiar pliku to 8 MB."));
                output.Write(buffer, 0, read);
            }
            var bytes = output.ToArray(); var imported = await Task.Run(() => ScoreImporter.Parse(bytes, name));
            if (!IsDestroyed) SetScore(imported);
        }
        catch (Exception e) { if (!IsDestroyed) Alert(Localizer.Text("Nie udało się importować"), e.Message, warning: true); }
    }
    private void PasteNotes()
    {
        Pause();
        var popup = new StudioPopup(this, Localizer.Text("Import Virtual Piano"), Resource.Drawable.dialog_paste, width: 590, editor: true);
        var form = OptionsCard(popup.Body);
        var title = PopupInput(form, Localizer.Text("Tytuł utworu"), Localizer.Text("Mój utwór"));
        title.SetSingleLine();
        var text = PopupInput(form, Localizer.Text("Zapis nutowy"), "",
            global::Android.Text.InputTypes.ClassText | global::Android.Text.InputTypes.TextFlagMultiLine);
        text.Hint = Localizer.Text("Wklej zapis: t y u [qet]…");
        text.Gravity = GravityFlags.Top | GravityFlags.Left;
        text.Typeface = Typeface.Monospace;
        text.SetMinLines(3);
        text.SetMaxLines(8);
        PopupMessage(form, Localizer.Text("Wklej sam zapis z PlayPianoSheets. [abc] = akord, {abc} = szybka sekwencja, - = pauza. Rytm przybliżony."), true);
        popup.Secondary(Localizer.Text("Otwórz stronę"), () =>
            StartActivity(new Intent(Intent.ActionView, global::Android.Net.Uri.Parse("https://playpianosheets.com/"))));
        popup.Primary(Localizer.Text("Importuj"), () =>
        {
            Score imported;
            try
            {
                imported = VirtualPianoImporter.Parse(text.Text ?? "",
                    string.IsNullOrWhiteSpace(title.Text) ? Localizer.Text("Mój utwór") : title.Text);
            }
            catch (Exception e) { popup.Error(e.Message); return; }
            popup.Dismiss();
            SetScore(imported);
        }, dismiss: false);
        popup.Show();
    }
    private void Help()
    {
        midi?.Refresh();
        var help = Localizer.Text("1. Podłącz pianino USB MIDI do telefonu przez adapter OTG. Aplikacja wykrywa je automatycznie.\n\n2. Importuj MusicXML / MXL / MIDI / TXT albo wklej zapis PlayPianoSheets. Biblioteka działa offline. Klawiatura mieści wszystkie oktawy potrzebne w utworze.\n\n3. Wybierz rękę, tempo i tryb. Czekaj: właściwe klawisze, akord jednocześnie. Bez czekania: nuty płyną w tempie. Rytm: metronom i ocena czasu ±180 ms. W ustawieniach wybierz czas odliczania od 0 do 10 sekund. Przy 0 gra rusza od razu. Naciśnięcie klawisza na ekranie lub pianinie MIDI pomija odliczanie.\n\nCzas przy nazwie nuty określa, ile ją trzymać. Pasek przesuwa się po klawiszu do końca tego czasu. Zbyt wczesne puszczenie wyświetla komunikat, ale nie zmienia punktacji trafień. W zapisie Virtual Piano czasy są przybliżone. Pedał nie jest oceniany. PDF/zdjęcia wymagają konwersji OMR do MusicXML. Bluetooth MIDI nie jest parowany z aplikacji.");
        ShowGuide(Localizer.Text("Jak ćwiczyć"), help, Resource.Drawable.nav_help);
    }
    protected override void OnPause()
    {
        Pause();
        pianoSamples?.Retry.Stop();
        session?.ClearHeld();
        holds.Clear();
        base.OnPause();
    }
    protected override void OnDestroy()
    {
        DismissMeasureRetry();
        DismissCompletion();
        foreach (var popup in popups.ToArray()) popup.Dismiss();
        accompaniment?.Dispose(); pianoSamples?.Dispose(); midi?.Stop(); tone?.Release(); tone?.Dispose();
        handler.RemoveCallbacksAndMessages(null);
        handler.Dispose();
        base.OnDestroy();
    }
}

[JsonSerializable(typeof(List<Score>))]
[JsonSerializable(typeof(PracticeBookmark))]
[JsonSerializable(typeof(LibraryBackup))]
internal partial class LibraryJson : JsonSerializerContext;
