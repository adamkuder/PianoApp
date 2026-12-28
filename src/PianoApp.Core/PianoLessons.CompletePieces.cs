namespace PianoApp.Core;

public sealed record LessonFragment(int First, int Last)
{
    public Score Extract(Score full) => PracticeSection.FromMeasures(full, First, Last).Extract(full);
}

public static partial class PianoLessons
{
    private static void AddCompletePieces(List<PianoLesson> lessons)
    {
        AddFolkSongs(lessons);

        // These are end positions in playing order. Include the pickup with its phrase.
        Classical("minuet-g", "Menuet G-dur", "C. Petzold", "BWV Anh. 114", 72,
            "Zaznacz pierwsze uderzenie. Posłuchaj, jak przy powtórzeniu zmienia się Twoje frazowanie.",
            [4, 8, 12, 16, 20, 24, 28, 32, 36, 40, 44, 48, 52, 56, 60, 64]);
        Classical("gymnopedie", "Gymnopédie nr 1", "E. Satie", "Gymnopédie № 1", 60,
            "Zagraj bas na raz i przenieś rękę do akordu na dwa. Melodię prowadź spokojnie ponad akordami.",
            [8, 12, 16, 21, 26, 31, 35, 39, 47, 51, 55, 60, 65, 70, 74, 78]);
        Classical("prelude-c", "Preludium C-dur", "J. S. Bach", "BWV 846", 48,
            "Najpierw odczytaj układ akordu. Połącz obie ręce w jeden równy ciąg szesnastek.",
            [4, 8, 11, 15, 19, 23, 27, 31, 35]);
        Classical("chopin-em", "Preludium e-moll", "F. Chopin", "Op. 28 № 4", 54,
            "Zagraj powoli akordy lewej ręki. Zwróć uwagę, który głos przesuwa się o półton.",
            [5, 9, 13, 17, 21, 26]);
        Classical("elise-full", "Dla Elizy", "L. van Beethoven", "WoO 59", 52,
            "Ćwicz zmianę pozycji po ostatniej nucie każdej grupy. Repetycje i oba zakończenia są rozpisane.",
            [5, 9, 14, 18, 22, 26, 32, 36, 40, 45, 50, 54, 57, 62, 66, 70, 74, 78, 82, 86, 90,
             94, 98, 102, 106, 110, 114, 118, 122, 127]);
        Classical("moonlight", "Sonata księżycowa • część I", "L. van Beethoven", "Op. 27 № 2 · I", 58,
            "Utrzymaj równy ruch triol. Zagraj górny głos wyraźniej i przygotuj skoki basu.",
            [5, 9, 13, 17, 22, 27, 32, 37, 42, 46, 50, 55, 60, 64, 69]);
        Classical("chopin-nocturne", "Nokturn Es-dur", "F. Chopin", "Op. 9 № 2", 54,
            "Najpierw zagraj bas i akordy lewej ręki. Dodaj melodię, dzieląc długie przebiegi na małe grupy.",
            [5, 9, 13, 17, 21, 25, 29, 32, 36, 38]);
        Classical("prelude-cm", "Preludium c-moll", "J. S. Bach", "BWV 847", 56,
            "Graj obie partie szesnastek równocześnie. Przed zmianą figury przygotuj nowy układ dłoni.",
            [4, 8, 12, 16, 20, 24, 27, 30, 33, 35, 38]);

        void Classical(string id, string title, string composer, string opus, int tempo, string hint, int[] ends)
        {
            var file = id switch
            {
                "minuet-g" => "Bach_Minuet_in_G_Major_BWV_Anh._114.mxl",
                "elise-full" => "Fur_Elise.mxl",
                "gymnopedie" => "Gymnopdie_No._1__Satie.mxl",
                "prelude-c" => "Prelude_I_in_C_major_BWV_846_-_Well_Tempered_Clavier_First_Book.mxl",
                "prelude-cm" => "Prelude_No._2_BWV_847_in_C_Minor.mxl",
                "chopin-em" => "Prlude_No._4_in_E_Minor_Op._28_-_Frdric_Chopin.mxl",
                "moonlight" => "Sonate_No._14_Moonlight_1st_Movement.mxl",
                "chopin-nocturne" => "Chopin_-_Nocturne_Op_9_No_2_E_Flat_Major.mxl",
                _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
            var piece = new RepertoirePiece(id, title, composer, $"MuseTrainer · {opus}",
                "https://musetrainer.github.io/library/scores/" + file, ends[^1]);
            AddSequence(lessons, piece, tempo, hint, ends, () => ReadPianoScore(id));
        }
    }

    private static void AddSequence(List<PianoLesson> lessons, RepertoirePiece piece, int tempo,
        string hint, int[] ends, Func<Score> build)
    {
        const string finish = "Połącz przećwiczone fragmenty. Zagraj cały utwór od początku do końca obiema rękami.";
        var prefix = $"lesson:repertoire:{piece.Id}:";
        var source = prefix + "play";
        var full = new Lazy<Score>(() =>
        {
            var score = build();
            if (score.MeasureStarts?.Count != piece.MeasureCount) throw new InvalidDataException(piece.Id);
            return score with { Title = piece.Title, Source = source, LibraryId = source, Tempo = tempo, Notice = finish };
        });
        var first = 1;
        foreach (var last in ends)
        {
            var part = new LessonFragment(first, last);
            var id = $"{prefix}bars-{first}-{last}";
            var title = $"{piece.Title} · Takty {first}–{last}";
            var slow = Math.Max(30, tempo - 10);
            lessons.Add(new(id, RepertoireGroup, title, hint, PracticeMode.Wait, Hand.Both,
                () => part.Extract(full.Value) with { Title = title, Source = id, LibraryId = id, Tempo = slow, Notice = hint },
                NoteDisplay.Staff, Tempo: slow, Piece: piece, Fragment: part));
            first = last + 1;
        }
        lessons.Add(new(source, RepertoireGroup, $"{piece.Title} · Cały utwór", finish, PracticeMode.Wait, Hand.Both,
            () => full.Value, NoteDisplay.Staff, Tempo: tempo, Piece: piece));
    }

    private static Score ReadPianoScore(string id)
    {
        using var stream = typeof(PianoLessons).Assembly.GetManifestResourceStream($"Repertoire.{id}.mxl")
            ?? throw new InvalidDataException(id);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var raw = ScoreImporter.Parse(bytes.ToArray(), id + ".mxl");
        var notation = raw.Notation!;

        // These editions keep voice numbers when a hand crosses onto the other staff.
        static Hand VoiceHand(string voice) => voice is "1" or "2" or "3" or "4" ? Hand.Right : Hand.Left;
        Note Assign(Note n)
        {
            var hand = VoiceHand(n.Voice);
            if (id == "chopin-nocturne" && n.Pitch == 68 && Math.Abs(n.Beat - 176) < .00001)
                hand = Hand.Right; // One shared A-flat in two voices.
            return n with { Hand = hand };
        }

        // Two voices can ask for the same key. Keep both written heads but only one MIDI attack.
        var notes = raw.Notes.Select(Assign).GroupBy(n => (Math.Round(n.Beat, 6), n.Pitch))
            .Select(g => g.MaxBy(n => n.Duration)!).ToList();
        return raw with
        {
            Notes = notes,
            Notation = notation with
            {
                Notes = notation.Notes.Select(w => w with { Note = Assign(w.Note) }).ToList(),
                Rests = notation.Rests.Select(r => r with { Hand = VoiceHand(r.Voice) }).ToList()
            }
        };
    }
}
