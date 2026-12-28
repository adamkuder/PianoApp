namespace PianoApp.Core;

public enum Hand { Both, Left, Right }
public enum PracticeMode { Wait, Flow, Rhythm }
public sealed record Note(int Pitch, double Beat, double Duration, Hand Hand,
    string Part = "", int Staff = 0, string Voice = "", int Track = -1, int Channel = -1, string ChordName = "", int Finger = 0);
public sealed record Score(string Title, List<Note> Notes, string Source = "", string Notice = "", int Tempo = 80,
    List<double>? MeasureStarts = null, double? TotalBeats = null, ScoreNotation? Notation = null)
{
    public string LibraryId { get; init; } = "";
    public const string DemoId = "builtin:demo";
    public double Length => Math.Max(TotalBeats ?? 0, Notes.Count == 0 ? 0 : Notes.Max(n => n.Beat + n.Duration));
    public static Score Demo() => new("Pierwsze kroki", Enumerable.Range(0, 16).SelectMany(i => new[]
    {
        new Note(new[] { 60, 62, 64, 65, 67, 65, 64, 62 }[i % 8], i, .85, Hand.Right),
        new Note(i < 8 ? 48 : 43, i, .85, Hand.Left)
    }).ToList(), "Własne ćwiczenie • C-dur") { LibraryId = DemoId };
    public static string Name(int pitch) => new[] { "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯", "A", "A♯", "H" }[pitch % 12] + (pitch / 12 - 1);
}

public sealed partial class PracticeSession
{
    public IReadOnlyList<Note> Notes { get; }
    public PracticeMode Mode { get; }
    public int Tempo { get; }
    public double Beat { get; private set; }
    public int Correct { get; private set; }
    public int Wrong { get; private set; }
    public int Missed { get; private set; }
    public double LastOffsetMs { get; private set; }
    public bool Finished { get; private set; }
    public HashSet<int> Held { get; } = [];
    private readonly HashSet<int> hit = [];
    private readonly HashSet<int> missed = [];
    private readonly Dictionary<int, int> heldHits = [];
    public bool WasHit(int noteIndex) => hit.Contains(noteIndex);
    public int HeldHitIndex(int pitch) => heldHits.GetValueOrDefault(pitch, -1);
    private readonly double[] steps;
    private int step;
    private double elapsed;
    private readonly double startBeat;
    private readonly int countInBeats;
    private readonly double endBeat;
    private readonly NoteWindow noteWindow;
    private int nextMiss;
    public double TargetBeat => step < steps.Length ? steps[step] : Beat;
    public IEnumerable<Note> Targets => TargetIndices.Select(i => Notes[i]);
    private IEnumerable<int> TargetIndices
    {
        get
        {
            var center = Mode == PracticeMode.Wait ? TargetBeat : Beat;
            var tolerance = Mode == PracticeMode.Wait ? .001 : .18*Tempo/60;
            var end = noteWindow.End(center+tolerance+1e-9);
            for (var i = noteWindow.Start(center-tolerance-1e-9); i < end; i++)
                if (Mode == PracticeMode.Wait ? Math.Abs(Notes[i].Beat-center) < .001
                    : Math.Abs(Notes[i].Beat-center)*60000/Tempo <= 180)
                    yield return i;
        }
    }

    public PracticeSession(Score score, Hand hand, PracticeMode mode, int tempo, double startBeat = 0, bool countIn = true)
    {
        this.score = score;
        practicedHand = hand;
        this.startBeat = Math.Max(0, startBeat);
        countInBeats = countIn ? 4 : 0;
        Notes = score.Notes.Where(n => n.Beat >= this.startBeat - .000001 && (hand == Hand.Both || n.Hand == hand)).OrderBy(n => n.Beat).ToArray();
        noteWindow = new NoteWindow(Notes);
        endBeat = score.TotalBeats ?? Notes.Select(n => n.Beat + n.Duration).DefaultIfEmpty(0).Max();
        Mode = mode;
        Tempo = Math.Clamp(tempo, 30, 240);
        steps = Notes.Select(n => Math.Round(n.Beat, 5)).Distinct().ToArray();
        Beat = mode == PracticeMode.Wait && steps.Length > 0 ? steps[0] : this.startBeat - countInBeats;
        Finished = Notes.Count == 0;
    }

    public void Tick(double seconds)
    {
        if (Finished || Mode == PracticeMode.Wait) return;
        elapsed += Math.Max(0, seconds);
        Beat = startBeat + elapsed * Tempo / 60 - countInBeats;
        while (nextMiss < Notes.Count && Beat > Notes[nextMiss].Beat + .18 * Tempo / 60)
        {
            if (!hit.Contains(nextMiss)) { missed.Add(nextMiss); Missed++; }
            nextMiss++;
        }
        Finished = Beat >= endBeat + .18 * Tempo / 60;
    }

    public void Release(int pitch)
    {
        Held.Remove(pitch);
        heldHits.Remove(pitch);
    }
    public void ClearHeld()
    {
        Held.Clear();
        heldHits.Clear();
    }
    public MeasureRetry? Press(int pitch)
    {
        if (!Held.Add(pitch) || Finished) return null;
        var target = TargetIndices.Where(i => Notes[i].Pitch == pitch && (Mode == PracticeMode.Wait || !hit.Contains(i)) && !missed.Contains(i))
            .OrderBy(i => Math.Abs(Notes[i].Beat - Beat)).DefaultIfEmpty(-1).First();
        if (target < 0) return RecordMistake(pitch);
        heldHits[pitch] = target;
        RecordHit(target);
        LastOffsetMs = (Beat - Notes[target].Beat) * 60000 / Tempo;
        if (Mode != PracticeMode.Wait) return null;
        // A chord must actually be held together, not collected one key at a time.
        if (!TargetIndices.All(i => Held.Contains(Notes[i].Pitch))) return null;
        // Duplicate unisons in separate voices represent the same physical key.
        foreach (var i in TargetIndices) RecordHit(i);
        step++;
        Finished = step == steps.Length;
        if (!Finished) Beat = TargetBeat;
        return null;
    }
}
