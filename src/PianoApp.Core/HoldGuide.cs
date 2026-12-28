namespace PianoApp.Core;

public sealed record KeyHold(int Pitch, double RequiredSeconds, double ElapsedSeconds = 0, Hand Hand = Hand.Right)
{
    public double Progress => Math.Clamp(ElapsedSeconds / RequiredSeconds, 0, 1);
    public double RemainingSeconds => Math.Max(0, RequiredSeconds - ElapsedSeconds);
}

// Visual duration guidance is separate from onset scoring and never stalls other voices.
public sealed class HoldGuide
{
    private readonly Dictionary<int, KeyHold> active = [];
    public IReadOnlyDictionary<int, KeyHold> Active => active;
    public bool HasPending => active.Values.Any(h => h.RemainingSeconds > .000001);
    public KeyHold? LastRelease { get; private set; }

    public void Start(int pitch, double beats, int tempo, Hand hand = Hand.Right)
    {
        if (active.ContainsKey(pitch)) return;
        active[pitch] = new(pitch, Math.Max(.01, beats * 60 / tempo), Hand: hand);
        LastRelease = null;
    }

    public void Tick(double seconds)
    {
        foreach (var (pitch, hold) in active.ToArray())
            active[pitch] = hold with { ElapsedSeconds = Math.Min(hold.RequiredSeconds, hold.ElapsedSeconds + Math.Max(0, seconds)) };
    }

    public void Release(int pitch)
    {
        if (active.Remove(pitch, out var hold)) LastRelease = hold;
    }

    public void Clear()
    {
        active.Clear();
        LastRelease = null;
    }
}
