using System.Globalization;
using System.Xml.Linq;

namespace PianoApp.Core;

// MuseScore 1.3 and 2.06 store flat measures and reference tuplet definitions by ID.
internal static class LegacyMuseScore
{
    public static void Normalize(XElement score, bool version114)
    {
        var staves = score.Elements("Staff").ToArray();
        if (version114) Normalize114Metadata(score, staves);

        foreach (var measure in staves.SelectMany(s => s.Elements("Measure")))
        {
            if (measure.Element("multiMeasureRest") != null) continue;
            NormalizeMeasure(measure, version114);
        }
    }

    private static void Normalize114Metadata(XElement score, XElement[] staves)
    {
        var ordinal = 0;
        foreach (var part in score.Elements("Part"))
        {
            part.SetElementValue("trackName",part.Element("Instrument")?.Element("trackName")?.Value ?? "MuseScore");
            foreach (var definition in part.Elements("Staff"))
            {
                if (ordinal >= staves.Length) throw new FormatException("Brak pięciolinii MuseScore.");
                var staff = staves[ordinal++];
                definition.SetAttributeValue("id",staff.Attribute("id")?.Value ?? ordinal.ToString());
                definition.SetElementValue("defaultClef",definition.Element("cleflist")?.Element("clef")?.Attribute("idx")?.Value == "4" ? "F" : "G");
                var keys = definition.Element("keylist")?.Elements("key").ToArray() ?? [];
                var initialKey = keys.FirstOrDefault(k => (string?)k.Attribute("tick") == "0");
                foreach (var key in staff.Descendants("KeySig"))
                {
                    var tick = key.Element("tick")?.Value ?? "0";
                    var entry = keys.LastOrDefault(k => (string?)k.Attribute("tick") == tick) ?? initialKey;
                    if (entry == null) throw new FormatException("Nie można odczytać tonacji starszego pliku MuseScore.");
                    key.SetElementValue("accidental",entry.Attribute("idx")?.Value ?? "0");
                }
            }
        }
        var title = staves.SelectMany(s => s.Elements("VBox").Elements("Text"))
            .FirstOrDefault(t => t.Element("subtype")?.Value == "Title")?
            .Descendants("body").FirstOrDefault()?.Value;
        if (!string.IsNullOrWhiteSpace(title)) score.Add(new XElement("metaTag",new XAttribute("name","workTitle"),title.Trim()));
    }

    private static void NormalizeMeasure(XElement measure, bool version114)
    {
        var tuplets = measure.Elements("Tuplet").Where(t => t.Attribute("id") != null)
            .ToDictionary(t => t.Attribute("id")!.Value);
        var voices = new XElement[4];
        var elements = measure.Elements().ToArray();
        measure.RemoveNodes();
        foreach (var element in elements)
        {
            if (element.Name == "Tuplet") continue;
            // Version 2.06 uses one serialized cursor, including when a chord changes track.
            var v = version114 ? int.Parse(element.Element("voice")?.Value ?? "0", CultureInfo.InvariantCulture) : 0;
            if (v is < 0 or > 3) throw new FormatException("Nieprawidłowy głos MuseScore.");
            var target = voices[v] ??= new XElement("voice");
            if (version114 && element.Name == "TimeSig")
            {
                element.SetElementValue("sigN", Enumerable.Range(1, 4).Sum(i => (int?)element.Element("nom" + i) ?? 0));
                element.SetElementValue("sigD", element.Element("den")?.Value ?? "4");
            }
            if (element.Name == "Chord" || element.Name == "Rest")
            {
                if (element.Element("tick") is { } tick) target.Add(new XElement("tick", tick.Value));
                var chain = new Stack<XElement>();
                var id = element.Element("Tuplet")?.Value;
                var visited = new HashSet<string>();
                while (id != null)
                {
                    if (!visited.Add(id) || !tuplets.TryGetValue(id, out var tuplet))
                        throw new FormatException("Nieprawidłowe odwołanie do trioli MuseScore.");
                    chain.Push(tuplet);
                    id = tuplet.Element("Tuplet")?.Value;
                }
                foreach (var tuplet in chain)
                    target.Add(new XElement("Tuplet", tuplet.Elements("normalNotes"), tuplet.Elements("actualNotes")));
                target.Add(element);
                foreach (var _ in chain) target.Add(new XElement("endTuplet"));
            }
            else target.Add(element);
        }
        // Preserve voice indices even when an intermediate voice is empty.
        for (var v = 0; v <= Array.FindLastIndex(voices, voice => voice != null); v++)
            measure.Add(voices[v] ?? new XElement("voice"));
    }
}
