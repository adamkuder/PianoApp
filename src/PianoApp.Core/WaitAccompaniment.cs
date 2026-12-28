namespace PianoApp.Core;

public sealed record AccompanimentSegment(double Start, Score Score);

// Gates new attacks, never the lifetime of notes already handed to the renderer.
public sealed class WaitAccompaniment
{
    private readonly List<AccompanimentSegment> segments = [];
    private readonly double end;
    private int next;
    public double Beat { get; private set; }
    public bool Finished => next == segments.Count && (segments.Count == 0 || Beat >= end);

    public WaitAccompaniment(Score score, Hand practicedHand, double startBeat)
    {
        Beat = Math.Max(0, startBeat);
        end = score.Length;
        if (practicedHand == Hand.Both) return;
        var other = practicedHand == Hand.Left ? Hand.Right : Hand.Left;
        var boundaries = score.Notes.Where(n => n.Hand == practicedHand && n.Beat > Beat && n.Beat < end)
            .Select(n => n.Beat).Append(Beat).Append(end).Distinct().Order().ToArray();
        for (var i = 0; i < boundaries.Length - 1; i++)
        {
            var from = boundaries[i];
            var to = boundaries[i + 1];
            var notes = score.Notes.Where(n => n.Hand == other && n.Beat < to
                && (n.Beat >= from || (i == 0 && n.Beat + n.Duration > from)))
                .Select(n => n with { Beat = Math.Max(n.Beat, from), Duration = n.Beat + n.Duration - Math.Max(n.Beat, from) }).ToList();
            if (notes.Count > 0)
                segments.Add(new(from, score with { Notes = notes, TotalBeats = null, MeasureStarts = null }));
        }
    }

    public IReadOnlyList<AccompanimentSegment> Advance(PracticeSession session, double seconds)
    {
        var destination = session.Finished ? end : session.TargetBeat;
        Beat = Math.Min(destination, Beat + Math.Max(0, seconds) * session.Tempo / 60);
        var ready = new List<AccompanimentSegment>();
        while (next < segments.Count && segments[next].Start <= Beat + .000001
            && Accompaniment.ShouldPlay(session, 0, segments[next].Start))
            ready.Add(segments[next++]);
        return ready;
    }
}
