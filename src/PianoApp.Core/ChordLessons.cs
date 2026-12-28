namespace PianoApp.Core;

public sealed record ChordDefinition(string Symbol, string Name, int Root, int[] Intervals, string Spelling)
{
    public IEnumerable<int> Pitches(Hand hand) => Intervals.Select(interval => Root + interval - (hand == Hand.Left ? 12 : 0));
}

public sealed record ChordLesson(string Id, string Title, string Description, ChordDefinition[] Chords, int Repeats)
{
    public Score CreateScore()
    {
        var sequence = Enumerable.Range(0, Repeats).SelectMany(_ => Chords).ToArray();
        var notes = sequence.SelectMany((chord, index) => new[] { Hand.Left, Hand.Right }.SelectMany(hand =>
            chord.Pitches(hand).Select(pitch => new Note(pitch, index * 4, 2, hand,
                Part: "Lekcja akordów", Staff: hand == Hand.Left ? 2 : 1, ChordName: $"{chord.Symbol} • {chord.Name}")))).ToList();
        return new Score(Title, notes, "lesson:chords:" + Id, Tempo: 60,
            MeasureStarts: Enumerable.Range(0, sequence.Length).Select(i => i * 4d).ToList(), TotalBeats: sequence.Length * 4);
    }
}

public static class ChordLessons
{
    public static readonly IReadOnlyList<ChordDefinition> Chords = new ChordDefinition[]
    {
        new("C", "C-dur", 60, [0,4,7], "C – E – G"),
        new("F", "F-dur", 65, [0,4,7], "F – A – C"),
        new("G", "G-dur", 67, [0,4,7], "G – H – D"),
        new("Am", "a-moll", 69, [0,3,7], "A – C – E"),
        new("Em", "e-moll", 64, [0,3,7], "E – G – H"),
        new("Dm", "d-moll", 62, [0,3,7], "D – F – A"),
        new("D", "D-dur", 62, [0,4,7], "D – F♯ – A"),
        new("A", "A-dur", 69, [0,4,7], "A – C♯ – E"),
        new("E", "E-dur", 64, [0,4,7], "E – G♯ – H"),
        new("Hm", "h-moll (ang. Bm)", 71, [0,3,7], "H – D – F♯"),
        new("G7", "G septymowy", 67, [0,4,7,10], "G – H – D – F"),
        new("C7", "C septymowy", 60, [0,4,7,10], "C – E – G – B♭"),
        new("D7", "D septymowy", 62, [0,4,7,10], "D – F♯ – A – C"),
        new("A7", "A septymowy", 69, [0,4,7,10], "A – C♯ – E – G"),
        new("E7", "E septymowy", 64, [0,4,7,10], "E – G♯ – H – D")
    };

    public static readonly IReadOnlyList<ChordLesson> All = Build();

    private static IReadOnlyList<ChordLesson> Build()
    {
        var lessons = Chords.Select(chord => new ChordLesson(chord.Symbol, $"Akord {chord.Symbol} • {chord.Name}",
            chord.Spelling + " • 4 powtórzenia", [chord], 4)).ToList();
        foreach (var symbols in new[] { new[] { "C", "G", "Am", "F" }, new[] { "Am", "F", "C", "G" }, new[] { "C", "F", "G7", "C" } })
            lessons.Add(new ChordLesson(string.Join("-", symbols), string.Join(" → ", symbols),
                "Zmiany akordów • 2 obiegi", symbols.Select(symbol => Chords.Single(c => c.Symbol == symbol)).ToArray(), 2));
        return lessons;
    }

    public static ChordLesson? Next(string source)
    {
        var index = All.ToList().FindIndex(lesson => source == "lesson:chords:" + lesson.Id);
        return index < 0 ? null : All[(index + 1) % All.Count];
    }
}
