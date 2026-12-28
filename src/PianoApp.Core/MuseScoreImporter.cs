using System.Globalization;
using System.Xml.Linq;

namespace PianoApp.Core;

public static class MuseScoreImporter
{
    public static Score Parse(XDocument document, string name)
    {
        var version = (string?)document.Root?.Attribute("version") ?? "";
        var version114 = version == "1.14";
        var version206 = version == "2.06";
        if (!version114 && !version206 && !version.StartsWith("3.") && !version.StartsWith("4."))
            throw new FormatException(Localizer.Text("Obsługiwane są formaty MuseScore 1.14, 2.06, 3.x i 4.x. Inny zapis wyeksportuj do MusicXML."));
        var score = (version114 ? document.Root : document.Root?.Element("Score"))
            ?? throw new FormatException(Localizer.Text("Brak partytury MuseScore."));
        if (version114 || version206)
        {
            score = new XElement(score);
            LegacyMuseScore.Normalize(score, version114);
        }
        var parts = score.Elements("Part").ToArray();
        var pianoParts = parts.Where(p => ((string?)p.Element("Instrument")?.Attribute("id") ?? "").Contains("piano", StringComparison.OrdinalIgnoreCase)
            || (p.Element("Instrument")?.Element("instrumentId")?.Value ?? "").Contains("piano", StringComparison.OrdinalIgnoreCase)
            || (p.Element("trackName")?.Value ?? "").Contains("piano", StringComparison.OrdinalIgnoreCase)
            || (p.Element("trackName")?.Value ?? "").Contains("fortepian", StringComparison.OrdinalIgnoreCase)).ToArray();
        var selectedParts = pianoParts.Length > 0 ? pianoParts : parts;
        var allStaves = score.Elements("Staff").ToArray();
        var staves = allStaves.Where(s => selectedParts.Length == 0 || selectedParts.Any(p => p.Elements("Staff")
            .Any(d => (string?)d.Attribute("id") == (string?)s.Attribute("id")))).ToArray();
        var measures = staves.Select(s => s.Elements("Measure").Where(m => m.Element("multiMeasureRest") == null).ToArray()).ToArray();
        var count = measures.Select(m => m.Length).DefaultIfEmpty(0).Max();
        var starts = new List<double>();
        var lengths = new List<double>();
        var meters = new List<(int Beats,int BeatType)>();
        var writtenRests = new List<WrittenRest>();
        var writtenMeasures = new List<WrittenMeasure>();
        int beats = 4, beatType = 4;
        double time = 0, meter = 4;
        for (var m = 0; m < count; m++)
        {
            var current = measures.Where(ms => m < ms.Length).Select(ms => ms[m]).ToArray();
            var signature = current.SelectMany(e => e.Elements("voice").SelectMany(v => v.Elements("TimeSig"))).FirstOrDefault();
            if (signature != null)
            {
                beats = (int)Positive(signature.Element("sigN"),4);
                beatType = (int)Positive(signature.Element("sigD"),4);
                meter = beats*4d/beatType;
            }
            meters.Add((beats,beatType));
            var explicitLength = current.Select(e => (string?)e.Attribute("len")).FirstOrDefault(s => s != null);
            var length = explicitLength == null ? meter : Fraction(explicitLength) * 4;
            if (length <= 0) throw new FormatException(Localizer.Text("Nieprawidłowa długość taktu MuseScore."));
            starts.Add(time); lengths.Add(length); time += length;
        }
        var raw = new List<RawNote>();
        var tempos = new List<(double Beat, double Bpm)>();
        for (var s = 0; s < staves.Length; s++)
        {
            var staff = staves[s];
            var id = (string?)staff.Attribute("id") ?? (s + 1).ToString();
            var part = selectedParts.FirstOrDefault(p => p.Elements("Staff").Any(d => (string?)d.Attribute("id") == id));
            var definitions = part?.Elements("Staff").ToArray() ?? [];
            var localStaff = Array.FindIndex(definitions, d => (string?)d.Attribute("id") == id) + 1;
            var partName = part?.Element("trackName")?.Value ?? "MuseScore";
            var clef = definitions.FirstOrDefault(d => (string?)d.Attribute("id") == id)?.Element("defaultClef")?.Value
                ?? staff.Descendants("Clef").FirstOrDefault()?.Element("concertClefType")?.Value ?? "G";
            var hand = definitions.Length > 1 ? (localStaff == 1 ? Hand.Right : Hand.Left)
                : HandAssignment.FromLabel(partName) ?? (clef.StartsWith("F") ? Hand.Left : Hand.Right);
            var globalStaff = Array.IndexOf(allStaves, staff);
            var partLabel = $"P{Array.IndexOf(parts, part!)+1}: {partName}";
            var fifths = 0;
            for (var m = 0; m < measures[s].Length; m++)
            {
                var measure = measures[s][m];
                var voices = measure.Elements("voice").ToArray();
                var keySignature = voices.SelectMany(v => v.Elements("KeySig")).FirstOrDefault();
                if (keySignature != null) fifths = Math.Clamp((int)Number(keySignature.Element("concertKey")?.Value
                    ?? keySignature.Element("accidental")?.Value ?? "0"),-7,7);
                writtenMeasures.Add(new(starts[m],lengths[m],m+1,meters[m].Beats,meters[m].BeatType,fifths,partLabel,Math.Max(1,localStaff)));
                if (voices.Length == 0 && measure.Elements("Chord").Any())
                    throw new FormatException(Localizer.Text("Starszy układ głosów MuseScore wymaga eksportu do MusicXML."));
                for (var v = 0; v < voices.Length; v++)
                {
                    double cursor = 0;
                    var tuplets = new Stack<double>();
                    foreach (var element in voices[v].Elements())
                    {
                        var tag = element.Name.LocalName;
                        if (tag == "Tuplet") { tuplets.Push(Positive(element.Element("normalNotes"), 2) / Positive(element.Element("actualNotes"), 3)); continue; }
                        if (tag == "endTuplet")
                        {
                            if (!tuplets.TryPop(out _)) throw new FormatException(Localizer.Text("Nieprawidłowa grupa rytmiczna MuseScore."));
                            continue;
                        }
                        if (tag == "location") { cursor += Fraction(element.Element("fractions")?.Value ?? "0/1") * 4; continue; }
                        if (version206 && tag == "move") { cursor = Fraction(element.Value) * 4; continue; }
                        if (tag == "tick") { cursor = Number(element.Value) / Positive(score.Element("Division"), 480) - starts[m]; continue; }
                        if (tag == "Tempo") { tempos.Add((starts[m] + cursor, Positive(element.Element("tempo"), 80d/60)*60)); continue; }
                        if (tag == "RepeatMeasure" || tag == "MeasureRepeat")
                            throw new FormatException(Localizer.Text("Skróty powtórzeń taktów wymagają eksportu do MusicXML z rozwiniętymi powtórzeniami."));
                        if (tag != "Chord" && tag != "Rest") continue;
                        if (element.Elements().Any(e => e.Name.LocalName is "acciaccatura" or "appoggiatura" || e.Name.LocalName.StartsWith("grace"))) continue;
                        var duration = Duration(element, lengths[m]) * tuplets.Aggregate(1d, (a,b) => a*b);
                        if (cursor < -.00001 || cursor + duration > lengths[m] + .00001)
                            throw new FormatException(Localizer.Format("Niezgodny rytm w takcie {0}. Wyeksportuj ten plik do MusicXML.", m+1));
                        var voiceIndex = v;
                        if (version206 && element.Element("track") is { } track)
                            voiceIndex = (int)Number(track.Value) % 4;
                        if (tag == "Rest") writtenRests.Add(new(starts[m]+cursor,duration,hand,partLabel,Math.Max(1,localStaff),
                            (voiceIndex+1).ToString(),element.Element("durationType")?.Value == "measure",
                            ScoreNotation.DisplayDuration(element.Element("durationType")?.Value,(int)Number(element.Element("dots")?.Value ?? "0"),duration)));
                        foreach (var n in element.Elements("Note"))
                        {
                            var pitch = Number(n.Element("pitch")?.Value ?? "-1");
                            if (pitch < 0 || pitch > 127 || pitch != Math.Truncate(pitch)) throw new FormatException(Localizer.Text("Nuta poza zakresem MIDI."));
                            raw.Add(new(new((int)pitch, starts[m]+cursor, duration, hand,
                                partLabel, Math.Max(1,localStaff), (voiceIndex+1).ToString()),
                                globalStaff, voiceIndex, m, cursor, n));
                        }
                        cursor += duration;
                    }
                    if (tuplets.Count != 0) throw new FormatException(Localizer.Text("Niezamknięta grupa rytmiczna MuseScore."));
                }
            }
        }
        if (raw.Count == 0) throw new FormatException(Localizer.Text("Partytura MuseScore nie zawiera nut."));
        var notes = new List<Note>();
        var origins = new Dictionary<(int Staff, int Voice, int Pitch, long Beat), int>();
        var legacyTies = new Dictionary<(int Staff, int Voice, int Pitch), (int Index, double End)>();
        var identifiedTies = new Dictionary<string, int>();
        foreach (var item in raw.OrderBy(n => n.Note.Beat))
        {
            var previous = item.Xml.Elements("Spanner").FirstOrDefault(e => (string?)e.Attribute("type") == "Tie" && e.Element("prev") != null)
                ?.Element("prev")?.Element("location");
            var index = notes.Count;
            var incomingTieId = version206 ? item.Xml.Elements("endSpanner")
                .Select(e => (string?)e.Attribute("id"))
                .FirstOrDefault(id => id != null && identifiedTies.ContainsKey(id)) : null;
            if (previous != null)
            {
                var prevMeasure = item.Measure + (int)Number(previous.Element("measures")?.Value ?? "0");
                if (prevMeasure < 0 || prevMeasure >= starts.Count) throw new FormatException(Localizer.Text("Nieprawidłowa ligatura MuseScore."));
                var beat = starts[prevMeasure] + item.Offset + Fraction(previous.Element("fractions")?.Value ?? "0/1")*4;
                var key = (item.Staff + (int)Number(previous.Element("staves")?.Value ?? "0"),
                    item.Voice + (int)Number(previous.Element("voices")?.Value ?? "0"), item.Note.Pitch, BeatKey(beat));
                if (!origins.TryGetValue(key, out index)) throw new FormatException(Localizer.Text("Nie można odczytać ligatury MuseScore. Wyeksportuj plik do MusicXML."));
                notes[index] = notes[index] with { Duration = item.Note.Beat + item.Note.Duration - notes[index].Beat };
            }
            else if (version114 && legacyTies.Remove((item.Staff,item.Voice,item.Note.Pitch),out var tie))
            {
                if (Math.Abs(tie.End-item.Note.Beat) > .00001)
                    throw new FormatException(Localizer.Text("Nieciągła ligatura w starszym pliku MuseScore."));
                index = tie.Index;
                notes[index] = notes[index] with { Duration = item.Note.Beat+item.Note.Duration-notes[index].Beat };
                item.Xml.SetAttributeValue("legacyTieStop",true);
            }
            else if (incomingTieId != null)
            {
                index = identifiedTies[incomingTieId];
                identifiedTies.Remove(incomingTieId);
                var start = notes[index];
                if (start.Pitch != item.Note.Pitch || item.Note.Beat <= start.Beat)
                    throw new FormatException(Localizer.Text("Nieprawidłowa ligatura MuseScore 2.06."));
                notes[index] = start with { Duration = item.Note.Beat + item.Note.Duration - start.Beat };
                item.Xml.SetAttributeValue("legacyTieStop", true);
            }
            else notes.Add(item.Note);
            if (version114 && item.Xml.Element("Tie") != null)
                legacyTies[(item.Staff,item.Voice,item.Note.Pitch)] = (index,item.Note.Beat+item.Note.Duration);
            if (version206 && item.Xml.Element("Tie")?.Attribute("id") is { } outgoingTieId
                && !identifiedTies.TryAdd(outgoingTieId.Value, index))
                throw new FormatException(Localizer.Text("Powtórzony identyfikator ligatury MuseScore 2.06."));
            origins[(item.Staff,item.Voice,item.Note.Pitch,BeatKey(item.Note.Beat))] = index;
        }
        if (legacyTies.Count > 0) throw new FormatException(Localizer.Text("Niezakończona ligatura w starszym pliku MuseScore."));
        var title = score.Elements("metaTag").FirstOrDefault(e => (string?)e.Attribute("name") == "workTitle")?.Value;
        if (string.IsNullOrWhiteSpace(title)) title = staves.SelectMany(s => s.Elements("VBox").Elements("Text"))
            .FirstOrDefault(t => string.Equals(t.Element("style")?.Value, "title", StringComparison.OrdinalIgnoreCase))?.Element("text")?.Value;
        if (string.IsNullOrWhiteSpace(title)) title = Path.GetFileNameWithoutExtension(name);
        var tempo = (int)Math.Round(tempos.OrderBy(t => t.Beat).Select(t => t.Bpm).DefaultIfEmpty(80).First());
        return new(title, notes, name,
            "MuseScore: ręce według pięciolinii partii (górna prawa, dolna lewa), niezależnie od wysokości nut. "
            + (pianoParts.Length > 0 ? "Wczytano partie fortepianu; pozostałe instrumenty pominięto. " : "Nie rozpoznano partii fortepianu; wczytano wszystkie partie. ")
            + "Stałe pierwsze tempo. Repetycje i ozdobniki nie są rozwijane; dynamika i pedał nie są odtwarzane. Podział można poprawić w opcjach.",
            Math.Clamp(tempo,30,240), starts, time, new(raw.Select(item =>
            {
                var tpc = item.Xml.Element("tpc") ?? item.Xml.Element("tpc1");
                var spelling = tpc == null ? ScoreNotation.FromMidi(item.Note.Pitch)
                    : ScoreNotation.FromTpc(item.Note.Pitch,(int)Number(tpc.Value));
                var spanners = item.Xml.Elements("Spanner").Where(e => (string?)e.Attribute("type") == "Tie");
                var chord = item.Xml.Parent!;
                return new WrittenNote(item.Note,spelling.DiatonicPitch,spelling.Alter,
                    spanners.Any(e => e.Element("next") != null) || ((version114 || version206) && item.Xml.Element("Tie") != null),
                    spanners.Any(e => e.Element("prev") != null) || item.Xml.Attribute("legacyTieStop") != null,
                    ScoreNotation.DisplayDuration(chord.Element("durationType")?.Value,(int)Number(chord.Element("dots")?.Value ?? "0"),item.Note.Duration));
            }).ToList(),writtenRests,writtenMeasures));
    }

    private static double Duration(XElement element, double measureLength)
    {
        if (element.Element("duration") is { } explicitDuration)
        {
            var value = Fraction(explicitDuration.Value)*4;
            if (value <= 0) throw new FormatException(Localizer.Text("Nieprawidłowa długość nuty MuseScore."));
            return value;
        }
        var type = element.Element("durationType")?.Value;
        var duration = type switch {
            "long" => 16, "breve" => 8, "whole" => 4, "half" => 2, "quarter" => 1,
            "eighth" => .5, "16th" => .25, "32nd" => .125, "64th" => .0625,
            "128th" => .03125, "256th" => .015625, "512th" => .0078125, "1024th" => .00390625,
            "measure" => measureLength, _ => throw new FormatException(Localizer.Format("Nieobsługiwana długość nuty MuseScore: {0}.", type)) };
        var dots = Number(element.Element("dots")?.Value ?? "0");
        if (dots < 0 || dots > 4 || dots != Math.Truncate(dots)) throw new FormatException(Localizer.Text("Nieprawidłowa liczba kropek nuty."));
        return duration * (2-Math.Pow(.5,dots));
    }

    private static long BeatKey(double beat) => (long)Math.Round(beat*1000000);
    private static double Positive(XElement? e, double fallback)
    {
        var value = e == null ? fallback : Number(e.Value);
        return value > 0 ? value : throw new FormatException(Localizer.Text("Nieprawidłowa wartość rytmu MuseScore."));
    }
    private static double Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
        ? value : throw new FormatException(Localizer.Text("Nieprawidłowa liczba w pliku MuseScore."));
    private static double Fraction(string text)
    {
        var pieces = text.Split('/');
        if (pieces.Length != 2 || Number(pieces[1]) <= 0) throw new FormatException(Localizer.Text("Nieprawidłowy ułamek MuseScore."));
        return Number(pieces[0])/Number(pieces[1]);
    }
    private sealed record RawNote(Note Note, int Staff, int Voice, int Measure, double Offset, XElement Xml);
}
