namespace PianoApp.Core;

public static partial class PianoLessons
{
    private sealed record StudyEvent(double Duration, int[] Pitches, string ChordName = "");

    private static StudyEvent Tone(int pitch, double duration = 1) => new(duration, [pitch]);
    private static StudyEvent Rest(double duration) => new(duration, []);
    private static StudyEvent Shape(string name, double duration, params int[] pitches) => new(duration, pitches, name);

    private static void AddReadingStudies(List<PianoLesson> lessons)
    {
        AddStudy(lessons, ReadingGroup, "read-bass-clef", "Klucz basowy • od G do D",
            "Znajdź G na dolnej linii klucza basowego i czytaj w górę do D. W ostatnim takcie utrzymaj długi dźwięk.",
            52, Hand.Left,
            [[Tone(43), Tone(45), Tone(47), Tone(48)], [Tone(50), Tone(48), Tone(47, 2)],
             [Tone(45), Tone(47), Tone(43), Tone(50)], [Tone(48, 2), Tone(43, 2)]]);

        AddStudy(lessons, ReadingGroup, "read-position-change", "Klucz wiolinowy • zmiana pozycji",
            "Zacznij w okolicy środkowego C. Podczas krótkiej pauzy przenieś rękę do G i odczytaj dalszy ciąg w wyższym rejestrze.",
            56, Hand.Right,
            [[Tone(60), Tone(62), Tone(65), Tone(64)], [Tone(60, 2), Rest(1), Tone(67)],
             [Tone(69), Tone(71), Tone(72), Tone(74)], [Tone(71), Tone(69), Tone(67, 2)]]);

        AddStudy(lessons, ReadingGroup, "read-three", "Czytanie w metrum 3/4",
            "Licz po trzy ćwierćnuty w takcie. W drugim takcie zagraj dwie ósemki po półnucie, a w trzecim przeczekaj pierwsze uderzenie.",
            60, Hand.Right,
            [[Tone(64), Tone(67), Tone(69)], [Tone(71, 2), Tone(69, .5), Tone(67, .5)],
             [Rest(1), Tone(65), Tone(64)], [Tone(60, 3)]], beats: 3);

        AddStudy(lessons, ReadingGroup, "read-ledger-lines", "Linie dodane i skoki między oktawami",
            "W kluczu wiolinowym znajdź C pod pięciolinią oraz A i C nad nią. Przed skokiem policz linie dodane i zaplanuj przesunięcie dłoni.",
            56, Hand.Right,
            [[Tone(60), Tone(64), Tone(67), Tone(72)], [Tone(76), Tone(79), Tone(81, 2)],
             [Tone(84), Tone(81), Tone(77), Tone(72)], [Tone(67), Tone(64), Tone(60, 2)]]);

        AddStudy(lessons, ReadingGroup, "read-g-major", "Znaki przy kluczu • G-dur",
            "Krzyżyk przy kluczu podwyższa każde F do F♯. Odczytaj znak raz przed rozpoczęciem, a potem stosuj go także w kolejnych taktach.",
            62, Hand.Right,
            [[Tone(67), Tone(69, .5), Tone(71, .5), Tone(72), Tone(74)],
             [Tone(76, 1.5), Tone(78, .5), Tone(79, 2)],
             [Tone(78), Tone(76), Tone(74, .5), Tone(72, .5), Tone(71)],
             [Tone(69), Tone(66), Tone(67, 2)]], fifths: 1);

        AddStudy(lessons, ReadingGroup, "read-f-major", "Bemol i kasownik • F-dur",
            "W tonacji F-dur graj B♭ zgodnie ze znakiem przy kluczu. W drugim takcie kasownik przywraca H. Po kresce taktowej znów obowiązuje B♭.",
            60, Hand.Right,
            [[Tone(65), Tone(67), Tone(69), Tone(70)],
             [Tone(70), Tone(71), Tone(72), Tone(71)],
             [Tone(70, 1.5), Tone(69, .5), Tone(67, 2)],
             [Tone(69, .5), Tone(67, .5), Tone(65, 3)]], fifths: -1);

        AddStudy(lessons, ReadingGroup, "read-grand-staff", "Dwie pięciolinie • niezależne partie",
            "Czytaj takt w obu kluczach przed zagraniem. Bas zaczyna na pierwszym uderzeniu, prawa ręka czasem wchodzi dopiero po pauzie.",
            58, Hand.Both,
            [[Rest(1), Tone(64), Tone(67), Tone(72)], [Tone(71, 2), Rest(.5), Tone(69, .5), Tone(67)],
             [Tone(65), Tone(69, .5), Tone(72, .5), Tone(74, 2)], [Tone(72, 1.5), Tone(71, .5), Tone(72, 2)]],
            [[Tone(48, 2), Tone(55, 2)], [Tone(47), Tone(50), Tone(55, 2)],
             [Tone(41, 2), Tone(48), Tone(53)], [Tone(43, 2), Tone(48, 2)]], hidePitchHints: true);

        AddStudy(lessons, ReadingGroup, "read-sight-rhythm", "Czytanie a vista • synkopy i dwudźwięki",
            "Przeczytaj oba klucze i odlicz wstęp. Bas wyznacza puls, a część nut prawej ręki wchodzi na „i”. W czwartym takcie traf oba dźwięki razem.",
            66, Hand.Both,
            [[Rest(.5), Tone(67, 1), Tone(69, .5), Tone(71), Tone(74)],
             [Tone(72, 1.5), Tone(71, .5), Rest(.5), Tone(69, .5), Tone(67)],
             [Tone(66, .5), Tone(69, .5), Tone(74, 1.5), Tone(72, .5), Tone(71)],
             [Rest(.5), Shape("", 1, 67, 71), Tone(69, .5), Shape("", 2, 67, 74)]],
            [[Tone(43, 2), Tone(50, 2)], [Tone(48, 2), Tone(52, 2)],
             [Tone(38, 2), Tone(45, 2)], [Tone(43, 2), Tone(55, 2)]],
            mode: PracticeMode.Rhythm, fifths: 1, hidePitchHints: true);
    }

    private static void AddChordStudies(List<PianoLesson> lessons)
    {
        AddStudy(lessons, ChordPracticeGroup, "chord-thirds", "1. Od tercji do trójdźwięku",
            "Porównaj tercję wielką C–E z małą C–E♭. Dodaj do nich G, aby usłyszeć różnicę między C-dur i c-moll.",
            54, Hand.Right,
            [[Shape("C–E", 2, 60, 64), Shape("C", 2, 60, 64, 67)],
             [Shape("C–E♭", 2, 60, 63), Shape("Cm", 2, 60, 63, 67)],
             [Shape("C", 2, 60, 64, 67), Shape("Cm", 2, 60, 63, 67)],
             [Shape("Cm", 2, 60, 63, 67), Shape("C", 2, 60, 64, 67)]], fifths: -3);

        AddStudy(lessons, ChordPracticeGroup, "chord-close-inversions", "2. Bliskie przewroty w progresji",
            "Zagraj C, G/H, a-moll i F/A. Szukaj wspólnych dźwięków i prowadź pozostałe palce do najbliższego klawisza.",
            58, Hand.Right,
            [[Shape("C", 2, 60, 64, 67), Shape("G/H", 2, 59, 62, 67)],
             [Shape("Am", 2, 57, 60, 64), Shape("F/A", 2, 57, 60, 65)],
             [Shape("C", 2, 60, 64, 67), Shape("G/H", 2, 59, 62, 67)],
             [Shape("F/A", 2, 57, 60, 65), Shape("C", 2, 60, 64, 67)]]);

        AddStudy(lessons, ChordPracticeGroup, "chord-broken", "3. Akord pełny i rozłożony",
            "W każdym takcie zagraj trzy nuty razem, potem odczytaj je pojedynczo jako ósemki. Przy rozłożonym akordzie pilnuj równego pulsu.",
            60, Hand.Right,
            [[Shape("C", 2, 60, 64, 67), Tone(60, .5), Tone(64, .5), Tone(67, .5), Tone(64, .5)],
             [Shape("Am/C", 2, 60, 64, 69), Tone(60, .5), Tone(64, .5), Tone(69, .5), Tone(64, .5)],
             [Shape("F/C", 2, 60, 65, 69), Tone(60, .5), Tone(65, .5), Tone(69, .5), Tone(65, .5)],
             [Shape("G/H", 2, 59, 62, 67), Tone(59, .5), Tone(62, .5), Tone(67, .5), Tone(62, .5)]]);

        AddStudy(lessons, ChordPracticeGroup, "chord-minor-cadence", "4. Kadencja w a-moll • E7 i Am",
            "Posłuchaj, jak G♯ z E7 przechodzi o półton do A. W trzecim takcie przeczytaj ten ruch również w zwartej pozycji akordów.",
            60, Hand.Right,
            [[Shape("Dm", 2, 62, 65, 69), Shape("E7", 2, 64, 68, 71, 74)],
             [Shape("Am", 4, 69, 72, 76)],
             [Shape("Dm/F", 2, 65, 69, 74), Shape("E7/G♯", 2, 68, 71, 74, 76)],
             [Shape("Am", 4, 69, 72, 76)]]);

        AddStudy(lessons, ChordPracticeGroup, "chord-seventh-quality", "5. Septymy • C7, Cmaj7 i Cm7",
            "Porównaj C7 z B♭, Cmaj7 z H oraz Cm7 z E♭ i B♭. W ostatnim takcie przejdź z C7 do F, pilnując każdego z czterech głosów.",
            58, Hand.Right,
            [[Shape("C7", 2, 60, 64, 67, 70), Shape("Cmaj7", 2, 60, 64, 67, 71)],
             [Shape("Cm7", 2, 60, 63, 67, 70), Shape("C7", 2, 60, 64, 67, 70)],
             [Shape("Cmaj7", 2, 60, 64, 67, 71), Shape("Cm7", 2, 60, 63, 67, 70)],
             [Shape("C7", 2, 60, 64, 67, 70), Shape("F", 2, 60, 65, 69)]], fifths: -1);

        AddStudy(lessons, ChordPracticeGroup, "chord-bass-voicings", "6. Bas i trzy głosy w prawej ręce",
            "Zagraj podstawę akordu lewą ręką i przytrzymaj ją przez pół taktu. W prawej ręce jak najmniej przesuwaj palce między pozycjami.",
            60, Hand.Both,
            [[Shape("C", 2, 64, 67, 72), Shape("G", 2, 62, 67, 71)],
             [Shape("Am", 2, 64, 69, 72), Shape("F", 2, 65, 69, 72)],
             [Shape("Dm", 2, 65, 69, 74), Shape("G7", 2, 65, 71, 74)],
             [Shape("C", 4, 64, 67, 72)]],
            [[Tone(48, 2), Tone(43, 2)], [Tone(45, 2), Tone(41, 2)],
             [Tone(50, 2), Tone(43, 2)], [Tone(48, 4)]]);

        AddStudy(lessons, ChordPracticeGroup, "chord-jazz-cadences", "7. Kadencje jazzowe • II–V–I i iiø–V–i",
            "Najpierw odczytaj Dm7–G7–Cmaj7. Potem zagraj h-moll septymowy z obniżoną kwintą, E7 i Am7. Śledź półtonowe przejścia między głosami.",
            62, Hand.Both,
            [[Shape("Dm7", 2, 60, 65, 69), Shape("G7", 2, 59, 62, 65)],
             [Shape("Cmaj7", 4, 59, 64, 67)],
             [Shape("Hm7♭5", 2, 62, 65, 69), Shape("E7", 2, 62, 64, 68)],
             [Shape("Am7", 4, 60, 64, 67)]],
            [[Tone(50, 2), Tone(43, 2)], [Tone(48, 4)],
             [Tone(47, 2), Tone(40, 2)], [Tone(45, 4)]]);

        AddStudy(lessons, ChordPracticeGroup, "chord-syncopated", "8. Progresja z synkopowanymi wejściami",
            "Lewa ręka utrzymuje puls na pierwszym i trzecim uderzeniu. Prawa wchodzi po pauzie na „i”, a ostatni akord kończy frazę razem z basem.",
            66, Hand.Both,
            [[Rest(.5), Shape("Dm7", 1, 60, 65, 69), Rest(1), Shape("G7", 1.5, 59, 62, 65)],
             [Rest(.5), Shape("Cmaj7", 1, 59, 64, 67), Rest(1), Shape("Am7", 1.5, 60, 64, 67)],
             [Rest(.5), Shape("Fmaj7", 1, 60, 64, 69), Rest(1), Shape("G7", 1.5, 59, 62, 65)],
             [Rest(.5), Shape("Cmaj7", 1.5, 59, 64, 67), Shape("Cmaj7", 2, 59, 64, 67)]],
            [[Tone(50, 2), Tone(43, 2)], [Tone(48, 2), Tone(45, 2)],
             [Tone(41, 2), Tone(43, 2)], [Tone(48, 2), Tone(48, 2)]],
            mode: PracticeMode.Rhythm, hidePitchHints: true);
    }

    private static void AddStudy(List<PianoLesson> lessons, string group, string id, string title, string instructions,
        int tempo, Hand hand, StudyEvent[][] melody, StudyEvent[][]? accompaniment = null,
        PracticeMode mode = PracticeMode.Wait, int beats = 4, int fifths = 0, bool hidePitchHints = false)
    {
        var source = "lesson:course:" + id;
        lessons.Add(new(source, group, title, instructions, mode, hand,
            () => StudyScore(title, source, instructions, tempo, melody, accompaniment, hand, beats, fifths),
            NoteDisplay.Staff, hidePitchHints, tempo));
    }

    private static Score StudyScore(string title, string source, string instructions, int tempo,
        StudyEvent[][] melody, StudyEvent[][]? accompaniment, Hand melodyHand, int beats, int fifths, int beatType = 4)
    {
        var notes = new List<Note>();
        var barLength = beats * 4d / beatType;
        var starts = Enumerable.Range(0, melody.Length).Select(i => i * barLength).ToList();
        if (melodyHand == Hand.Both) melodyHand = Hand.Right;
        var otherHand = melodyHand == Hand.Left ? Hand.Right : Hand.Left;
        AddPart(melody, melodyHand, 0);
        AddPart(accompaniment ?? melody, otherHand, accompaniment != null ? 0 : otherHand == Hand.Left ? -12 : 12);
        return Annotate(new(title, notes.OrderBy(note => note.Beat).ToList(), source, instructions,
            tempo, starts, melody.Length * barLength), fifths, beats, beatType);

        void AddPart(StudyEvent[][] bars, Hand partHand, int transpose)
        {
            var staff = partHand == Hand.Left ? 2 : 1;
            if (bars.Length != starts.Count) throw new InvalidOperationException(source);
            for (var measure = 0; measure < bars.Length; measure++)
            {
                var beat = starts[measure];
                foreach (var item in bars[measure])
                {
                    foreach (var pitch in item.Pitches)
                        notes.Add(new(pitch + transpose, beat, item.Duration, partHand, "Lekcja", staff, "1",
                            ChordName: item.ChordName));
                    beat += item.Duration;
                }
                if (Math.Abs(beat - starts[measure] - barLength) > .00001)
                    throw new InvalidOperationException($"{source}, {partHand}, bar {measure + 1}");
            }
        }
    }
}
