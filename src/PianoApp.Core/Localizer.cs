using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PianoApp.Core;

public static class Localizer
{
    private static readonly string[] Languages = ["en", "es", "fr", "de", "ja"];
    private static readonly Lazy<Catalog> Translations = new(LoadCatalog);
    private static int languageIndex = -1;
    private const string SkippedMarkers = " Pominięte znaki ?: {0}. Nie mają przypisanej wysokości w obsługiwanym mapowaniu; pozostałe nuty akordów zostały zachowane.";

    public static void SetLanguage(string? locale)
    {
        var language = locale?.Split('-', '_')[0].ToLowerInvariant();
        languageIndex = language == "pl" ? -1 : Math.Max(0, Array.IndexOf(Languages, language));
    }

    public static string Text(string value)
    {
        var index = languageIndex;
        if (index < 0 || !Translations.Value.Messages.TryGetValue(value, out var variants))
            return value;
        return variants[index];
    }

    public static string Format(string template, params object?[] values)
        => string.Format(CultureInfo.CurrentCulture, Text(template), values);

    public static string PieceTitle(Score score)
    {
        if (score.LibraryId == Score.DemoId) return Text("Pierwsze kroki");
        var lesson = PianoLessons.Find(score.Source);
        if (lesson == null) return score.Title;
        return lesson.IsPerformance ? Text(lesson.Piece!.Title) : LessonTitle(lesson);
    }

    public static string RepertoireStep(PianoLesson lesson) => lesson.Fragment is { } range
        ? Format("Takty {0}–{1}", range.First, range.Last)
        : lesson.Piece is { MeasureCount: > 0 } ? Text("Cały utwór") : Text(RepertoirePiece.Step(lesson.SuggestedHand));

    public static string LessonTitle(PianoLesson lesson)
    {
        if (lesson.Piece is { } piece)
            return $"{Text(piece.Title)} · {RepertoireStep(lesson)}";
        if (lesson.Source.StartsWith("lesson:course:inversions-", StringComparison.Ordinal))
            return Format("Przewroty {0}", ChordSymbols(lesson.Source["lesson:course:inversions-".Length..]));
        var chord = FindChordLesson(lesson);
        if (chord?.Chords.Length == 1)
            return Format("Akord {0} • {1}", ChordSymbols(chord.Chords[0].Symbol), Text(chord.Chords[0].Name));
        return chord == null ? Text(lesson.Title) : ChordSymbols(lesson.Title);
    }

    public static string LessonInstructions(PianoLesson lesson)
    {
        var chord = FindChordLesson(lesson);
        if (chord == null) return Text(lesson.Instructions);
        var description = chord.Chords.Length == 1
            ? ChordSymbols(chord.Chords[0].Spelling) + Text(" • 4 powtórzenia")
            : Text("Zmiany akordów • 2 obiegi");
        return description + Text(". Naciśnij wszystkie dźwięki akordu razem, przytrzymaj i zwolnij przed powtórzeniem.");
    }

    private static ChordLesson? FindChordLesson(PianoLesson lesson)
        => lesson.Source.StartsWith("lesson:chords:", StringComparison.Ordinal)
            ? ChordLessons.All.FirstOrDefault(chord => lesson.Source == "lesson:chords:" + chord.Id)
            : null;

    private static bool UsesH => languageIndex is -1 or 3;
    private static string ChordSymbols(string value) => UsesH ? value : value.Replace('H', 'B');
    public static string NoteName(int pitch) => ChordSymbols(Score.Name(pitch));

    public static string ChordHint(string value)
    {
        var parts = value.Split(" • ", 2, StringSplitOptions.None);
        return parts.Length == 2 ? ChordSymbols(parts[0]) + " • " + Text(parts[1]) : ChordSymbols(value);
    }

    public static string Notice(string value)
    {
        if (languageIndex < 0) return value;
        var translated = value;
        foreach (var fragment in Translations.Value.NoticeFragments)
            translated = translated.Replace(fragment, Text(fragment), StringComparison.Ordinal);
        var markerPattern = Regex.Escape(SkippedMarkers).Replace(Regex.Escape("{0}"), @"(\d+)");
        return Regex.Replace(translated, markerPattern, match => Format(SkippedMarkers, match.Groups[1].Value));
    }

    private static Catalog LoadCatalog()
    {
        using var stream = typeof(Localizer).Assembly.GetManifestResourceStream("PianoApp.Core.Localization.messages.json")
            ?? throw new InvalidOperationException("Missing localization catalog.");
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        var messages = root.GetProperty("Messages").EnumerateObject().ToDictionary(
            item => item.Name,
            item => item.Value.EnumerateArray().Select(variant => variant.GetString()!).ToArray(),
            StringComparer.Ordinal);
        var noticeFragments = root.GetProperty("NoticeFragments").EnumerateArray()
            .Select(item => item.GetString()!).ToArray();
        return new Catalog(messages, noticeFragments);
    }

    private sealed record Catalog(Dictionary<string, string[]> Messages, string[] NoticeFragments);
}
