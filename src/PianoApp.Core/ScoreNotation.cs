namespace PianoApp.Core;

// Written notes are separate from playback notes: a tie has several printed heads,
// but must produce only one MIDI attack and one target in practice mode.
public sealed record WrittenNote(Note Note, int DiatonicPitch, int Alter = 0,
    bool TieStart = false, bool TieStop = false, double? DisplayDuration = null);
public sealed record WrittenRest(double Beat, double Duration, Hand Hand, string Part, int Staff,
    string Voice, bool WholeMeasure = false, double? DisplayDuration = null);
public sealed record WrittenMeasure(double Beat, double Duration, int Number, int Beats, int BeatType,
    int Fifths, string Part, int Staff);
public sealed record ScoreNotation(List<WrittenNote> Notes, List<WrittenRest> Rests, List<WrittenMeasure> Measures)
{
    public static double DisplayDuration(string? type, int dots, double fallback)
    {
        var value = type switch {
            "long" => 16, "breve" => 8, "whole" => 4, "half" => 2, "quarter" => 1,
            "eighth" => .5, "16th" => .25, "32nd" => .125, "64th" => .0625,
            "128th" => .03125, "256th" => .015625, "512th" => .0078125,
            "1024th" => .00390625, _ => fallback };
        return type is null or "measure" ? fallback : value*(2-Math.Pow(.5,Math.Clamp(dots,0,4)));
    }
    public ScoreNotation Extract(double start, double end) => new(
        Notes.Where(n => n.Note.Beat < end - .000001 && n.Note.Beat + n.Note.Duration > start + .000001).Select(n => n with {
            Note = n.Note with { Beat = Math.Max(start,n.Note.Beat)-start,
                Duration = Math.Min(end,n.Note.Beat+n.Note.Duration)-Math.Max(start,n.Note.Beat) },
            TieStop = n.TieStop && n.Note.Beat > start,
            TieStart = n.TieStart && n.Note.Beat+n.Note.Duration < end,
            DisplayDuration = n.Note.Beat < start || n.Note.Beat+n.Note.Duration > end ? null : n.DisplayDuration
        }).ToList(),
        Rests.Where(r => r.Beat < end - .000001 && r.Beat+r.Duration > start + .000001).Select(r => r with {
            Beat = Math.Max(start,r.Beat)-start, Duration = Math.Min(end,r.Beat+r.Duration)-Math.Max(start,r.Beat),
            WholeMeasure = r.WholeMeasure && r.Beat >= start && r.Beat+r.Duration <= end,
            DisplayDuration = r.Beat < start || r.Beat+r.Duration > end ? null : r.DisplayDuration
        }).ToList(),
        Measures.Where(m => m.Beat < end && m.Beat+m.Duration > start).Select(m => m with {
            Beat = Math.Max(start,m.Beat)-start, Duration = Math.Min(end,m.Beat+m.Duration)-Math.Max(start,m.Beat)
        }).ToList());

    public static (int DiatonicPitch, int Alter) FromMidi(int pitch, bool preferFlats = false)
    {
        int[] degrees = [0,0,1,1,2,3,3,4,4,5,5,6];
        var pc = pitch%12;
        var degree = (pitch/12-1)*7+degrees[pc];
        if (pc is not (1 or 3 or 6 or 8 or 10)) return (degree, 0);
        return preferFlats ? (degree + 1, -1) : (degree, 1);
    }

    public static (int DiatonicPitch, int Alter) FromTpc(int pitch, int tpc)
    {
        int[] naturalTpc = [14,16,18,13,15,17,19], semitones = [0,2,4,5,7,9,11];
        for (var degree=0; degree<7; degree++)
        {
            var delta = tpc-naturalTpc[degree];
            if (delta%7 != 0 || Math.Abs(delta/7)>2) continue;
            var alter = delta/7;
            var octave = (pitch-semitones[degree]-alter)/12-1;
            return (octave*7+degree,alter);
        }
        return FromMidi(pitch);
    }

    public static int KeyAlter(int degree, int fifths)
    {
        int[] order = fifths >= 0 ? [3,0,4,1,5,2,6] : [6,2,5,1,4,0,3];
        return order.Take(Math.Min(7,Math.Abs(fifths))).Contains((degree%7+7)%7) ? Math.Sign(fifths) : 0;
    }

    public static int?[] Accidentals(IReadOnlyList<WrittenNote> notes, IReadOnlyList<WrittenMeasure> measures)
    {
        var result = new int?[notes.Count];
        var state = new Dictionary<(string Part,int Staff,double Measure,int Pitch),int>();
        foreach (var i in Enumerable.Range(0,notes.Count).OrderBy(i => notes[i].Note.Beat))
        {
            var written = notes[i]; var n = written.Note;
            var measure = measures.LastOrDefault(m => m.Part == n.Part && m.Staff == n.Staff
                && m.Beat <= n.Beat+.000001 && m.Beat+m.Duration > n.Beat+.000001);
            var bar = measure?.Beat ?? Math.Floor(n.Beat/4)*4;
            var key = (n.Part,n.Staff,bar,written.DiatonicPitch);
            var previous = state.GetValueOrDefault(key,KeyAlter(written.DiatonicPitch,measure?.Fifths ?? 0));
            if (!written.TieStop)
            {
                if (previous != written.Alter) result[i] = written.Alter;
                state[key] = written.Alter;
            }
        }
        return result;
    }
}
