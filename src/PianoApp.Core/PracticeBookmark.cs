namespace PianoApp.Core;

public sealed record PracticeViewSettings(NoteDisplay Display, bool KeyboardVisible, bool ShortcutsVisible,
    bool ControlsVisible, StaffViewScale Portrait, StaffViewScale Landscape, bool NightMode = false);

public sealed record PracticeBookmark(double Beat, double? WaitTarget, Hand Hand, PracticeMode Mode, int Tempo,
    int FirstMeasure, int LastMeasure, PracticeViewSettings View, long LastPlayed, bool Completed = false)
{
    public (PracticeSection? Section, double Position, double StartBeat) Resolve(Score score)
    {
        PracticeSection? section = null;
        if (FirstMeasure > 0 && LastMeasure >= FirstMeasure)
        {
            var measures = PracticeSection.Divide(score, 1);
            if (LastMeasure <= measures.Count) section = PracticeSection.Span(measures, FirstMeasure, LastMeasure);
        }
        var start = section?.Start ?? 0;
        var end = section?.End ?? score.Length;
        var beat = double.IsFinite(Beat) ? Math.Clamp(Beat, start, end) : start;
        // The wait session's target can be a few millionths before its rounded visual position.
        var target = Mode == PracticeMode.Wait && WaitTarget is { } saved && double.IsFinite(saved)
            ? Math.Clamp(Math.Max(beat - .000005, saved), start, end) : beat;
        return (section, beat - start, target - start);
    }

    public int Measure(Score score)
    {
        var measures = PracticeSection.Divide(score, 1);
        var measure = PracticeSection.AtBeat(measures, Beat)?.FirstMeasure ?? 1;
        return FirstMeasure > 0 && LastMeasure >= FirstMeasure && LastMeasure <= measures.Count
            ? Math.Clamp(measure, FirstMeasure, LastMeasure) : measure;
    }
}

public sealed record LibraryBackup(int FormatVersion, DateTimeOffset ExportedAt, List<Score> Songs,
    Dictionary<string, PracticeBookmark> Bookmarks, List<string> Favorites);
