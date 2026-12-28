namespace PianoApp.Core;

public readonly record struct RetrySettings(int Mistakes, int Measures)
{
    public const int MaxMistakes = 10;
    public const int MaxMeasures = 8;
    public static RetrySettings Default => new(3, 1);
    public RetrySettings Clamped() => new(Math.Clamp(Mistakes, 0, MaxMistakes), Math.Clamp(Measures, 1, MaxMeasures));
}

public readonly record struct MeasureRetry(Note TriggerNote, PracticeSection Measure, int Mistakes)
{
    public Hand Hand => TriggerNote.Hand;

    // The visual cue belongs to the last failed attack, even if the replay starts in an earlier bar.
    public bool IsTrigger(Note note) => note.Hand == Hand && note.Pitch == TriggerNote.Pitch
        && Math.Abs(note.Beat - TriggerNote.Beat) < .000001;

    public (int First, int Last) DisplayRange(Score song, PracticeSection? loop)
    {
        var offset = PianoLessons.MeasureOffset(song) + (loop?.FirstMeasure ?? 1) - 1;
        return (offset + Measure.FirstMeasure, offset + Measure.LastMeasure);
    }
}

public sealed partial class PracticeSession
{
    private readonly Score score;
    private readonly Hand practicedHand;
    private sealed class HandMistakes
    {
        // A unison in two voices and a tied note each require only one attack.
        public readonly HashSet<(double Beat, int Pitch)> FailedNotes = [];
        public int Streak;
        public double FirstBeat;
    }

    private readonly HandMistakes leftMistakes = new(), rightMistakes = new();
    private HandMistakes MistakesFor(Hand hand) => hand == Hand.Left ? leftMistakes : rightMistakes;
    private IReadOnlyList<PracticeSection>? measures;
    private RetrySettings retryOptions = RetrySettings.Default;

    public RetrySettings RetryOptions
    {
        get => retryOptions;
        set
        {
            var next = value.Clamped();
            if (next.Mistakes != retryOptions.Mistakes) leftMistakes.Streak = rightMistakes.Streak = 0;
            retryOptions = next;
        }
    }

    private void RecordHit(int index)
    {
        if (!hit.Add(index)) return;
        Correct++;
        var note = Notes[index];
        var mistakes = MistakesFor(note.Hand);
        // Wait mode requires a correction before advancing. Only a first-try hit breaks the streak.
        if (!mistakes.FailedNotes.Contains((note.Beat, note.Pitch))) mistakes.Streak = 0;
    }

    private int MistakeTarget(int pitch)
    {
        // Keep a failed note eligible until it is played, so retries do not spill onto chord neighbours.
        var target = TargetIndices
            .Where(i => !hit.Contains(i))
            .OrderBy(i => Math.Abs(Notes[i].Beat - Beat))
            .ThenBy(i => Math.Abs(Notes[i].Pitch - pitch))
            .FirstOrDefault(-1);
        if (target >= 0 || Mode == PracticeMode.Wait) return target;

        // A late attempt can still belong to the sounding chord. Never charge a rest to a future note.
        var end = noteWindow.End(Beat);
        if (end == 0) return -1;
        var onset = Notes[end - 1].Beat;
        for (var i = noteWindow.Start(onset); i < end; i++)
            if (!hit.Contains(i) && Beat < onset + Notes[i].Duration &&
                (target < 0 || Math.Abs(Notes[i].Pitch - pitch) < Math.Abs(Notes[target].Pitch - pitch)))
                target = i;
        return target;
    }

    private MeasureRetry? RecordMistake(int pitch)
    {
        var target = MistakeTarget(pitch);
        if (target < 0) return null;
        var note = Notes[target];
        var mistakes = MistakesFor(note.Hand);
        if (!mistakes.FailedNotes.Add((note.Beat, note.Pitch))) return null;
        Wrong++;
        if (retryOptions.Mistakes == 0) return null;

        if (mistakes.Streak == 0) mistakes.FirstBeat = note.Beat;
        if (++mistakes.Streak < retryOptions.Mistakes) return null;
        mistakes.Streak = 0;

        // Count backwards from the first failed note's written measure, even across a barline.
        measures ??= PracticeSection.Divide(score, 1);
        var measure = PracticeSection.AtBeat(measures, mistakes.FirstBeat) ?? measures.FirstOrDefault();
        if (measure == null) return null;
        var first = Math.Max(1, measure.FirstMeasure - retryOptions.Measures + 1);
        return new MeasureRetry(note, PracticeSection.Span(measures, first, measure.FirstMeasure), retryOptions.Mistakes);
    }

    public PracticeSession RepeatMeasure(MeasureRetry retry)
    {
        var from = retry.Measure.Start;
        // A saved session may have started halfway through the measure being retried.
        var replay = new PracticeSession(score, practicedHand, Mode, Tempo, Math.Min(startBeat, from), countIn: false)
        {
            RetryOptions = retryOptions
        };
        var first = replay.noteWindow.Start(from - .000001);
        if (first == replay.Notes.Count) return replay;

        // Keep the score, but give each note a fresh first attempt on this pass.
        replay.Wrong = Wrong;
        replay.hit.UnionWith(hit.Where(i => i < first));
        replay.missed.UnionWith(missed.Where(i => i < first));
        replay.Correct = replay.hit.Count;
        replay.Missed = replay.missed.Count;
        replay.nextMiss = first;
        if (Mode == PracticeMode.Wait)
        {
            replay.step = Array.BinarySearch(replay.steps, Math.Round(replay.Notes[first].Beat, 5));
            replay.Beat = replay.TargetBeat;
        }
        else
        {
            replay.Beat = from;
            replay.elapsed = (from - replay.startBeat) * 60 / Tempo;
        }
        return replay;
    }
}
