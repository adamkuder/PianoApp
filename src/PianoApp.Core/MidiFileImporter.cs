using System.Buffers.Binary;
using System.Text;

namespace PianoApp.Core;

public static class MidiFileImporter
{
    public static Score Parse(byte[] data, string title)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        int U16() => BinaryPrimitives.ReadUInt16BigEndian(reader.ReadBytes(2));
        int U32() => checked((int)BinaryPrimitives.ReadUInt32BigEndian(reader.ReadBytes(4)));
        string Tag() => Encoding.ASCII.GetString(reader.ReadBytes(4));
        int Variable()
        {
            var value = 0;
            for (var i = 0; i < 4; i++) { var b = reader.ReadByte(); value = (value << 7) | (b & 127); if (b < 128) return value; }
            throw new FormatException(Localizer.Text("Błędna długość zdarzenia MIDI."));
        }
        if (Tag() != "MThd" || U32() != 6) throw new FormatException(Localizer.Text("Błędny nagłówek MIDI."));
        var format = U16(); var tracks = U16(); var division = U16();
        if (format > 1 || division == 0 || (division & 0x8000) != 0) throw new FormatException(Localizer.Text("Obsługiwane MIDI typu 0/1 z czasem PPQ."));
        var notes = new List<Note>();
        var tempo = 80;
        var hasTempo = false;
        for (var track = 0; track < tracks; track++)
        {
            var trackName = $"Ścieżka {track + 1}";
            var firstNote = notes.Count;
            if (Tag() != "MTrk") throw new FormatException(Localizer.Text("Brak ścieżki MIDI."));
            var size = U32(); var end = reader.BaseStream.Position + size;
            if (end > data.Length) throw new FormatException(Localizer.Text("Ucięta ścieżka MIDI."));
            long tick = 0;
            var running = 0;
            var active = new Dictionary<(int channel, int pitch), Queue<long>>();
            while (reader.BaseStream.Position < end)
            {
                tick += Variable();
                var status = (int)reader.ReadByte();
                if (status < 128)
                {
                    if (running == 0) throw new FormatException(Localizer.Text("Brak statusu MIDI."));
                    reader.BaseStream.Position--; status = running;
                }
                if (status == 255)
                {
                    running = 0;
                    var type = reader.ReadByte(); var length = Variable();
                    if (length > end - reader.BaseStream.Position) throw new FormatException(Localizer.Text("Błędne metadane MIDI."));
                    var bytes = reader.ReadBytes(length);
                    if (type == 3) trackName = Encoding.UTF8.GetString(bytes);
                    if (type == 0x51 && length == 3 && !hasTempo)
                    {
                        var micros = bytes[0] << 16 | bytes[1] << 8 | bytes[2];
                        if (micros > 0) { tempo = Math.Clamp(60000000 / micros, 30, 240); hasTempo = true; }
                    }
                    continue;
                }
                if (status is 0xf0 or 0xf7) { running = 0; var length = Variable(); reader.BaseStream.Position += length; continue; }
                if (status >= 0xf0) throw new FormatException(Localizer.Text("Nieobsługiwane zdarzenie systemowe MIDI."));
                running = status;
                var kind = status & 240; var channel = status & 15;
                var pitch = reader.ReadByte();
                var velocity = kind is 0xc0 or 0xd0 ? 0 : reader.ReadByte();
                if (pitch > 127 || velocity > 127) throw new FormatException(Localizer.Text("Nieprawidłowe dane MIDI."));
                if (channel == 9) continue;
                var key = (channel, (int)pitch);
                if (kind == 0x90 && velocity > 0)
                {
                    if (!active.TryGetValue(key, out var queue)) active[key] = queue = new();
                    queue.Enqueue(tick);
                }
                else if ((kind == 0x80 || kind == 0x90 && velocity == 0) && active.TryGetValue(key, out var starts) && starts.Count > 0)
                {
                    var start = starts.Dequeue();
                    notes.Add(new Note(pitch, (double)start / division, Math.Max(1, tick - start) / (double)division,
                        pitch < 60 ? Hand.Left : Hand.Right, Track: track, Channel: channel));
                }
            }
            if (reader.BaseStream.Position != end) throw new FormatException(Localizer.Text("Zdarzenie przekracza koniec ścieżki MIDI."));
            foreach (var (key, starts) in active)
                foreach (var start in starts)
                    notes.Add(new Note(key.pitch, (double)start / division, Math.Max(1, tick - start) / (double)division,
                        key.pitch < 60 ? Hand.Left : Hand.Right, Track: track, Channel: key.channel));
            var namedHand = HandAssignment.FromLabel(trackName);
            for (var i = firstNote; i < notes.Count; i++)
                notes[i] = notes[i] with { Part = trackName, Hand = namedHand ?? notes[i].Hand };
        }
        if (notes.Count == 0) throw new FormatException(Localizer.Text("Plik MIDI nie zawiera nut (poza perkusją)."));
        return new Score(title, notes.OrderBy(n => n.Beat).ToList(), "MIDI", "Ręce według nazw ścieżek LH/RH lub Left/Right; bez nazw przybliżony próg C4. Ścieżki i kanały można przypisać ręcznie w Opcje → Podział rąk. Używane pierwsze tempo; zmiany tempa i pedał nie są oceniane.", tempo);
    }
}
