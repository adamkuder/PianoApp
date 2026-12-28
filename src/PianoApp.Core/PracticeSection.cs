namespace PianoApp.Core;

public sealed record PracticeSection(int Number, int FirstMeasure, int LastMeasure, double Start, double End)
{
    public static PracticeSection FromMeasures(Score score, int first, int last)
    {
        var measures = Divide(score, 1);
        if (first < 1 || last < first || last > measures.Count)
            throw new ArgumentOutOfRangeException(nameof(first), Localizer.Text("Wybierz prawidłowy zakres taktów od–do."));
        return Span(measures, first, last);
    }

    internal static PracticeSection Span(IReadOnlyList<PracticeSection> measures, int first, int last)
        => new(first, first, last, measures[first - 1].Start, measures[last - 1].End);

    // Called on each frame. Keep the last measure visible during the final sustain.
    public static PracticeSection? AtBeat(IReadOnlyList<PracticeSection> measures, double beat)
    {
        var lo = 0;
        var hi = measures.Count;
        while (lo < hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (measures[mid].Start <= beat) lo = mid + 1;
            else hi = mid;
        }
        return lo == 0 ? null : measures[lo - 1];
    }

    public static IReadOnlyList<PracticeSection> Divide(Score score, int measuresPerSection)
    {
        if (measuresPerSection < 1) throw new ArgumentOutOfRangeException(nameof(measuresPerSection));
        var length = score.Length;
        var starts = score.MeasureStarts is { Count: > 0 }
            ? score.MeasureStarts.Where(b => b >= 0 && b < length).Distinct().Order().ToArray()
            : Enumerable.Range(0, (int)Math.Ceiling(length / 4)).Select(i => i * 4d).ToArray();
        var sections = new List<PracticeSection>();
        for (var i = 0; i < starts.Length; i += measuresPerSection)
        {
            var next = Math.Min(i + measuresPerSection, starts.Length);
            sections.Add(new(sections.Count + 1, i + 1, next, starts[i], next < starts.Length ? starts[next] : length));
        }
        return sections;
    }

    public Score Extract(Score score)
    {
        var notes = score.Notes.Where(n => n.Beat < End - .000001 && n.Beat + n.Duration > Start + .000001)
            .Select(n => n with
            {
                Beat = Math.Max(n.Beat, Start) - Start,
                Duration = Math.Min(n.Beat + n.Duration, End) - Math.Max(n.Beat, Start)
            }).ToList();
        return score with { Notes = notes, TotalBeats = End - Start, Notation = score.Notation?.Extract(Start,End),
            MeasureStarts = score.MeasureStarts?.Where(b => b >= Start && b < End).Select(b => b - Start).ToList() };
    }
}
