using Android.Content;
using Android.Views;
using PianoApp.Core;
using System.Text.Json;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private readonly Dictionary<string, PracticeBookmark?> bookmarkCache = new(StringComparer.Ordinal);
    private PracticeViewSettings defaultPracticeView = null!;
    private double lastPracticeCheckpoint;
    private ISharedPreferences SongPrefs => GetSharedPreferences("songPractice", FileCreationMode.Private)!;

    private PracticeBookmark? FindBookmark(string id)
    {
        if (id.Length == 0) return null;
        if (bookmarkCache.TryGetValue(id, out var bookmark)) return bookmark;
        if (SongPrefs.GetString("bookmark:" + id, null) is { } json)
        {
            try { bookmark = JsonSerializer.Deserialize(json, LibraryJson.Default.PracticeBookmark); }
            catch (JsonException) { }
        }
        bookmarkCache[id] = bookmark;
        return bookmark;
    }

    private PracticeViewSettings CapturePracticeView()
    {
        var (portrait, landscape) = practice.StaffScales;
        return new(practice.DisplayMode, practice.KeyboardVisible, quickControlsVisible,
            playerControlsVisible, portrait, landscape, practice.NightMode);
    }

    private double? CurrentWaitTarget() => mode == PracticeMode.Wait && !session.Finished
        ? session.Targets.Where(note => Math.Round(note.Beat, 5) == session.TargetBeat).Select(note => (double?)note.Beat).Min()
        : null;

    private void SavePracticeBookmark(bool markPlayed = false)
    {
        if (currentPage != 2 || session == null || score.LibraryId.Length == 0) return;
        var id = score.LibraryId;
        var previous = FindBookmark(id);
        var start = section?.Start ?? 0;
        var beat = songCompleted ? practiceScore.Length : Math.Clamp(practice.Timeline.Beat, 0, practiceScore.Length);
        var nextNote = CurrentWaitTarget();
        var lastPlayed = markPlayed ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : previous?.LastPlayed ?? 0;
        var bookmark = new PracticeBookmark(start + beat, start + nextNote, hand, mode, tempo, section?.FirstMeasure ?? 0,
            section?.LastMeasure ?? 0, CapturePracticeView(), lastPlayed, songCompleted);
        if (bookmark == previous) return;
        SongPrefs.Edit()!.PutString("bookmark:" + id, JsonSerializer.Serialize(bookmark, LibraryJson.Default.PracticeBookmark))!.Apply();
        bookmarkCache[id] = bookmark;
    }

    private void LoadSong(Score next, PracticeBookmark? bookmark, Hand? initialHand = null, PracticeMode? initialMode = null,
        NoteDisplay? initialDisplay = null)
    {
        score = next;
        playback.Reset();
        hand = bookmark?.Hand ?? initialHand ?? Hand.Both;
        mode = bookmark?.Mode ?? initialMode ?? PracticeMode.Wait;
        tempo = Math.Clamp(bookmark?.Tempo ?? next.Tempo, 30, 240);
        repetition = 1;
        var view = bookmark?.View ?? defaultPracticeView;
        practice.DisplayMode = bookmark == null ? initialDisplay ?? view.Display : view.Display;
        practice.KeyboardVisible = view.KeyboardVisible;
        practice.NightMode = view.NightMode;
        practice.RestoreStaffScales(view.Portrait, view.Landscape);
        quickControlsVisible = view.ShortcutsVisible;
        SetPanelVisible(quickControls, quickControlsVisible, animate: false);
        SetPlayerControlsVisible(view.ControlsVisible);
        practice.Range = KeyboardRange.ForNotes(next.Notes);
        if (bookmark == null)
        {
            section = null;
            Reset();
            return;
        }
        var (selectedSection, position, startBeat) = bookmark.Resolve(next);
        section = selectedSection;
        songCompleted = bookmark.Completed;
        practiceScore = section?.Extract(score) ?? score;
        PrepareSession(startBeat, position, fromStart: position <= .000001 && startBeat <= .000001);
    }

    private static string BookmarkLabel(Score item, PracticeBookmark bookmark)
    {
        var offset = PianoLessons.MeasureOffset(item);
        var measure = offset + bookmark.Measure(item);
        var place = bookmark.LastMeasure > bookmark.FirstMeasure && bookmark.FirstMeasure > 0
            ? Localizer.Format("takty {0}–{1} • takt {2}", offset + bookmark.FirstMeasure, offset + bookmark.LastMeasure, measure)
            : Localizer.Format("takt {0}", measure);
        return $"{place} • {bookmark.Tempo} BPM";
    }

    private Score LessonScore(PianoLesson lesson) => library.Find(item => item.LibraryId == lesson.Source)
        ?? lesson.CreateScore() with { LibraryId = lesson.Source };
}
