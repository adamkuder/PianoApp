namespace PianoApp.Core;

public static class BuiltInScores
{
    public const string PianoManSource = "builtin:piano-man-user-pdf-v1";
    public const string FallingInLoveSource = "builtin:falling-in-love-user-pdf-v1";

    public static string? RemovalPreference(string source) => source switch
    {
        PianoManSource => "pianoManRemoved",
        FallingInLoveSource => "fallingInLoveRemoved",
        _ when PianoLessons.Find(source)?.IsPerformance == true => "removed:" + source,
        _ => null
    };

    public static bool IsBundledPerformance(Score song) =>
        PianoLessons.Find(song.LibraryId) is { IsPerformance: true, Piece.MeasureCount: > 0 } lesson
        && ReferenceEquals(song, lesson.CreateScore());

    public static IEnumerable<Score> MissingRepertoire(IEnumerable<Score> library, Func<string, bool> wasRemoved)
    {
        var savedIds = library.Select(song => song.LibraryId).ToHashSet(StringComparer.Ordinal);
        foreach (var lesson in PianoLessons.All)
            if (lesson.IsPerformance && !savedIds.Contains(lesson.Source) && !wasRemoved(RemovalPreference(lesson.Source)!))
                yield return lesson.CreateScore();
    }

    public static Score FallingInLove()
    {
        using var input = typeof(BuiltInScores).Assembly.GetManifestResourceStream("PianoApp.Core.Scores.Cant-Help-Falling-in-Love.musicxml")
            ?? throw new InvalidOperationException(Localizer.Text("Brak partytury Can't Help Falling in Love."));
        using var output = new MemoryStream();
        input.CopyTo(output);
        return ScoreImporter.Parse(output.ToArray(), "Cant-Help-Falling-in-Love.musicxml") with
        {
            Source = FallingInLoveSource,
            Notice = "Partia fortepianu z dostarczonego PDF: 23 takty, metrum 12/8. " +
                "Prawa ręka = środkowa pięciolinia oryginału, lewa = dolna. Osobna górna partia wokalna nie jest grana przez ręce. " +
                "PDF nie podaje tempa: ustawiono ćwierćnutę = 90 BPM (60 ćwierćnut z kropką/min); tempo możesz zmienić w opcjach. " +
                "Zapis odtwarzany raz, w kolejności zapisanych taktów, bez dodatkowych powtórzeń zwrotek wynikających z tekstu."
        };
    }

    public static Score PianoMan()
    {
        using var input = typeof(BuiltInScores).Assembly.GetManifestResourceStream("PianoApp.Core.Scores.Piano-Man.musicxml")
            ?? throw new InvalidOperationException(Localizer.Text("Brak wbudowanej partytury Piano Man."));
        using var output = new MemoryStream();
        input.CopyTo(output);
        var imported = ScoreImporter.Parse(output.ToArray(), "Piano-Man.musicxml");
        // Measure 83 engraves E4 twice in overlapping voices; the physical key is pressed once.
        var notes = imported.Notes.GroupBy(n => (n.Beat, n.Pitch, n.Hand))
            .Select(group => group.OrderByDescending(n => n.Duration).First())
            .OrderBy(n => n.Beat).ThenBy(n => n.Pitch).ToList();
        return imported with
        {
            Notes = notes,
            Source = PianoManSource,
            Notice = "Opracowanie z dostarczonego PDF SheetMusicGo: 90 taktów, metrum 3/4, tempo 152. " +
                "Prawa ręka = górna pięciolinia, lewa = dolna, również po zmianie klucza. " +
                "Zachowane długości i wiązania nut. Pedał, dynamika, końcowe ritardando i fermata nie są odtwarzane."
        };
    }
}
