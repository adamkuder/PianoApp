namespace PianoApp.Core;

public static class VirtualPianoImporter
{
    private const string Whites = "1234567890qwertyuiopasdfghjklzxcvbnm";
    private const string Blacks = "!@$%^*(QWETYIOPSDGHJLZCVB";
    private static readonly Dictionary<char, int> Keys = BuildKeys();
    private static Dictionary<char, int> BuildKeys()
    {
        var keys = new Dictionary<char, int>();
        var white = 0; var black = 0;
        for (var pitch = 36; pitch <= 96; pitch++)
        {
            if (pitch % 12 is 1 or 3 or 6 or 8 or 10) keys[Blacks[black++]] = pitch;
            else keys[Whites[white++]] = pitch;
        }
        return keys;
    }

    public static Score Parse(string text, string title, int split = 60)
    {
        if (text.Length > 500_000) throw new FormatException(Localizer.Text("Zapis jest zbyt długi."));
        List<Note> notes = [];
        double beat = 0;
        var fast = false;
        var unknownMarkers = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var duration = fast ? .25 : .5;
            if (char.IsWhiteSpace(c) || c is '\uFEFF' or '\u200B') continue;
            if (c == '{') { if (fast) throw new FormatException(Localizer.Text("Zagnieżdżona szybka sekwencja.")); fast = true; continue; }
            if (c == '}') { if (!fast) throw new FormatException(Localizer.Text("Niepasujący nawias }.")); fast = false; continue; }
            if (c is '-' or '|' or '‐' or '‑' or '‒' or '–' or '—' or '−') { beat += duration; continue; }
            if (c == '[')
            {
                var end = text.IndexOf(']', i + 1);
                if (end < 0) throw new FormatException(Localizer.Text("Brakuje nawiasu ] akordu."));
                var chord = text[(i + 1)..end].Where(ch => !char.IsWhiteSpace(ch) && ch is not ('\uFEFF' or '\u200B')).Distinct().ToArray();
                if (chord.Length == 0) throw new FormatException(Localizer.Text("Pusty akord."));
                foreach (var key in chord) Add(key, beat, duration);
                i = end;
            }
            else Add(c, beat, duration);
            beat += duration;
        }
        if (fast) throw new FormatException(Localizer.Text("Brakuje nawiasu }."));
        if (notes.Count == 0) throw new FormatException(Localizer.Text("Wklej zapis nutowy, np. t y u [qet], bez opisu utworu."));
        var notice = "Rytm umowny: znak = ½ uderzenia, {…} = ¼, -, – i — = pauza. Ręce rozdzielone według wysokości dźwięku.";
        if (unknownMarkers > 0)
            notice += $" Pominięte znaki ?: {unknownMarkers}. Nie mają przypisanej wysokości w obsługiwanym mapowaniu; pozostałe nuty akordów zostały zachowane.";
        return new Score(title, notes, "Virtual Piano / PlayPianoSheets", notice);
        void Add(char key, double start, double length)
        {
            if (key == '?') { unknownMarkers++; return; }
            if (!Keys.TryGetValue(key, out var pitch)) throw new FormatException(Localizer.Format("Nieznany znak zapisu: {0} (U+{1:X4})", key, (int)key));
            notes.Add(new Note(pitch, start, length, pitch < split ? Hand.Left : Hand.Right));
        }
    }
}
