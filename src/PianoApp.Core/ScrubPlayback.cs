namespace PianoApp.Core;

public sealed class ScrubPlayback
{
    public bool Active { get; private set; }
    private bool resume;

    public void Begin(bool playing)
    {
        if (Active) return;
        Active = true;
        resume = playing;
    }

    public bool End()
    {
        var result = Active && resume;
        Cancel();
        return result;
    }

    public void Cancel() { Active = false; resume = false; }
}
