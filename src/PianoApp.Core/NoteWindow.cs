namespace PianoApp.Core;

// Notes must be ordered by onset. Prefix ends retain long notes crossing the viewport.
public sealed class NoteWindow
{
    private readonly double[] starts;
    private readonly double[] ends;
    public NoteWindow(IReadOnlyList<Note> notes)
    {
        starts = new double[notes.Count];
        ends = new double[notes.Count];
        for (var i = 0; i < notes.Count; i++)
        {
            starts[i] = notes[i].Beat;
            ends[i] = Math.Max(i == 0 ? double.NegativeInfinity : ends[i-1], notes[i].Beat+notes[i].Duration);
        }
    }
    public int First(double beat) => Bound(ends,beat,false);
    public int Start(double beat) => Bound(starts,beat,false);
    public int End(double beat) => Bound(starts,beat,true);
    private static int Bound(double[] values,double value,bool inclusive)
    {
        int lo = 0, hi = values.Length;
        while (lo < hi)
        {
            var mid = lo+(hi-lo)/2;
            if (values[mid] < value || (inclusive && values[mid] == value)) lo = mid+1;
            else hi = mid;
        }
        return lo;
    }
}
