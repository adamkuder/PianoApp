namespace PianoApp.Mobile;

// The cue and its preview share one stream and the same volume scale.
internal sealed class RetrySound(Func<float, bool, int> play, Action<int, float> setVolume,
    Action<int> finishLoop, Action<int> stop)
{
    public const int DefaultPercent = 5;
    public const int MaxPercent = 100;
    public static int Clamp(int percent) => Math.Clamp(percent, 0, MaxPercent);

    private int stream;
    private bool looping;

    public void Play(int percent, bool dragging = false)
    {
        var gain = Clamp(percent) / (float)MaxPercent;
        if (gain == 0)
        {
            Stop();
            return;
        }
        if (dragging && looping)
        {
            setVolume(stream, gain);
            return;
        }
        Stop();
        stream = play(gain, dragging);
        looping = dragging && stream != 0;
    }

    public void EndDrag()
    {
        // Let the current pass finish so short swipes are audible too.
        if (looping) finishLoop(stream);
        looping = false;
    }

    public void Stop()
    {
        if (stream != 0) stop(stream);
        stream = 0;
        looping = false;
    }
}
