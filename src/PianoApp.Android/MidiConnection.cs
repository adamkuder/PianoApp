using Android.Content;
using Android.Media.Midi;
using Android.OS;
using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed class MidiConnection : Java.Lang.Object
{
    private readonly MidiManager? manager;
    private readonly Handler handler = new(Looper.MainLooper!);
    private readonly DeviceChanges changes;
    private readonly Action<string> status;
    private readonly Action disconnected;
    private readonly Receiver receiver;
    private MidiDevice? device;
    private MidiOutputPort? port;
    private bool stopped;
    private int generation;
    private int openingId = -1;
    public bool Connected => port != null;

    public MidiConnection(Context context, Action<int, bool> note, Action<string> status, Action disconnected)
    {
        this.status = status;
        this.disconnected = disconnected;
        manager = context.GetSystemService(Context.MidiService) as MidiManager;
        receiver = new Receiver(new MidiDecoder((pitch, on) => handler.Post(() => note(pitch, on)), () => handler.Post(disconnected)));
        changes = new DeviceChanges(this);
        if (manager == null) { status(Localizer.Text("MIDI niedostępne na tym urządzeniu")); return; }
        manager.RegisterDeviceCallback(changes, handler);
        Refresh();
    }

    public void Refresh()
    {
        if (stopped || manager == null || Connected || openingId >= 0) return;
        var info = manager.GetDevices()?.FirstOrDefault(d => d.OutputPortCount > 0);
        if (info == null) { status(Localizer.Text("Podłącz pianino • USB MIDI / OTG")); return; }
        openingId = info.Id;
        var attempt = ++generation;
        status(Localizer.Text("Łączenie z pianinem…"));
        manager.OpenDevice(info, new OpenListener(opened =>
        {
            if (stopped || attempt != generation) { opened?.Close(); return; }
            openingId = -1;
            if (opened == null) { status(Localizer.Text("Nie można otworzyć MIDI. Podłącz ponownie.")); return; }
            try
            {
                device = opened;
                port = opened.OpenOutputPort(0);
                if (port == null) { CloseDevice(); status(Localizer.Text("Port MIDI zajęty. Zamknij inne aplikacje muzyczne.")); return; }
                port.Connect(receiver);
                status("MIDI • " + (info.Properties?.GetString(MidiDeviceInfo.PropertyName) ?? Localizer.Text("Pianino połączone")));
            }
            catch (Exception) { CloseDevice(); status(Localizer.Text("Błąd połączenia MIDI. Podłącz ponownie.")); }
        }), handler);
    }

    private void Removed(MidiDeviceInfo info)
    {
        if (device?.Info?.Id != info.Id && openingId != info.Id) return;
        generation++; openingId = -1;
        CloseDevice(); disconnected(); Refresh();
    }

    private void CloseDevice()
    {
        try { port?.Close(); } catch (Java.IO.IOException) { }
        try { device?.Close(); } catch (Java.IO.IOException) { }
        port = null; device = null;
    }

    public void Stop()
    {
        stopped = true; generation++;
        manager?.UnregisterDeviceCallback(changes);
        CloseDevice();
        handler.RemoveCallbacksAndMessages(null);
        receiver.Dispose(); changes.Dispose(); handler.Dispose();
    }

    private sealed class Receiver(MidiDecoder decoder) : MidiReceiver
    {
        public override void OnSend(byte[]? msg, int offset, int count, long timestamp)
        { if (msg != null) decoder.Feed(msg.AsSpan(offset, count)); }
    }
    private sealed class OpenListener(Action<MidiDevice?> opened) : Java.Lang.Object, MidiManager.IOnDeviceOpenedListener
    { public void OnDeviceOpened(MidiDevice? device) => opened(device); }
    private sealed class DeviceChanges(MidiConnection owner) : MidiManager.DeviceCallback
    {
        public override void OnDeviceAdded(MidiDeviceInfo? device) => owner.Refresh();
        public override void OnDeviceRemoved(MidiDeviceInfo? device) { if (device != null) owner.Removed(device); }
    }
}
