using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace PianoApp.Core;

public static class ScoreImporter
{
    public const int MaxBytes = 8 * 1024 * 1024;
    public static Score Parse(byte[] bytes, string name)
    {
        if (bytes.Length > MaxBytes) throw new FormatException(Localizer.Text("Maksymalny rozmiar pliku to 8 MB."));
        using var stream = new MemoryStream(bytes);
        if (bytes.AsSpan().StartsWith("MThd"u8)) return MidiFileImporter.Parse(bytes, Path.GetFileNameWithoutExtension(name));
        if (bytes.AsSpan().StartsWith("%PDF"u8) || new[] { ".png", ".jpg", ".jpeg" }.Contains(Path.GetExtension(name).ToLowerInvariant()))
            throw new FormatException(Localizer.Text("PDF i zdjęcia wymagają OMR. Wyeksportuj nuty do MusicXML, np. przez Audiveris i edytor nut, a potem zaimportuj plik .musicxml lub .mxl."));
        if (bytes.AsSpan().StartsWith("PK"u8))
        {
            using var zip = new ZipArchive(stream);
            var container = zip.GetEntry("META-INF/container.xml");
            ZipArchiveEntry? entry;
            if (container != null)
            {
                using var cs = container.Open();
                var roots = ReadXml(cs).Descendants().Where(e => e.Name.LocalName == "rootfile").ToArray();
                var root = roots.FirstOrDefault(e => ((string?)e.Attribute("full-path"))?.EndsWith(".mscx", StringComparison.OrdinalIgnoreCase) == true)
                    ?? roots.FirstOrDefault();
                var path = (string?)root?.Attribute("full-path") ?? throw new FormatException(Localizer.Text("Brak partytury w archiwum."));
                entry = zip.GetEntry(path) ?? throw new FormatException(Localizer.Text("Brak pliku partytury."));
            }
            else
            {
                var candidates = zip.Entries.Where(e => e.FullName.EndsWith(".mscx", StringComparison.OrdinalIgnoreCase)
                    && !e.FullName.StartsWith("excerpts/", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (candidates.Length != 1) throw new FormatException(Localizer.Text("Nie można jednoznacznie wskazać partytury w archiwum MSCZ/MXL."));
                entry = candidates[0];
            }
            if (entry.Length > MaxBytes) throw new FormatException(Localizer.Text("Partytura po rozpakowaniu przekracza 8 MB."));
            using var xml = entry.Open();
            return ParseXml(ReadXml(xml), name);
        }
        if (Path.GetExtension(name).Equals(".txt", StringComparison.OrdinalIgnoreCase))
            return VirtualPianoImporter.Parse(System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), Path.GetFileNameWithoutExtension(name));
        return ParseXml(ReadXml(stream), name);
    }

    private static XDocument ReadXml(Stream stream)
    {
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = MaxBytes });
        return XDocument.Load(reader);
    }

    private static Score ParseXml(XDocument document, string name)
    {
        foreach (var element in document.Descendants()) element.Name = element.Name.LocalName;
        if (document.Root?.Name == "museScore") return MuseScoreImporter.Parse(document, name);
        if (document.Root?.Name != "score-partwise") throw new FormatException(Localizer.Text("Wymagany MusicXML (.musicxml/.mxl) lub MuseScore (.mscz/.mscx)."));
        var notes = new List<Note>();
        var written = new List<WrittenNote>();
        var rests = new List<WrittenRest>();
        var bars = new List<WrittenMeasure>();
        var title = document.Descendants("work-title").FirstOrDefault()?.Value
                    ?? document.Descendants("movement-title").FirstOrDefault()?.Value ?? Path.GetFileNameWithoutExtension(name);
        var tempoText = (string?)document.Descendants("sound").FirstOrDefault(e => e.Attribute("tempo") != null)?.Attribute("tempo");
        var tempo = int.TryParse(tempoText?.Split('.')[0], out var bpm) ? Math.Clamp(bpm, 30, 240) : 80;
        var parts = document.Root.Elements("part").ToArray();
        var measureStarts = new List<double>();
        double totalBeats = 0;
        for (var partIndex = 0; partIndex < parts.Length; partIndex++)
        {
            var partId = (string?)parts[partIndex].Attribute("id") ?? $"P{partIndex + 1}";
            var partName = document.Descendants("score-part").FirstOrDefault(p => (string?)p.Attribute("id") == partId)?.Element("part-name")?.Value ?? partId;
            var labelHand = HandAssignment.FromLabel(partName);
            var multipleStaves = parts[partIndex].Descendants("staff").Any(s => Number(s, 1) > 1)
                || parts[partIndex].Descendants("staves").Any(s => Number(s, 1) > 1);
            var initialClef = parts[partIndex].Descendants("clef").FirstOrDefault()?.Element("sign")?.Value;
            var partLabel = $"{partId}: {partName}";
            var staffCount = Math.Max(1, (int)Number(parts[partIndex].Descendants("staves").FirstOrDefault(),
                parts[partIndex].Descendants("staff").Select(s => Number(s,1)).DefaultIfEmpty(1).Max()));
            Hand ForStaff(int staff, int midi = 60) => multipleStaves ? (staff > 1 ? Hand.Left : Hand.Right)
                : labelHand ?? (initialClef == "F" ? Hand.Left : initialClef == "G" ? Hand.Right : midi < 60 ? Hand.Left : Hand.Right);
            double divisions = 1, measureStart = 0, measureLength = 4;
            int numerator = 4, denominator = 4, measureNumber = 0;
            var keys = Enumerable.Range(1,staffCount).ToDictionary(s => s, _ => 0);
            var ties = new Dictionary<(int pitch, string voice, int staff), int>();
            foreach (var measure in parts[partIndex].Elements("measure"))
            {
                measureNumber++;
                if (partIndex == 0) measureStarts.Add(measureStart);
                double cursor = 0, end = 0, chordStart = 0;
                foreach (var element in measure.Elements())
                {
                    if (element.Name == "attributes")
                    {
                        divisions = Number(element.Element("divisions"), divisions);
                        if (divisions <= 0) throw new FormatException(Localizer.Text("Nieprawidłowe divisions."));
                        var time = element.Element("time");
                        if (time != null)
                        {
                            numerator = (int)Number(time.Element("beats"),4);
                            denominator = (int)Number(time.Element("beat-type"),4);
                            measureLength = numerator*4d/denominator;
                        }
                        foreach (var keySignature in element.Elements("key"))
                        {
                            var fifths = (int)Number(keySignature.Element("fifths"));
                            var targetStaff = (int?)keySignature.Attribute("number");
                            foreach (var staffId in keys.Keys.ToArray())
                                if (targetStaff == null || targetStaff == staffId) keys[staffId] = Math.Clamp(fifths,-7,7);
                        }
                    }
                    else if (element.Name == "backup") cursor -= Number(element.Element("duration")) / divisions;
                    else if (element.Name == "forward") { cursor += Number(element.Element("duration")) / divisions; end = Math.Max(end, cursor); }
                    else if (element.Name == "note")
                    {
                        if (element.Element("grace") != null) continue;
                        var duration = Number(element.Element("duration")) / divisions;
                        var chord = element.Element("chord") != null;
                        if (!chord) chordStart = cursor;
                        var start = chord ? chordStart : cursor;
                        var writtenStaff = (int)Number(element.Element("staff"),1);
                        var voice = element.Element("voice")?.Value ?? "1";
                        var displayDuration = ScoreNotation.DisplayDuration(element.Element("type")?.Value,
                            element.Elements("dot").Count(),duration);
                        var pitch = element.Element("pitch");
                        if (pitch != null)
                        {
                            var step = pitch.Element("step")?.Value ?? "C";
                            var semitone = step switch { "C" => 0, "D" => 2, "E" => 4, "F" => 5, "G" => 7, "A" => 9, "B" => 11, _ => throw new FormatException(Localizer.Text("Nieprawidłowa wysokość nuty.")) };
                            var midi = (int)((Number(pitch.Element("octave"), 4) + 1) * 12 + semitone + Number(pitch.Element("alter")));
                            if (midi is < 0 or > 127) throw new FormatException(Localizer.Text("Nuta poza zakresem MIDI."));
                            var staff = (int)Number(element.Element("staff"), 1);
                            // A second part might be voice or another instrument, not the left hand.
                            var hand = multipleStaves ? (staff > 1 ? Hand.Left : Hand.Right)
                                : labelHand ?? (initialClef == "F" ? Hand.Left : initialClef == "G" ? Hand.Right
                                    : midi < 60 ? Hand.Left : Hand.Right);
                            var key = (midi, element.Element("voice")?.Value ?? "1", staff);
                            var stopTie = element.Elements("tie").Any(t => (string?)t.Attribute("type") == "stop");
                            written.Add(new(new(midi,measureStart+start,duration,ForStaff(staff,midi),partLabel,staff,voice),
                                (int)Number(pitch.Element("octave"),4)*7+"CDEFGAB".IndexOf(step,StringComparison.Ordinal),
                                (int)Number(pitch.Element("alter")),
                                element.Elements("tie").Concat(element.Descendants("tied")).Any(t => (string?)t.Attribute("type") == "start"),
                                stopTie || element.Descendants("tied").Any(t => (string?)t.Attribute("type") == "stop"),displayDuration));
                            if (stopTie && ties.TryGetValue(key, out var existing))
                                notes[existing] = notes[existing] with { Duration = measureStart + start + duration - notes[existing].Beat };
                            else { existing = notes.Count; notes.Add(new Note(midi, measureStart + start, Math.Max(.01, duration), hand,
                                $"{partId}: {partName}", staff, element.Element("voice")?.Value ?? "1")); }
                            if (element.Elements("tie").Any(t => (string?)t.Attribute("type") == "start")) ties[key] = existing;
                            else ties.Remove(key);
                        }
                        else if (element.Element("rest") is { } rest)
                            rests.Add(new(measureStart+start,duration,ForStaff(writtenStaff),partLabel,writtenStaff,voice,
                                (string?)rest.Attribute("measure") == "yes",displayDuration));
                        if (!chord) cursor += duration;
                        end = Math.Max(end, start + duration);
                    }
                }
                var actualLength = (string?)measure.Attribute("implicit") == "yes" ? end : Math.Max(end, measureLength);
                foreach (var staffId in keys.Keys)
                    bars.Add(new(measureStart,actualLength,measureNumber,numerator,denominator,keys[staffId],partLabel,staffId));
                measureStart += actualLength;
            }
            totalBeats = Math.Max(totalBeats, measureStart);
        }
        if (notes.Count == 0) throw new FormatException(Localizer.Text("Partytura nie zawiera nut."));
        return new Score(title, notes.OrderBy(n => n.Beat).ToList(), name,
            "Ręce: w partii wielopięcioliniowej 1 = prawa, 2 = lewa; w pojedynczej: nazwa LH/RH, początkowy klucz, na końcu próg C4. To przypisanie pomocnicze, zwłaszcza przy krzyżowaniu rąk. Korekta: Opcje → Podział rąk. Stałe tempo; repetycje i ozdobniki nie są rozwijane.", tempo, measureStarts, totalBeats, new(written,rests,bars));
    }

    private static double Number(XElement? e, double fallback = 0) => e == null ? fallback : double.Parse(e.Value, CultureInfo.InvariantCulture);
}
