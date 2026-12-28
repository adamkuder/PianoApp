using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed class PianoAccompaniment : IDisposable
{
    private readonly PianoSampleBank bank;
    private readonly SampleAccompaniment sequence;
    private readonly Action failed;
    private readonly bool silent;
    private readonly List<Voice> voices = [];
    private bool stopped, paused;
    public bool Ready => silent || stopped || bank.Ready;
    public bool Finished => stopped || (Ready && sequence.Finished && voices.Count == 0);

    public PianoAccompaniment(PianoSampleBank bank, Score score, Hand hand, double startBeat, Action failed)
    {
        this.bank = bank;
        this.failed = failed;
        silent = hand == Hand.Both;
        sequence = new SampleAccompaniment(score, hand, startBeat);
    }

    public void Update(PracticeSession session, double seconds = 0)
    {
        if (stopped || !Ready) return;
        if (!silent && bank.Failed) { Fail(); return; }
        try
        {
            if (paused)
            {
                foreach (var voice in voices) bank.Resume(voice.Stream);
                paused = false;
            }
            foreach (var voice in voices.ToArray())
            {
                voice.Elapsed += Math.Max(0, seconds);
                var volume = PianoSamples.ReleaseVolume(voice.Elapsed, voice.Duration);
                if (volume <= 0) { bank.Stop(voice.Stream); voices.Remove(voice); }
                else if (voice.Elapsed > voice.Duration) bank.Volume(voice.Stream, volume);
            }
            foreach (var attack in sequence.Advance(session, seconds))
            {
                var stream = bank.Play(attack.Pitch);
                if (stream == 0) throw new IOException(Localizer.Text("Nie udało się odtworzyć próbki fortepianu."));
                voices.Add(new Voice(stream, attack.Seconds));
            }
        }
        catch (Exception) { Fail(); }
    }

    private void Fail()
    {
        if (stopped) return;
        Dispose();
        failed();
    }

    public void Pause()
    {
        if (stopped || paused) return;
        foreach (var voice in voices) bank.Pause(voice.Stream);
        paused = true;
    }

    public void Dispose()
    {
        if (stopped) return;
        stopped = true;
        foreach (var voice in voices) bank.Stop(voice.Stream);
        voices.Clear();
    }

    private sealed class Voice(int stream, double duration)
    {
        public int Stream { get; } = stream;
        public double Duration { get; } = duration;
        public double Elapsed { get; set; }
    }
}
