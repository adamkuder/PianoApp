using PianoApp.Core;

internal static class PlaybackStartTests
{
    public static void Run(Action<string, Action> test, Action<bool, string> check)
    {
        test("Seven-second countdown is independent of tempo and fires once", () =>
        {
            foreach (var tempo in new[] { 30, 60, 127, 240 })
            {
                var start = new PlaybackStart();
                start.Play(11.25, tempo);
                for (var i = 0; i < 7; i++)
                {
                    check(start.SecondsLeft(11.25 + i) == 7 - i, "Remaining wall seconds");
                    check(!start.TryStart(11.25 + i + .999) && !start.Running, "No early start");
                }
                check(start.TryStart(18.25) && start.Running && start.SecondsLeft(18.25) == 0, "Deadline");
                check(!start.TryStart(18.25, noteOn: true) && !start.TryStart(90), "No double start");
            }
        });

        test("Zero countdown starts synchronously without a pulse or pending start", () =>
        {
            var start = new PlaybackStart();
            start.Play(0, 60, 10);
            start.Pause();
            start.Play(1, 60, 0);
            check(start.Active && start.Running && !start.CountingDown, "No tick needed to start");
            check(start.SecondsLeft(1) == 0 && !start.TakePulse(1, 60), "No countdown display or cue");
            check(!start.TryStart(1, noteOn: true) && !start.TryStart(10), "No second start at the old deadline");
            start.Reset();
            start.Play(12, 60, 3);
            check(start.SecondsLeft(12) == 3 && start.TryStart(12.1, noteOn: true), "New setting takes effect after reset");
        });

        test("Countdown respects every slider value from one to ten seconds", () =>
        {
            var start = new PlaybackStart();
            for (var delay = 1; delay <= 10; delay++)
            {
                start.Reset();
                start.Play(20, 127, delay);
                check(start.CountingDown && start.SecondsLeft(20) == delay, $"Initial count for {delay} s");
                check(!start.TryStart(20 + delay - .001), $"Wait the full {delay} s");
                check(start.TryStart(20 + delay) && start.Running, $"Start after {delay} s");
                check(!start.TryStart(40), "Timing callback is consumed once");
            }
        });

        test("Countdown enforces the slider bounds and keeps the selected deadline", () =>
        {
            var start = new PlaybackStart();
            start.Play(0, 120, -1);
            check(start.Running, "Negative values start immediately");
            start.Reset();
            start.Play(1, 120, 11);
            start.Play(2, 120, 0);
            check(start.SecondsLeft(2) == 9 && start.TryStart(11), "Maximum of ten seconds, unchanged while active");
        });

        test("First key ends countdown and plays the first chord in every practice mode", () =>
        {
            var score = new Score("Start", [new(60, 0, 1, Hand.Right), new(48, 0, 1, Hand.Left), new(64, 1, 1, Hand.Right)]);
            foreach (var mode in Enum.GetValues<PracticeMode>())
            {
                var start = new PlaybackStart();
                var session = new PracticeSession(score, Hand.Both, mode, 120, countIn: false);
                start.Play(0, 120, 10);
                var starts = 0;
                var midi = new MidiDecoder((key, on) =>
                {
                    if (on && start.TryStart(1.25, noteOn: true)) starts++;
                    if (on && start.Running) session.Press(key);
                    else if (!on) session.Release(key);
                });
                midi.Feed([0x80, 60, 64, 0x90, 48, 0]);
                check(start.CountingDown && !start.Running, "Key-up and zero velocity do not start playback");
                midi.Feed([0x90, 60, 100]);
                check(start.Running && session.Correct == 1 && session.Beat == 0, "First key is scored at the start");
                midi.Feed([0x90, 48, 100]);
                check(starts == 1 && session.Correct == 2 && session.Wrong == 0, "First chord counts once");
                session.Tick(.5);
                check(session.Beat == 1 && !start.TryStart(10), "No leftover countdown or four-beat delay");
            }
        });

        test("Playback countdown cancellation, pause, repeat and restart", () =>
        {
            var start = new PlaybackStart();
            check(!start.TryStart(0, noteOn: true), "Idle keyboard stays idle");
            start.Play(1, 72);
            start.Pause();
            check(!start.Active && !start.TryStart(9) && !start.TryStart(9, noteOn: true), "Cancelled start stays cancelled");
            start.Play(10, 72);
            start.Play(13, 72);
            check(start.SecondsLeft(13) == 4, "Repeated play request keeps the original deadline");
            check(start.TryStart(13, noteOn: true), "Early start");
            start.Pause();
            start.Play(14, 72);
            check(start.Running && !start.CountingDown, "Pause and loop resume without a delay");
            start.Reset();
            start.Play(15, 72);
            check(!start.TryStart(17) && start.SecondsLeft(17) == 5, "Previous deadline is obsolete");
            check(start.TryStart(22, noteOn: true) && !start.TryStart(22), "Key and timeout on the same frame");
        });

        test("Metronome cues fit inside the countdown and stop on first key", () =>
        {
            var start = new PlaybackStart();
            start.Play(0, 60);
            var pulses = Enumerable.Range(0, 700).Where(i => start.TakePulse(i / 100d, 60)).ToArray();
            check(pulses.SequenceEqual([300, 400, 500, 600]), "One pulse per beat before the downbeat");
            start.Reset();
            start.Play(0, 30);
            check(!start.TakePulse(.1, 30) && start.TakePulse(1, 30), "Do not extend the wait at 30 BPM");
            check(start.TryStart(1.5, noteOn: true) && !start.TakePulse(3, 30), "Skip remaining beats");
            start.Reset();
            start.Play(0, 120, 1);
            check(start.TakePulse(0, 120) && start.TakePulse(.5, 120) && !start.TakePulse(1, 120),
                "Only two beats fit into one second");
            check(start.TryStart(1), "Short countdown ends on time");
        });
    }
}
