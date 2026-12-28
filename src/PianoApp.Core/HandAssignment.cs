using System.Text.RegularExpressions;

namespace PianoApp.Core;

public static class HandAssignment
{
    public static Hand? FromLabel(string label)
    {
        var text = Regex.Replace(label.ToLowerInvariant(), @"[.\-_]", " ");
        if (Regex.IsMatch(text, @"\b(lh|l h|left|lewa|lewej)\b")) return Hand.Left;
        if (Regex.IsMatch(text, @"\b(rh|r h|right|prawa|prawej)\b")) return Hand.Right;
        return null;
    }

    public static string Group(Note note)
    {
        if (note.Track >= 0) return $"MIDI {note.Track + 1} / kanał {note.Channel + 1}: {note.Part}";
        if (note.Staff > 0) return $"{note.Part} / pięciolinia {note.Staff} / głos {note.Voice}";
        return "Bez informacji o partii (zapis literowy lub starszy import)";
    }

    public static string DisplayGroup(Note note)
    {
        var part = note.Part is "Lekcja" or "Lekcja akordów" ? Localizer.Text(note.Part) : note.Part;
        if (note.Track >= 0)
        {
            if (part == $"Ścieżka {note.Track + 1}") part = Localizer.Format("Ścieżka {0}", note.Track + 1);
            return Localizer.Format("MIDI {0} / kanał {1}: {2}", note.Track + 1, note.Channel + 1, part);
        }
        if (note.Staff > 0) return Localizer.Format("{0} / pięciolinia {1} / głos {2}", part, note.Staff, note.Voice);
        return Localizer.Text("Bez informacji o partii (zapis literowy lub starszy import)");
    }

    public static Score Assign(Score score, string? group, Hand hand, double fromBeat, double toBeat, int lowPitch, int highPitch)
    {
        if (hand == Hand.Both || fromBeat < 0 || toBeat <= fromBeat || lowPitch < 0 || highPitch > 127 || lowPitch > highPitch)
            throw new ArgumentException(Localizer.Text("Sprawdź zakres czasu i klawiszy."));
        var found = false;
        var notes = score.Notes.Select(note =>
        {
            if ((group == null || Group(note) == group) && note.Beat >= fromBeat - .000001 && note.Beat < toBeat
                && note.Pitch >= lowPitch && note.Pitch <= highPitch)
            {
                found = true;
                return note with { Hand = hand };
            }
            return note;
        }).ToList();
        if (!found) throw new ArgumentException(Localizer.Text("W wybranym zakresie nie ma nut."));
        var notation = score.Notation;
        if (notation != null)
            notation = notation with { Notes = notation.Notes.Select(w =>
            {
                var index = score.Notes.FindIndex(n => n.Pitch == w.Note.Pitch && n.Part == w.Note.Part && n.Staff == w.Note.Staff
                    && n.Voice == w.Note.Voice && n.Beat <= w.Note.Beat+.000001 && n.Beat+n.Duration > w.Note.Beat+.000001);
                return index >= 0 ? w with { Note = w.Note with { Hand = notes[index].Hand } } : w;
            }).ToList() };
        return score with { Notes = notes, Notation = notation, Notice = score.Notice + " Podział rąk został skorygowany ręcznie." };
    }
}
