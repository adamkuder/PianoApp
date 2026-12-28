namespace PianoApp.Core;

public sealed record KeyboardRange(int First, int Last)
{
    public static bool IsBlack(int pitch) => pitch % 12 is 1 or 3 or 6 or 8 or 10;
    public int[] WhiteKeys => Enumerable.Range(First, Last - First + 1).Where(p => !IsBlack(p)).ToArray();

    public static KeyboardRange ForNotes(IEnumerable<Note> notes)
    {
        var pitches = notes.Select(n => n.Pitch).ToArray();
        if (pitches.Length == 0) return new(60, 71);
        return new(Math.Clamp(pitches.Min() / 12 * 12, 0, 127),
            Math.Clamp(pitches.Max() / 12 * 12 + 11, 0, 127));
    }
}
