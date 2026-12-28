namespace PianoApp.Core;

public sealed record PianoKey(int Pitch, double Left, double Width, bool Black);

// Slide the whole keyboard behind the lower edge. The key sizes stay constant
// so the note lanes, key labels and touch regions move together.
public readonly record struct KeyboardFrame(float Top, float Height)
{
    public float Bottom(bool black) => Top + Height * (black ? .6f : 1f);

    public static KeyboardFrame At(float viewportHeight, float keyHeight, float reveal)
        => new(viewportHeight - keyHeight * Math.Clamp(reveal, 0, 1), keyHeight);
}

public static class PianoLayout
{
    public static IReadOnlyList<PianoKey> Create(KeyboardRange range)
    {
        var whites = range.WhiteKeys;
        var width = 1d / whites.Length;
        var keys = whites.Select((pitch, i) => new PianoKey(pitch, i * width, width, false)).ToList();
        for (var i = 0; i < whites.Length - 1; i++)
            if (KeyboardRange.IsBlack(whites[i] + 1))
                keys.Add(new PianoKey(whites[i] + 1, (i + .7) * width, width * .6, true));
        return keys;
    }

    // The leading edge reaches the key at onset; the tail follows for Duration beats.
    public static (double Top, double Bottom) NoteBounds(Note note, double beat, double keyTop, double pixelsPerBeat)
        => (keyTop - (note.Beat + note.Duration - beat) * pixelsPerBeat,
            keyTop - (note.Beat - beat) * pixelsPerBeat);
}

public sealed class FallingTimeline
{
    public double Beat { get; private set; }
    public void Seek(double beat) => Beat = Math.Max(0, beat);
    public void Reset(PracticeSession session)
        => Beat = session.Beat;

    public void Advance(double seconds, PracticeSession session, double? endBeat = null)
    {
        if (session.Mode != PracticeMode.Wait) { Beat = session.Beat; return; }
        var destination = session.Finished
            ? endBeat ?? session.Notes.Select(n => n.Beat + n.Duration).DefaultIfEmpty(Beat).Max()
            : session.TargetBeat;
        Beat = Math.Min(destination, Beat + Math.Max(0, seconds) * session.Tempo / 60);
    }
}
