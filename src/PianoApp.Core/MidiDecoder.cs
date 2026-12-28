namespace PianoApp.Core;

// Stateful MIDI 1.0 byte stream decoder: packets may split messages at any byte.
public sealed class MidiDecoder(Action<int, bool> note, Action? allNotesOff = null)
{
    private int status, count;
    private readonly int[] data = new int[2];
    private bool sysex;
    public void Feed(ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
        {
            if (value >= 0xf8) continue;
            if (value == 0xf0) { sysex = true; status = count = 0; continue; }
            if (value == 0xf7) { sysex = false; continue; }
            if (sysex) continue;
            if (value >= 0x80) { status = value < 0xf0 ? value : 0; count = 0; continue; }
            if (status == 0) continue;
            data[count++] = value;
            var kind = status & 0xf0;
            if (count < (kind is 0xc0 or 0xd0 ? 1 : 2)) continue;
            if (kind is 0x80 or 0x90) note(data[0], kind == 0x90 && data[1] > 0);
            if (kind == 0xb0 && data[0] is 120 or 123) allNotesOff?.Invoke();
            count = 0;
        }
    }
}
