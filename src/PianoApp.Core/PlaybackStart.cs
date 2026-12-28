namespace PianoApp.Core;

// All time values come from the same monotonic clock as the player.
// The frame callback and note-on both consume the same pending start.
public sealed class PlaybackStart
{
    public const int DefaultDelaySeconds = 7;
    public const int MaxDelaySeconds = 10;
    private enum State { Ready, CountingDown, Running, Paused }
    private State state;
    private int countdownSeconds;
    private double deadline;
    private int previousBeats;

    public bool CountingDown => state == State.CountingDown;
    public bool Running => state == State.Running;
    public bool Active => CountingDown || Running;

    public void Reset() => state = State.Ready;

    public void Play(double now, int tempo, int delaySeconds = DefaultDelaySeconds)
    {
        if (Active) return;
        countdownSeconds = Math.Clamp(delaySeconds, 0, MaxDelaySeconds);
        if (state == State.Paused || countdownSeconds == 0)
        {
            state = State.Running;
            return;
        }
        deadline = now + countdownSeconds;
        previousBeats = (int)Math.Floor(countdownSeconds * tempo / 60d) + 1;
        state = State.CountingDown;
    }

    public void Pause()
    {
        if (CountingDown) Reset();
        else if (Running) state = State.Paused;
    }

    public int SecondsLeft(double now) =>
        CountingDown ? (int)Math.Ceiling(Math.Clamp(deadline - now, 0, countdownSeconds)) : 0;

    public bool TryStart(double now, bool noteOn = false)
    {
        if (!CountingDown || !noteOn && now < deadline) return false;
        state = State.Running;
        return true;
    }

    // Fit the metronome cues into the last four beats, even at very slow tempos.
    public bool TakePulse(double now, int tempo)
    {
        if (!CountingDown || now >= deadline) return false;
        var beats = (int)Math.Ceiling((deadline - now) * tempo / 60);
        var pulse = beats is >= 1 and <= 4 && beats < previousBeats;
        previousBeats = beats;
        return pulse;
    }
}
