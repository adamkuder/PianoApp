using Android.Content;
using Android.Media;
using PianoApp.Core;
using System.Collections.Concurrent;

namespace PianoApp.Mobile;

public sealed class PianoSampleBank : IDisposable
{
    private readonly SoundPool pool;
    private readonly Dictionary<int,int> sounds = [];
    private readonly ConcurrentDictionary<int,bool> loaded = new();
    private readonly int retrySample;
    private volatile bool retryReady;
    internal RetrySound Retry { get; }
    private volatile bool failed;
    public bool Ready => failed || loaded.Count == PianoSamples.Roots.Length;
    public bool Failed => failed;

    public PianoSampleBank(Context context)
    {
        using var attributes = new AudioAttributes.Builder()!
            .SetUsage(AudioUsageKind.Media)!.SetContentType(AudioContentType.Music)!.Build()!;
        pool = new SoundPool.Builder()!.SetMaxStreams(64)!.SetAudioAttributes(attributes)!.Build()!;
        Retry = new RetrySound(
            (gain, loop) => retryReady ? pool.Play(retrySample, gain, gain, 1, loop ? -1 : 0, 1f) : 0,
            (stream, gain) => pool.SetVolume(stream, gain, gain),
            stream => pool.SetLoop(stream, 0),
            stream => pool.Stop(stream));
        pool.LoadComplete += (_, args) =>
        {
            // The optional cue must not change piano readiness or disable accompaniment.
            if (args.SampleId == retrySample)
            {
                retryReady = args.Status == 0;
                return;
            }
            if (args.Status != 0) failed = true;
            else loaded.TryAdd(args.SampleId, true);
        };
        try
        {
            using var effect = context.Assets!.OpenFd("sounds/rewind-fail-fx.mp3");
            retrySample = pool.Load(effect, 1);
        }
        catch (Exception error) { global::Android.Util.Log.Warn("PianoApp", error.Message); }
        try
        {
            foreach (var root in PianoSamples.Roots)
            {
                using var asset = context.Assets!.OpenFd($"piano/p{root:000}.wav");
                var id = pool.Load(asset, 1);
                if (id == 0) throw new IOException(Localizer.Text("Nie udało się wczytać próbki pianina."));
                sounds[root] = id;
            }
        }
        catch (Exception) { failed = true; }
    }

    public int Play(int pitch)
    {
        var sample = PianoSamples.ForPitch(pitch);
        return pool.Play(sounds[sample.Root], .32f, .32f, 1, 0, sample.Rate);
    }
    public void Volume(int stream, float envelope) => pool.SetVolume(stream, .32f*envelope, .32f*envelope);
    public void Stop(int stream) => pool.Stop(stream);
    public void Pause(int stream) => pool.Pause(stream);
    public void Resume(int stream) => pool.Resume(stream);
    public void Dispose() { Retry.Stop(); pool.Release(); pool.Dispose(); }
}
