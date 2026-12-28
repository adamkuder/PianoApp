using PianoApp.Core;
using PianoApp.Mobile;

internal static class MeasureRetryTests
{
    public static void Run(Action<string, Action> test, Action<bool, string> check)
    {
        static MeasureRetry? Tap(PracticeSession session, int pitch)
        {
            var result = session.Press(pitch);
            session.Release(pitch);
            return result;
        }

        test("Retry sound defaults to the previous level, respects mute and caps gain at 100%", () =>
        {
            var plays = new List<(float Gain, bool Loop)>();
            var sound = new RetrySound((gain, loop) => { plays.Add((gain, loop)); return plays.Count; },
                (_, _) => throw new Exception("Unexpected volume change"),
                _ => throw new Exception("Unexpected loop"), _ => { });
            sound.Play(RetrySound.DefaultPercent);
            sound.Play(0);
            sound.Play(-1);
            sound.Play(1);
            sound.Play(100);
            sound.Play(101);
            check(plays.SequenceEqual([(.05f, false), (.01f, false), (1f, false), (1f, false)]),
                "Muted playback starts no stream and normal cues play once");
        });

        test("Retry sound previews a drag on one stream and mutes immediately at zero", () =>
        {
            var plays = new List<(float Gain, bool Loop)>();
            var changes = new List<(int Stream, float Gain)>();
            var finishes = new List<int>();
            var stops = new List<int>();
            var sound = new RetrySound((gain, loop) => { plays.Add((gain, loop)); return plays.Count; },
                (id, gain) => changes.Add((id, gain)), finishes.Add, stops.Add);
            for (int i = 1; i <= 100; i++) sound.Play(i, dragging: true);
            check(plays.SequenceEqual([(.01f, true)]) && changes.Count == 99 &&
                changes.All(change => change.Stream == 1) && changes[^1].Gain == 1, "No restarts while sliding");
            sound.Play(0, dragging: true);
            sound.Play(0, dragging: true);
            check(stops.SequenceEqual([1]), "Zero stops the live preview immediately");
            sound.Play(22, dragging: true);
            sound.EndDrag();
            sound.EndDrag();
            check(finishes.SequenceEqual([2]) && stops.Count == 1, "Allow the final pass to finish once");
            sound.Play(22);
            check(plays.SequenceEqual([(.01f, true), (.22f, true), (.22f, false)]) && stops.SequenceEqual([1, 2]),
                "The next cue uses the previewed level without overlapping the preview");
            sound.Stop();
            sound.Stop();
            check(stops.SequenceEqual([1, 2, 3]), "Closing or pausing is idempotent");
        });

        test("Retry preview can recover from a pending sample load and an interrupted drag", () =>
        {
            int calls = 0;
            var stops = new List<int>();
            var sound = new RetrySound((_, _) => ++calls == 1 ? 0 : calls,
                (_, _) => throw new Exception("No live preview"), _ => throw new Exception("No loop to finish"), stops.Add);
            sound.Play(10, dragging: true);
            sound.Play(11, dragging: true);
            sound.Stop();
            sound.EndDrag();
            sound.Play(12, dragging: true);
            sound.Stop();
            check(calls == 3 && stops.SequenceEqual([2, 3]), "Do not retain a failed or stopped stream");
        });

        test("Retry shake settles before the dialog and the halo pulses once", () =>
        {
            check(RetryFrame.At(0) == default && RetryFrame.At(1) == default, "Start and finish at rest");
            check(RetryFrame.At(.1f).OffsetDp > 2 && RetryFrame.At(.3f).OffsetDp < -1, "Move gently in both directions");
            check(RetryFrame.At(.5f).OffsetDp < RetryFrame.At(.1f).OffsetDp && RetryFrame.At(.5f).Pulse == 1,
                "The second swing is softer as the highlight peaks");
            for (var ms = 0; ms <= RetryFrame.DurationMs; ms++)
            {
                var frame = RetryFrame.At((float)ms / RetryFrame.DurationMs);
                check(Math.Abs(frame.OffsetDp) <= 3 && frame.Pulse is >= 0 and <= 1, "Bound the shake and pulse");
                if (ms >= RetryFrame.DurationMs - 60) check(frame.OffsetDp == 0, "Rest before showing the dialog");
            }
        });

        test("Retry highlights only the triggering note of a chord, once per attempt", () =>
        {
            var score = new Score("Chord", [new(64, 0, 1, Hand.Left), new(60, 0, 1, Hand.Right),
                new(64, 0, 1, Hand.Right), new(64, 1, 1, Hand.Right)]);
            var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 80) { RetryOptions = new(1, 1) };
            var retry = Tap(session, 65) ?? throw new Exception("Missing cue");
            check(score.Notes.Where(retry.IsTrigger).SequenceEqual([score.Notes[2]]), "Match hand, expected pitch and written onset");
            check(!retry.IsTrigger(score.Notes[2] with { Pitch = 65 }), "The incorrect key is not the expected note");
            check(Tap(session, 65) == null, "Another wrong key press on the same note must not replay the effect");
        });

        test("Retry threshold counts distinct notes, even for repeated pitches in every mode", () =>
        {
            var score = new Score("Threshold", Enumerable.Range(0, 20).Select(i => new Note(60, i, 1, Hand.Right)).ToList());
            foreach (var mode in Enum.GetValues<PracticeMode>())
            for (var threshold = 0; threshold <= 10; threshold++)
            {
                var session = new PracticeSession(score, Hand.Right, mode, 60, countIn: false)
                {
                    RetryOptions = new(threshold, 8)
                };
                for (var i = 1; i <= 20; i++)
                {
                    var retry = Tap(session, 61);
                    var expected = threshold > 0 && i % threshold == 0;
                    check(retry.HasValue == expected && (!expected || retry?.Mistakes == threshold),
                        $"Prompt at the selected threshold only ({mode}, {threshold}, note {i})");
                    check(Tap(session, 61) == null && Tap(session, 59) == null && session.Wrong == i,
                        "Changing the wrong key or declining a prompt cannot count the same note again");
                    Tap(session, 60);
                    session.Tick(1);
                }
                check(session.Wrong == 20 && session.Correct == 20, "Count a single error per corrected note even with prompts off");
            }
        });

        test("Retry settings can change mid-session without losing results or inheriting disabled mistakes", () =>
        {
            var session = new PracticeSession(Score.Demo(), Hand.Right, PracticeMode.Wait, 72);
            check(session.RetryOptions == new RetrySettings(3, 1), "Existing default");
            Tap(session, 60);
            Tap(session, 61);
            Tap(session, 61);
            Tap(session, 62);
            session.RetryOptions = new(-1, 15);
            check(session.RetryOptions == new RetrySettings(0, 8) && Tap(session, 61) == null, "Clamp stored preferences");
            session.RetryOptions = new(25, 0);
            check(session.RetryOptions == new RetrySettings(10, 1), "Upper threshold and lower range bound");
            session.RetryOptions = new(2, 8);
            check(Tap(session, 63) == null && session.Wrong == 2, "Changing the threshold does not rearm the same note");
            Tap(session, 64);
            check(Tap(session, 61) == null, "Fresh streak after changing the threshold");
            Tap(session, 65);
            session.RetryOptions = new(2, 4);
            var retry = Tap(session, 61);
            check(retry?.Mistakes == 2 && retry?.DisplayRange(Score.Demo(), null) == (1, 1), "Only available bars are offered");
            check(session.Correct == 4 && session.Wrong == 4 && session.TargetBeat == 4, "Settings do not restart playback");
        });

        test("Retry spans one through eight measures including the mistake and respects irregular barlines", () =>
        {
            double[] starts = [0, 1, 4, 7, 9.5, 12, 16, 20, 23, 24];
            var score = new Score("Mixed meter", starts.Select((beat, i) => new Note(60 + i, beat, 1, Hand.Right)).ToList(),
                MeasureStarts: [.. starts], TotalBeats: 27);
            foreach (var mode in Enum.GetValues<PracticeMode>())
            for (var count = 1; count <= 8; count++)
            {
                var session = new PracticeSession(score, Hand.Right, mode, 60, countIn: false)
                {
                    RetryOptions = new(1, count)
                };
                for (var i = 0; i < 8; i++)
                {
                    Tap(session, 60 + i);
                    session.Tick(starts[i + 1] - starts[i]);
                }
                var retry = Tap(session, 54) ?? throw new Exception("Expected immediate retry prompt");
                var first = 9 - count;
                check(retry.DisplayRange(score, null) == (first + 1, 9), "The ninth measure ends the suggested range");
                check(retry.Measure.Start == starts[first] && retry.Measure.End == starts[9], "Use score boundaries");
                var replay = session.RepeatMeasure(retry);
                check(replay.Beat == starts[first] && replay.Correct == first && replay.Wrong == 1, "Earlier measures keep their scores");
                check(replay.RetryOptions == session.RetryOptions && Tap(replay, 54)?.Mistakes == 1, "Retain both settings on replay");
            }
        });

        test("Retry counts separate written notes for each hand, even in crossed parts", () =>
        {
            var score = new Score("Crossing", Enumerable.Range(0, 3).SelectMany(i => new[]
                { new Note(72, i, 1, Hand.Left), new Note(48, i, 1, Hand.Right) }).ToList());
            var session = new PracticeSession(score, Hand.Both, PracticeMode.Wait, 80);
            for (var i = 0; i < 2; i++)
            {
                check(Tap(session, 71) == null && Tap(session, 49) == null, "Two mistakes per hand are not three");
                session.Press(48);
                Tap(session, 72);
                session.Release(48);
            }
            session.Press(48);
            check(Tap(session, 71)?.Hand == Hand.Left, "Correct right-hand note leaves the left-hand streak intact");
            check(session.Correct == 5 && session.Wrong == 5 && session.Held.Contains(48), "Offering a retry does not rewind");
            check(Tap(session, 73) == null && session.Wrong == 5, "Continuing keeps the current note counted");
            session.Press(72);
            check(session.Finished && session.Correct == 6, "Can keep playing the original chord");
        });

        test("Different written chord notes count once each and duplicated voices share the same attack", () =>
        {
            var score = new Score("Chord", [new(60, 0, 1, Hand.Right), new(60, 0, 1, Hand.Right, Voice: "2"),
                new(64, 0, 1, Hand.Right), new(67, 0, 1, Hand.Right), new(72, 1, 1, Hand.Right)]);
            var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 80);
            foreach (var pitch in new[] { 59, 61, 59, 61 })
                check(Tap(session, pitch) == null && session.Wrong == 1, "Repeated failures stay on C");
            session.Press(60);
            check(Tap(session, 63) == null && session.Wrong == 2, "E is a separate note");
            session.Press(64);
            check(Tap(session, 66)?.Mistakes == 3 && session.Wrong == 3, "G is the third distinct note");
            session.Press(67);
            check(session.Correct == 4 && session.TargetBeat == 1, "A unison still credits both voices");
        });

        test("A first-try hit resets the mistake streak and MIDI corrections leave it intact", () =>
        {
            var score = new Score("Low right", [new(45, 0, 1, Hand.Right), new(47, 1, 1, Hand.Right), new(45, 2, 1, Hand.Right),
                new(47, 3, 1, Hand.Right), new(45, 4, 1, Hand.Right)], MeasureStarts: [0, 2, 4]);
            var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 90);
            var suggestions = new List<MeasureRetry>();
            var midi = new MidiDecoder((key, on) =>
            {
                if (!on) session.Release(key);
                else if (session.Press(key) is { } retry) suggestions.Add(retry);
            });
            midi.Feed([0x90, 44, 80, 44, 90, 44, 80, 44, 0, 46, 90, 46, 0, 45, 80, 45, 0]);
            check(session.Wrong == 1 && session.Correct == 1 && suggestions.Count == 0, "Held notes and retries belong to the same note");
            midi.Feed([0x90, 47, 80, 47, 0, 44, 80, 44, 0, 45, 80, 45, 0, 46, 80, 46, 0, 47, 80, 47, 0]);
            check(suggestions.Count == 0 && session.Wrong == 3, "The clean second note broke the first streak");
            midi.Feed([0x90, 48, 90]);
            check(suggestions.Count == 1 && suggestions[0].Hand == Hand.Right, "Use the written hand below middle C");
            check(suggestions[0].Measure.Start == 2, "Anchor at the first error after the clean note");
        });

        test("Default retry starts in the first of three affected measures in all modes", () =>
        {
            double[] starts = [0, 1, 4, 7, 9.5, 12, 16];
            var score = new Score("Crossing barlines", starts.Select((beat, i) => new Note(60 + i, beat, 1, Hand.Right)).ToList(),
                MeasureStarts: [.. starts], TotalBeats: 19);
            foreach (var mode in Enum.GetValues<PracticeMode>())
            foreach (var length in new[] { 1, 2, 8 })
            {
                var session = new PracticeSession(score, Hand.Right, mode, 60, countIn: false);
                if (length != 1) session.RetryOptions = new(3, length);
                for (var i = 0; i < 5; i++)
                {
                    if (i >= 3) check(Tap(session, 59) == null, "Wait for three different notes");
                    Tap(session, 60 + i);
                    session.Tick(starts[i + 1] - starts[i]);
                }
                var retry = Tap(session, 59) ?? throw new Exception("Expected prompt on the sixth measure");
                check(retry.IsTrigger(score.Notes[5]) && !retry.IsTrigger(score.Notes[3]), "Highlight the last mistake, rewind to the first");
                var first = Math.Max(1, 4 - length + 1);
                check(retry.DisplayRange(score, null) == (first, 4), "Count backwards from the first failed measure, not the sixth");
                var replay = session.RepeatMeasure(retry);
                check(replay.Beat == starts[first - 1] && replay.Correct == first - 1 && replay.Wrong == 3, "Restore the exact written boundary");
            }
        });

        test("Wait retry uses the first error after a pickup and preserves earlier results", () =>
        {
            var score = new Score("Pickup", [
                new(60, 0, 1, Hand.Right), new(62, 1.5, 1, Hand.Right),
                new(64, 3, 1, Hand.Right), new(65, 4, 1, Hand.Right)], MeasureStarts: [0, 1, 4], TotalBeats: 7);
            var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 73);
            Tap(session, 60);
            Tap(session, 61);
            Tap(session, 62);
            Tap(session, 61);
            Tap(session, 64);
            var retry = Tap(session, 61) ?? throw new Exception("Missing retry after three notes");
            check(retry.Measure.FirstMeasure == 2 && retry.Measure.Start == 1, "Use the written barline, including opening rests");
            var replay = session.RepeatMeasure(retry);
            check(replay.Correct == 1 && replay.WasHit(0) && !replay.WasHit(1) && replay.Wrong == 3, "Replayed notes cannot score twice");
            check(replay.TargetBeat == 1.5 && replay.Tempo == 73 && replay.Held.Count == 0, "Restore the first attack without a stuck key");
            Tap(replay, 62);
            Tap(replay, 64);
            check(replay.TargetBeat == 4 && !replay.Finished, "Continue to the next measure without creating a loop");
            Tap(replay, 65);
            check(replay.Finished && replay.Correct == score.Notes.Count, "Count every correct note once");
        });

        test("Timed retry restores the clock and scores without treating omissions as wrong presses", () =>
        {
            var score = new Score("Meter", [
                new(60, 0, 1, Hand.Left), new(62, 1, 1, Hand.Left), new(64, 2, 1, Hand.Left),
                new(65, 3, 1, Hand.Left), new(67, 4, 1, Hand.Left), new(69, 5, 1, Hand.Left)], MeasureStarts: [0, 3, 5], TotalBeats: 6);
            foreach (var mode in new[] { PracticeMode.Flow, PracticeMode.Rhythm })
            {
                var session = new PracticeSession(score, Hand.Left, mode, 120, countIn: false);
                session.Tick(1.7);
                check(session.Missed == 4, "Four omissions before any input");
                check(Tap(session, 66) == null && Tap(session, 66) == null && session.Wrong == 1, "Late attempts count once");
                session.Tick(.3);
                check(Tap(session, 66) == null, "Second error");
                session.Tick(.5);
                var retry = Tap(session, 66) ?? throw new Exception("Missing timed retry");
                check(retry.Hand == Hand.Left && retry.Measure.Start == 3, "Between attacks the score identifies the hand");
                var replay = session.RepeatMeasure(retry);
                check(replay.Beat == 3 && replay.Missed == 3 && replay.Wrong == 3, "Keep only earlier omissions and count wrong attempts");
                Tap(replay, 65);
                replay.Tick(.5);
                Tap(replay, 67);
                replay.Tick(.5);
                Tap(replay, 69);
                replay.Tick(.7);
                check(replay.Finished && replay.Correct == 3 && replay.Missed == 3, "No duplicate misses or built-in count-in");
            }
        });

        test("Timed mistakes belong to the written note even on an early attack and never to rests", () =>
        {
            var score = new Score("Rests", [new(60, 2, .5, Hand.Right), new(62, 4, .5, Hand.Right)],
                MeasureStarts: [0, 2, 4], TotalBeats: 6);
            var session = new PracticeSession(score, Hand.Right, PracticeMode.Rhythm, 60, countIn: false)
                { RetryOptions = new(1, 1) };
            check(Tap(session, 55) == null && session.Wrong == 0, "Opening silence");
            session.Tick(1.9);
            check(Tap(session, 59)?.Measure.Start == 2, "Use the upcoming written bar, not the clock before the barline");
            Tap(session, 60);
            session.Tick(1.1);
            check(Tap(session, 65) == null && session.Wrong == 1, "A rest cannot consume a future note");
            session.Tick(1);
            check(Tap(session, 65)?.Measure.Start == 4, "The next note can still trigger a retry");
        });

        test("Retry within a resumed lesson loop uses local beats and the original measure number", () =>
        {
            var lesson = PianoLessons.All.First(l => l.Fragment is { First: > 1 });
            var score = new Score("Excerpt", [
                new(55, 0, 1, Hand.Left), new(56, 3, 1, Hand.Left), new(57, 4, 1, Hand.Left),
                new(59, 6, 1, Hand.Left), new(60, 7, 1, Hand.Left)],
                lesson.Source, MeasureStarts: [0, 3, 6], TotalBeats: 9);
            var loop = PracticeSection.FromMeasures(score, 2, 3);
            var session = new PracticeSession(loop.Extract(score), Hand.Left, PracticeMode.Wait, 68, 1);
            Tap(session, 54);
            Tap(session, 57);
            Tap(session, 54);
            Tap(session, 59);
            var retry = Tap(session, 54) ?? throw new Exception("Missing retry in a resumed lesson");
            var first = lesson.Fragment!.First + 1;
            check(retry.Measure.Start == 0 && retry.DisplayRange(score, loop) == (first, first),
                "Apply the lesson and loop offsets exactly once");
            var replay = session.RepeatMeasure(retry);
            check(replay.Targets.Single().Pitch == 56 && replay.Notes.Count == 4, "Include notes before the saved location, inside the loop");
            Tap(replay, 56);
            Tap(replay, 57);
            replay.RetryOptions = new(1, 1);
            check(Tap(replay, 54)?.DisplayRange(score, loop) == (first + 1, first + 1), "A new pass permits a fresh mistake on the same note");
            Tap(replay, 59);
            replay.RetryOptions = new(1, 8);
            var range = Tap(replay, 54) ?? throw new Exception("Missing multi-measure retry");
            check(range.DisplayRange(score, loop) == (first, first + 1) && range.Measure.Start == 0,
                "A long retry stops at the loop start, with the lesson offset applied once");
            var restarted = replay.RepeatMeasure(range);
            check(restarted.Targets.Single().Pitch == 56 && restarted.RetryOptions.Measures == 8,
                "A clipped retry does not change the preferred length");
        });
    }
}
