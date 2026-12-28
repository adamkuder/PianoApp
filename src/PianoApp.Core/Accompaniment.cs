using System.Buffers.Binary;

namespace PianoApp.Core;

public static class Accompaniment
{
    public static bool ShouldPlay(PracticeSession session, double startBeat, double positionBeat)
        => session.Mode == PracticeMode.Wait
            ? session.Finished || positionBeat < session.TargetBeat - .000001
            : session.Beat >= startBeat;

    public static byte[]? CreateMidi(Score score, Hand practicedHand, int tempo, double startBeat)
    {
        if (practicedHand == Hand.Both) return null;
        var otherHand = practicedHand == Hand.Left ? Hand.Right : Hand.Left;
        startBeat = Math.Max(0, startBeat);
        var notes = score.Notes.Where(n => n.Hand == otherHand && n.Beat + n.Duration > startBeat).ToArray();
        if (notes.Length == 0) return null;
        const int resolution = 480;
        var events = new List<(int Tick, bool On, int Pitch)>();
        // MIDI note-off would silence an overlapping voice of the same pitch.
        foreach (var group in notes.GroupBy(n => n.Pitch))
        {
            var end = -1;
            foreach (var note in group.OrderBy(n => n.Beat))
            {
                var from = (int)Math.Round(Math.Max(0, note.Beat - startBeat) * resolution);
                var to = Math.Max(from + 1, (int)Math.Round((note.Beat + note.Duration - startBeat) * resolution));
                if (from < end)
                {
                    if (to > end) { events.Remove((end, false, group.Key)); events.Add((to, false, group.Key)); }
                    end = Math.Max(end, to);
                }
                else
                {
                    events.Add((from, true, group.Key));
                    events.Add((to, false, group.Key));
                    end = to;
                }
            }
        }
        using var track = new MemoryStream();
        var microseconds = 60_000_000 / Math.Clamp(tempo, 30, 240);
        track.Write([0, 255, 81, 3, (byte)(microseconds >> 16), (byte)(microseconds >> 8), (byte)microseconds]);
        track.Write([0, 192, 0]); // General MIDI Acoustic Grand Piano.
        var tick = 0;
        foreach (var e in events.OrderBy(e => e.Tick).ThenBy(e => e.On))
        {
            WriteVariable(track, e.Tick - tick);
            track.Write([(byte)(e.On ? 144 : 128), (byte)e.Pitch, (byte)(e.On ? 76 : 0)]);
            tick = e.Tick;
        }
        // Let the piano's release envelope decay after the last note-off.
        var releaseTicks = (int)Math.Ceiling(Math.Clamp(tempo, 30, 240) / 60d * .3 * resolution);
        WriteVariable(track, Math.Max(0, (int)Math.Round((score.Length - startBeat) * resolution) - tick) + releaseTicks);
        track.Write([255, 47, 0]);
        using var file = new MemoryStream();
        file.Write("MThd"u8);
        file.Write([0, 0, 0, 6, 0, 0, 0, 1, 1, 224]);
        file.Write("MTrk"u8);
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, (int)track.Length);
        file.Write(length);
        track.Position = 0;
        track.CopyTo(file);
        return file.ToArray();
    }

    private static void WriteVariable(Stream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[4];
        var index = 3;
        bytes[index] = (byte)(value & 127);
        while ((value >>= 7) > 0) bytes[--index] = (byte)((value & 127) | 128);
        stream.Write(bytes[index..]);
    }
}
