using Android.Graphics;
using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed partial class PracticeView
{
    private Score? NotationScore { get; set; }
    private IReadOnlyList<PracticeSection> measures = [];
    private int firstMeasure = 1;
    private PracticeSection? CurrentMeasure => PracticeSection.AtBeat(measures, Timeline.Beat);
    public int CurrentMeasureNumber => firstMeasure + (CurrentMeasure?.FirstMeasure ?? 1) - 1;

    public void SetNotationScore(Score score, int first)
    {
        firstMeasure = first;
        if (ReferenceEquals(NotationScore, score)) return;
        NotationScore = score;
        measures = PracticeSection.Divide(score, 1);
    }

    public Hand NotationHand { get; set; } = Hand.Both;
    private Score? preparedScore;
    private List<WrittenNote> writtenNotes = [];
    private List<Note> staffNotes = [];
    private List<WrittenRest> staffRests = [];
    private List<WrittenMeasure> staffMeasures = [];
    private int[] playbackIndices = [];
    private int?[] noteAccidentals = [];
    private readonly HashSet<double> accidentalBeats = [];
    private List<(int From,int To)> tiePairs = [];
    private int maxKeyFifths, maxTimeDigits;
    private Hand preparedHand;
    private double staffScoreLength;
    private Hand[] staffHands = [];
    private (int Low,int High)[] staffExtents = [];
    private readonly Dictionary<Hand,List<WrittenMeasure>> measureCache = [];
    private readonly Dictionary<Hand,WrittenRest[]> restCache = [];
    private readonly Dictionary<Hand,int> voiceCounts = [];
    private NoteWindow staffWindow = new(Array.Empty<Note>());
    private readonly global::Android.Graphics.Path tiePath = new();

    private void PrepareNotation()
    {
        if (notationSession == Session && preparedScore == NotationScore && preparedHand == NotationHand) return;
        notationSession = Session; preparedScore = NotationScore;
        preparedHand = NotationHand;
        bool Selected(Hand hand) => NotationHand == Hand.Both || hand == NotationHand;
        var scoreNotes = (IReadOnlyList<Note>?)NotationScore?.Notes ?? Session!.Notes;
        staffScoreLength = NotationScore?.Length ?? scoreNotes.Select(n => n.Beat + n.Duration).DefaultIfEmpty().Max();
        writtenNotes = NotationScore?.Notation?.Notes.Where(w => Selected(w.Note.Hand)).OrderBy(w => w.Note.Beat).ToList()
            ?? scoreNotes.Where(n => Selected(n.Hand)).OrderBy(n => n.Beat).Select(n =>
            {
                var spelling = ScoreNotation.FromMidi(n.Pitch);
                return new WrittenNote(n, spelling.DiatonicPitch, spelling.Alter);
            }).ToList();
        staffNotes = writtenNotes.Select(w => w.Note).ToList();
        staffRests = NotationScore?.Notation?.Rests.Where(r => Selected(r.Hand)).ToList() ?? [];
        staffMeasures = NotationScore?.Notation?.Measures ?? [];
        staffWindow = new NoteWindow(staffNotes);
        staffHands = new[] { Hand.Right,Hand.Left }.Where(h => staffNotes.Any(n => n.Hand == h) || staffRests.Any(r => r.Hand == h)).ToArray();
        staffExtents = staffHands.Select(hand =>
        {
            var steps = writtenNotes.Where(n => n.Note.Hand == hand).Select(WrittenStep).DefaultIfEmpty(4).ToArray();
            return (Math.Min(hand == Hand.Right ? -3 : -1,steps.Min(s => s < 4 ? s-1 : s-7)),
                Math.Max(hand == Hand.Right ? 12 : 10,steps.Max(s => s < 4 ? s+7 : s+2)));
        }).ToArray();
        measureCache.Clear(); restCache.Clear(); voiceCounts.Clear();
        foreach (var hand in staffHands)
        {
            measureCache[hand] = BuildMeasuresFor(hand);
            restCache[hand] = staffRests.Where(r => r.Hand == hand).ToArray();
            voiceCounts[hand] = staffNotes.Where(n => n.Hand == hand).Select(n => n.Voice)
                .Concat(restCache[hand].Select(r => r.Voice)).Distinct().Count();
        }
        // Reserve the widest signatures once so key and meter changes never move the cursor.
        maxKeyFifths = 0;
        var largestTimeNumber = 0;
        foreach (var measure in staffMeasures)
        {
            maxKeyFifths = Math.Max(maxKeyFifths, Math.Abs(Math.Clamp(measure.Fifths, -7, 7)));
            if (measure.Beats > 0 && measure.BeatType > 0)
                largestTimeNumber = Math.Max(largestTimeNumber, Math.Max(measure.Beats, measure.BeatType));
        }
        maxTimeDigits = largestTimeNumber == 0 ? 0 : largestTimeNumber.ToString(System.Globalization.CultureInfo.InvariantCulture).Length;
        var playbackGroups = Enumerable.Range(0,Session!.Notes.Count).GroupBy(i =>
        {
            var n = Session.Notes[i];
            return (n.Pitch,n.Hand,n.Part,n.Staff);
        }).ToDictionary(g => g.Key,g => g.ToArray());
        var positions = new Dictionary<(int,Hand,string,int),int>();
        playbackIndices = new int[writtenNotes.Count];
        for (var i = 0; i < writtenNotes.Count; i++)
        {
            var note = writtenNotes[i].Note;
            var key = (note.Pitch,note.Hand,note.Part,note.Staff);
            playbackIndices[i] = -1;
            if (!playbackGroups.TryGetValue(key,out var candidates)) continue;
            var position = positions.GetValueOrDefault(key);
            while (position < candidates.Length)
            {
                var candidate = Session.Notes[candidates[position]];
                if (candidate.Beat+candidate.Duration > note.Beat+.000001) break;
                position++;
            }
            positions[key] = position;
            if (position < candidates.Length && Session.Notes[candidates[position]].Beat <= note.Beat+.000001)
                playbackIndices[i] = candidates[position];
        }
        noteAccidentals = ScoreNotation.Accidentals(writtenNotes,staffMeasures);
        accidentalBeats.Clear();
        for (var i = 0; i < noteAccidentals.Length; i++)
            if (noteAccidentals[i].HasValue) accidentalBeats.Add(Math.Round(staffNotes[i].Beat, 6));
        beamGroups = StaffNotation.BeamGroups(staffNotes, staffMeasures);
        tiePairs = [];
        foreach (var voice in Enumerable.Range(0,writtenNotes.Count).GroupBy(i =>
            (staffNotes[i].Part,staffNotes[i].Staff,staffNotes[i].Voice,staffNotes[i].Pitch)))
        {
            int? previous = null;
            foreach (var i in voice)
            {
                if (writtenNotes[i].TieStop && previous is { } from) tiePairs.Add((from,i));
                previous = writtenNotes[i].TieStart ? i : null;
            }
        }
    }

    private static int WrittenStep(WrittenNote note) => note.DiatonicPitch - (note.Note.Hand == Hand.Left ? 18 : 30);
    private static int AccidentalGlyph(int alter) => alter switch { -2 => 0xE264, -1 => 0xE260, 0 => 0xE261, 1 => 0xE262, _ => 0xE263 };
    private float StaffX(double beat, float cursor, double viewportBeat)
        => cursor + (float)(beat - viewportBeat) * StaffBeatWidth;

    private List<WrittenMeasure> MeasuresFor(Hand hand) => measureCache[hand];
    private List<WrittenMeasure> BuildMeasuresFor(Hand hand)
    {
        var reference = staffNotes.FirstOrDefault(n => n.Hand == hand);
        var rest = staffRests.FirstOrDefault(r => r.Hand == hand);
        var part = reference?.Part ?? rest?.Part;
        var staff = reference?.Staff ?? rest?.Staff;
        var measures = staffMeasures.Where(m => m.Part == part && m.Staff == staff).OrderBy(m => m.Beat).ToList();
        if (measures.Count > 0) return measures;
        // Older libraries and MIDI/TXT: label available boundaries, without inventing a key or time signature.
        return this.measures.Select(m => new WrittenMeasure(m.Start, m.End - m.Start,
            firstMeasure + m.FirstMeasure - 1, 0, 0, 0, part ?? "", staff ?? 1)).ToList();
    }

    private void DrawMeasureHeader(Canvas canvas, Hand hand, float bottom, float step, double now, StaffHeaderLayout header)
    {
        DrawMusicGlyph(canvas, hand == Hand.Left ? 0xE062 : 0xE050, header.ClefX,
            bottom - (hand == Hand.Left ? 6 : 2) * step, header.Unit, StaffInk);
        var measures = MeasuresFor(hand);
        var current = measures.LastOrDefault(m => m.Beat <= Math.Max(0,now)+.000001) ?? measures.FirstOrDefault();
        if (current == null) return;
        var fifths = Math.Clamp(current.Fifths, -7, 7);
        ReadOnlySpan<int> sharpSteps = hand == Hand.Right ? [8,5,9,6,3,7,4] : [6,3,7,4,1,5,2];
        ReadOnlySpan<int> flatSteps = hand == Hand.Right ? [4,7,3,6,2,5,1] : [2,5,1,4,0,3,-1];
        var steps = fifths >= 0 ? sharpSteps : flatSteps;
        for (var i = 0; i < Math.Abs(fifths); i++)
            DrawMusicGlyph(canvas, fifths >= 0 ? 0xE262 : 0xE260,
                header.SignX(i), bottom - steps[i] * step, header.Unit, StaffInk);
        if (current.Beats > 0 && current.BeatType > 0)
        {
            musicPaint.TextAlign = Paint.Align.Center;
            DrawTimeNumber(current.Beats, bottom - step * 6);
            DrawTimeNumber(current.BeatType, bottom - step * 2);
            musicPaint.TextAlign = Paint.Align.Left;
        }
        void DrawTimeNumber(int value,float y)
        {
            var text = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < text.Length; i++)
                DrawMusicGlyph(canvas, 0xE080 + text[i] - '0', header.DigitCenter(i, text.Length), y, header.Unit * .9f, StaffInk);
        }
    }

    private float BarX(double beat, StaffHeaderLayout header, double now) =>
        StaffX(beat, header.Cursor, now) - (accidentalBeats.Contains(Math.Round(beat, 6)) ? header.AccidentalBarInset : header.BarInset);

    private void DrawMeasuresAndRests(Canvas canvas, Hand hand, float bottom, float unit, float symbolUnit, StaffHeaderLayout header, double now, double visible)
    {
        var cursor = header.Cursor;
        var measures = MeasuresFor(hand);
        var lineScale = StaffScale.Lines;
        foreach (var measure in measures)
        {
            if (measure.Beat < now-1 || measure.Beat > now+visible) continue;
            var x = BarX(measure.Beat, header, now);
            paint.Color = StaffInk; paint.StrokeWidth = Math.Max(D(.7f),unit*.2f);
            canvas.DrawLine(x,bottom-unit*8,x,bottom,paint);
            paint.TextSize = D(10)*lineScale;
            canvas.DrawText(measure.Number.ToString(),x+D(3)*lineScale,bottom-unit*10,paint);
        }
        if (measures.LastOrDefault() is { } last)
        {
            var x = BarX(last.Beat + last.Duration, header, now);
            paint.Color = StaffInk; paint.StrokeWidth = Math.Max(D(.7f),unit*.2f);
            canvas.DrawLine(x,bottom-unit*8,x,bottom,paint);
            paint.StrokeWidth *= 3;
            canvas.DrawLine(x+unit*.7f,bottom-unit*8,x+unit*.7f,bottom,paint);
        }
        var rests = restCache[hand];
        var voices = voiceCounts[hand];
        foreach (var rest in rests)
        {
            if (rest.Beat+rest.Duration < now-.5 || rest.Beat > now+visible) continue;
            var duration = rest.DisplayDuration ?? rest.Duration;
            var rhythm = StaffNotation.Rhythm(duration);
            var code = rest.WholeMeasure || duration >= 4 ? 0xE4E3 : duration >= 2 ? 0xE4E4
                : rhythm.Flags == 0 ? 0xE4E5 : 0xE4E6+rhythm.Flags-1;
            var x = StaffX(rest.Beat + (rest.WholeMeasure ? rest.Duration / 2 : 0), cursor, now);
            var y = bottom-unit*4 + (voices > 1 ? (rest.Voice == "1" ? -unit*3 : unit*3) : 0);
            DrawMusicGlyph(canvas,code,x-symbolUnit,y,symbolUnit,StaffColor(hand));
            if (!rest.WholeMeasure && rhythm.Dotted)
                DrawMusicGlyph(canvas,0xE1E7,x+symbolUnit*1.7f,y-symbolUnit,symbolUnit,StaffColor(hand));
        }
    }

    private void DrawTies(Canvas canvas, Hand hand, float bottom, float unit, float symbolUnit, float cursor, double now, double visible)
    {
        foreach (var (from,to) in tiePairs)
        {
            var a = writtenNotes[from]; var b = writtenNotes[to];
            if (a.Note.Hand != hand || b.Note.Hand != hand || b.Note.Beat < now-.5 || a.Note.Beat > now+visible) continue;
            var step = WrittenStep(a);
            var side = step < 4 ? 1 : -1;
            var x1 = StaffX(a.Note.Beat, cursor, now) + symbolUnit * .8f;
            var x2 = StaffX(b.Note.Beat, cursor, now) - symbolUnit * .8f;
            if (x2 <= x1) continue;
            var y = bottom-step*unit+side*symbolUnit*1.4f;
            var curve = Math.Min(symbolUnit*3,(x2-x1)*.2f)*side;
            var path = tiePath;
            path.Rewind();
            path.MoveTo(x1,y);
            path.CubicTo(x1+(x2-x1)/3,y+curve,x2-(x2-x1)/3,y+curve,x2,y);
            paint.Color = StaffColor(hand); paint.StrokeWidth = Math.Max(D(1),symbolUnit*.18f);
            paint.SetStyle(Paint.Style.Stroke); canvas.DrawPath(path,paint); paint.SetStyle(Paint.Style.Fill);
        }
    }
}
