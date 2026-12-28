namespace PianoApp.Core;

public static class PianoSamples
{
    public static readonly int[] Roots = [9, ..Enumerable.Range(0,30).Select(i => 21+i*3), 120];
    public const double ReleaseSeconds = .65;
    public static (int Root, float Rate) ForPitch(int pitch)
    {
        if (pitch is < 0 or > 127) throw new ArgumentOutOfRangeException(nameof(pitch));
        var root = Roots.MinBy(root => Math.Abs(root-pitch));
        return (root, (float)Math.Pow(2, (pitch-root)/12d));
    }
    public static float ReleaseVolume(double elapsed, double heldSeconds)
        => (float)Math.Pow(Math.Clamp(1 - (elapsed-heldSeconds)/ReleaseSeconds, 0, 1), 2);
}

public sealed record PianoAttack(int Pitch, double Seconds);

public sealed class SampleAccompaniment
{
    private readonly Score score;
    private readonly Hand hand;
    private readonly double startBeat;
    private readonly PriorityQueue<PianoAttack, double> pending = new();
    private WaitAccompaniment? wait;
    private double elapsed;
    private bool initialized;
    public bool Finished => initialized && pending.Count == 0 && (wait?.Finished ?? true);

    public SampleAccompaniment(Score score, Hand hand, double startBeat)
    { this.score = score; this.hand = hand; this.startBeat = startBeat; }

    public IReadOnlyList<PianoAttack> Advance(PracticeSession session, double seconds)
    {
        elapsed += Math.Max(0, seconds);
        if (session.Mode == PracticeMode.Wait)
        {
            wait ??= new WaitAccompaniment(score, hand, startBeat);
            initialized = true;
            foreach (var segment in wait.Advance(session, seconds)) Queue(segment.Score, segment.Start, session.Tempo);
        }
        else if (!initialized && session.Beat >= startBeat)
        {
            initialized = true;
            Queue(score, Math.Max(startBeat, session.Beat), session.Tempo);
        }
        var attacks = new List<PianoAttack>();
        while (pending.TryPeek(out _, out var at) && at <= elapsed + .000001)
            attacks.Add(pending.Dequeue());
        return attacks;
    }

    private void Queue(Score source, double from, int tempo)
    {
        if (hand == Hand.Both) return;
        var other = hand == Hand.Left ? Hand.Right : Hand.Left;
        foreach (var group in source.Notes.Where(n => n.Hand == other && n.Beat+n.Duration > from)
            .GroupBy(n => (n.Pitch, n.Beat)))
        {
            var end = group.Max(n => n.Beat+n.Duration);
            var onset = Math.Max(group.Key.Beat, from);
            pending.Enqueue(new(group.Key.Pitch, (end-onset)*60/tempo), elapsed + (onset-from)*60/tempo);
        }
    }
}
