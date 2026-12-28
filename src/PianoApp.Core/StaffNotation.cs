namespace PianoApp.Core;

public enum NoteDisplay { Bars, Staff }

public sealed class StaffViewport
{
    private double? previewBeat;
    public bool IsBrowsing => previewBeat.HasValue;

    public double GetBeat(double playbackBeat) => previewBeat ?? playbackBeat;

    public void Scroll(double delta, double playbackBeat, double scoreLength)
    {
        var current = GetBeat(playbackBeat);
        var next = Math.Clamp(current + delta, 0, scoreLength);
        if (next != current) previewBeat = next;
    }

    public void FollowPlayback() => previewBeat = null;
}

public readonly record struct StaffViewScale(float Notes, float Lines, float Spacing)
{
    public const int MinSizePercent = 60;
    public const int MaxSizePercent = 250;
    // The old view multiplied its spacing slider by the notation zoom.
    public const int MinSpacingPercent = 36;
    public const int MaxSpacingPercent = 500;

    public static StaffViewScale FromLegacy(float zoom, float spacing)
    {
        zoom = Math.Clamp(zoom, MinSizePercent / 100f, MaxSizePercent / 100f);
        return new(zoom, zoom, zoom * Math.Clamp(spacing, .6f, 2f));
    }

    public StaffViewScale Clamped() => new(
        Math.Clamp(Notes, MinSizePercent / 100f, MaxSizePercent / 100f),
        Math.Clamp(Lines, MinSizePercent / 100f, MaxSizePercent / 100f),
        Math.Clamp(Spacing, MinSpacingPercent / 100f, MaxSpacingPercent / 100f));

    public (float PitchStep, float SymbolStep) ApplyTo(float fittedPitchStep, float fittedSymbolStep)
        => (fittedPitchStep * Lines, fittedSymbolStep * Notes);
}

public static class StaffNotation
{
    private static readonly int[] degrees = [0, 0, 1, 1, 2, 3, 3, 4, 4, 5, 5, 6];
    private static readonly double[] rhythmValues = [.125, .1875, .25, .375, .5, .75, 1, 1.5, 2, 3, 4, 6];
    // Keep beams inside the written bar, including when a 3/8 bar starts halfway through a quarter.
    public static IReadOnlyList<int[]> BeamGroups(IReadOnlyList<Note> notes, IReadOnlyList<WrittenMeasure>? measures = null)
    {
        var result = new List<int[]>();
        var staves = measures?.OrderBy(m => m.Beat).ToLookup(m => (m.Part, m.Staff));
        foreach (var voice in Enumerable.Range(0, notes.Count).GroupBy(i =>
            (notes[i].Hand, notes[i].Part, notes[i].Staff, notes[i].Voice)))
        {
            var run = new List<int>();
            using var bars = staves?[(voice.Key.Part, voice.Key.Staff)].GetEnumerator();
            var hasNext = bars?.MoveNext() == true;
            WrittenMeasure? bar = null;
            void Flush() { if (run.Count > 1) result.Add(run.ToArray()); run.Clear(); }
            foreach (var onset in voice.GroupBy(i => Math.Round(notes[i].Beat, 6)).OrderBy(g => g.Key))
            {
                var i = onset.First();
                var note = notes[i];
                while (hasNext && bars!.Current.Beat <= note.Beat + .000001)
                {
                    Flush();
                    bar = bars.Current;
                    hasNext = bars.MoveNext();
                }
                if (onset.Count() > 1 || note.Duration >= 1 || Rhythm(note.Duration).Flags == 0) { Flush(); continue; }
                if (run.Count > 0)
                {
                    var previous = notes[run[^1]];
                    var start = bar?.Beat ?? 0;
                    var unit = bar is { Beats: 3 or 6 or 9 or 12, BeatType: 8 } ? 1.5 : 1;
                    if (Math.Floor((previous.Beat - start + .000001) / unit) != Math.Floor((note.Beat - start + .000001) / unit)
                        || Math.Abs(previous.Beat + previous.Duration - note.Beat) > .00001) Flush();
                }
                run.Add(i);
            }
            Flush();
        }
        return result;
    }

    // Pitch spelling uses sharps; the imported practice model contains MIDI pitches,
    // not the original enharmonic spelling or key signature.
    public static int StaffStep(int pitch, Hand hand)
    {
        var diatonic = (pitch / 12 - 1) * 7 + degrees[pitch % 12];
        return diatonic - (hand == Hand.Left ? 18 : 30);
    }

    public static (bool Hollow, bool Stem, int Flags, bool Dotted) Rhythm(double beats)
    {
        var duration = rhythmValues[0];
        var distance = Math.Abs(duration-beats);
        for (var i = 1; i < rhythmValues.Length; i++)
        {
            var next = Math.Abs(rhythmValues[i]-beats);
            if (next < distance) { distance = next; duration = rhythmValues[i]; }
        }
        var dotted = duration is .1875 or .375 or .75 or 1.5 or 3 or 6;
        var basic = dotted ? duration / 1.5 : duration;
        return (basic >= 2, basic < 4, basic < 1 ? (int)Math.Round(Math.Log2(1 / basic)) : 0, dotted);
    }
}
