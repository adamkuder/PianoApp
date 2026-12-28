namespace PianoApp.Core;

public sealed record RepertoirePiece(string Id, string Title, string Composer, string Edition, string SheetUrl,
    int MeasureCount = 0)
{
    public static string Step(Hand hand) => hand switch
    {
        Hand.Right => "Prawa ręka",
        Hand.Left => "Lewa ręka",
        _ => "Obie ręce"
    };
}

public static partial class PianoLessons
{
    public const string PreparationGroup = "8. Przygotowanie do utworów";
    public const string RepertoireGroup = "9. Znane utwory";

    private static StudyEvent[] Quarters(params int[] notes) => notes.Select(p => Tone(p)).ToArray();
    private static StudyEvent[] Bass(int first, int second) => [Tone(first, 2), Tone(second, 2)];

    private static void AddPreparatoryStudies(List<PianoLesson> lessons)
    {
        AddStudy(lessons, PreparationGroup, "dotted-pulse", "Rytm z kropką",
            "Policz trzy ósemki na długi dźwięk. Krótką nutę zagraj tuż przed kolejnym uderzeniem.",
            64, Hand.Right,
            [[Tone(60, 1.5), Tone(62, .5), Tone(64, 2)], [Tone(64, 1.5), Tone(65, .5), Tone(67, 2)],
             [Tone(67, 1.5), Tone(65, .5), Tone(64, 1.5), Tone(62, .5)], [Tone(60, 4)]],
            mode: PracticeMode.Rhythm);

        AddStudy(lessons, PreparationGroup, "waltz-bass", "Bas i dwudźwięki na trzy",
            "W lewej ręce zagraj bas na raz i dwa lekkie dwudźwięki na dwa i trzy. Prawą prowadź melodię.",
            66, Hand.Both,
            [[Tone(64, 2), Tone(67)], [Tone(65, 2), Tone(69)], Quarters(67, 65, 62), [Tone(60, 3)]],
            [[Tone(48), Shape("C", 1, 52, 55), Shape("C", 1, 52, 55)],
             [Tone(41), Shape("F", 1, 48, 53), Shape("F", 1, 48, 53)],
             [Tone(43), Shape("G", 1, 47, 50), Shape("G", 1, 47, 50)], [Tone(48, 3)]], beats: 3);

        AddStudy(lessons, PreparationGroup, "answering-hands", "Pytanie i odpowiedź",
            "Lewa ręka zaczyna każdy takt. Odpowiedz prawą bez przerwy między ostatnią a pierwszą ósemką.",
            58, Hand.Both,
            [[Rest(2), Tone(60, .5), Tone(64, .5), Tone(67, .5), Tone(64, .5)],
             [Rest(2), Tone(60, .5), Tone(65, .5), Tone(69, .5), Tone(65, .5)],
             [Rest(2), Tone(62, .5), Tone(67, .5), Tone(71, .5), Tone(67, .5)],
             [Rest(2), Shape("C", 2, 60, 64, 67)]],
            [[Tone(48, .5), Tone(52, .5), Tone(55, .5), Tone(52, .5), Rest(2)],
             [Tone(41, .5), Tone(45, .5), Tone(48, .5), Tone(45, .5), Rest(2)],
             [Tone(43, .5), Tone(47, .5), Tone(50, .5), Tone(47, .5), Rest(2)],
             [Tone(48, 2), Rest(2)]], mode: PracticeMode.Rhythm);

        AddStudy(lessons, PreparationGroup, "sixteenth-chain", "Łańcuch szesnastek",
            "Podziel każde uderzenie na cztery równe części. Graj po dwa dźwięki lewą i dwa prawą ręką.",
            46, Hand.Both,
            [RightPair(60, 64), RightPair(60, 65), RightPair(62, 67), RightPair(64, 67)],
            [LeftPair(48, 55), LeftPair(41, 48), LeftPair(43, 50), LeftPair(48, 55)],
            mode: PracticeMode.Rhythm, beats: 2);

        static StudyEvent[] RightPair(int a, int b) =>
            [Rest(.5), Tone(a, .25), Tone(b, .25), Rest(.5), Tone(a, .25), Tone(b, .25)];
        static StudyEvent[] LeftPair(int a, int b) =>
            [Tone(a, .25), Tone(b, .25), Rest(.5), Tone(a, .25), Tone(b, .25), Rest(.5)];
    }

    // One arrangement per piece. The two solo lessons keep both staves available for hand selection.
    private static void AddPiece(List<PianoLesson> lessons, RepertoirePiece piece, int tempo,
        string rightHint, string leftHint, string togetherHint, StudyEvent[][] right, StudyEvent[][] left,
        int beats = 4, int fifths = 0, int beatType = 4)
    {
        Step("right", Hand.Right, rightHint, tempo - 8);
        Step("left", Hand.Left, leftHint, tempo - 8);
        Step("play", Hand.Both, togetherHint, tempo);

        void Step(string id, Hand hand, string hint, int bpm)
        {
            var source = $"lesson:repertoire:{piece.Id}:{id}";
            var title = $"{piece.Title} · {RepertoirePiece.Step(hand)}";
            lessons.Add(new(source, RepertoireGroup, title, hint, PracticeMode.Wait, hand,
                () => StudyScore(hand == Hand.Both ? piece.Title : title, source, hint, bpm,
                    right, left, Hand.Right, beats, fifths, beatType) with { LibraryId = source },
                NoteDisplay.Staff, Tempo: bpm, Piece: piece));
        }
    }

    private static void AddRepertoire(List<PianoLesson> lessons)
    {
        const string traditional = "Melodia tradycyjna";
        const string beethoven = "L. van Beethoven";
        const string mutopia = "https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=";

        var bells = new[] { Tone(67, .5), Tone(69, .5), Tone(67, .5), Tone(65, .5), Tone(64), Tone(60) };
        AddPiece(lessons, new("frere-jacques", "Panie Janie", traditional, "Wikimedia Commons · CC0",
            "https://commons.wikimedia.org/wiki/File:Fr%C3%A8re_Jacques.svg"), 72,
            "Powtórz każdą frazę dwa razy. W piątym takcie zmieść cztery ósemki w dwóch uderzeniach.",
            "Trzymaj C przez cały takt. W ostatnich dwóch taktach zejdź na G i wróć na C.",
            "Zacznij obie partie razem. Na końcu zagraj dźwięki dzwonu w odstępie oktawy.",
            [Quarters(60, 62, 64, 60), Quarters(60, 62, 64, 60),
             [Tone(64), Tone(65), Tone(67, 2)], [Tone(64), Tone(65), Tone(67, 2)], bells, bells,
             [Tone(60), Tone(55), Tone(60, 2)], [Tone(60), Tone(55), Tone(60, 2)]],
            [[Tone(48, 4)], [Tone(48, 4)], [Tone(48, 4)], [Tone(48, 4)], [Tone(48, 4)], [Tone(48, 4)],
             [Tone(48), Tone(43), Tone(48, 2)], [Tone(48), Tone(43), Tone(48, 2)]]);

        StudyEvent[][] star = [Quarters(60, 60, 67, 67), [Tone(69), Tone(69), Tone(67, 2)],
            Quarters(65, 65, 64, 64), [Tone(62), Tone(62), Tone(60, 2)]];
        StudyEvent[][] echo = [Quarters(67, 67, 65, 65), [Tone(64), Tone(64), Tone(62, 2)]];
        StudyEvent[][] starBass = [Bass(48, 52), Bass(53, 48), Bass(53, 48), Bass(43, 48)];
        AddPiece(lessons, new("twinkle", "Mrugaj, gwiazdko", traditional, "Mutopia · W. A. Mozart, KV 265",
            mutopia + "2236"), 76,
            "Przygotuj skok z C na G. W środku utworu dwukrotnie powtórz schodzącą frazę.",
            "Zmieniaj bas co dwa uderzenia. Zagraj F tam, gdzie w melodii po raz pierwszy pojawia się A.",
            "Zagraj trzy części po cztery takty. Ostatnia część powtarza początek.",
            [.. star, .. echo, .. echo, .. star],
            [.. starBass, Bass(52, 53), Bass(48, 43), Bass(52, 53), Bass(48, 43), .. starBass]);

        StudyEvent[][] ode = [Quarters(64, 64, 65, 67), Quarters(67, 65, 64, 62), Quarters(60, 60, 62, 64)];
        StudyEvent[] cadence = [Tone(62, 1.5), Tone(60, .5), Tone(60, 2)];
        StudyEvent[] bridge = [Tone(62), Tone(64, .5), Tone(65, .5), Tone(64), Tone(60)];
        StudyEvent[][] odeBass = [Bass(48, 43), Bass(48, 43), Bass(48, 43)];
        AddPiece(lessons, new("ode", "Oda do radości", beethoven, "Mutopia · Peter Chubb", mutopia + "528"), 80,
            "Porównaj zakończenia fraz w taktach 4 i 8. Dłuższy dźwięk z kropką prowadzi do krótkiej ósemki.",
            "Zapamiętaj ruch C–G. Od dziewiątego taktu śledź zmiany w basie pod środkową frazą.",
            "Połącz melodię z półnutami w basie. W taktach 10 i 11 nie przyspieszaj na ósemkach.",
            [.. ode, [Tone(64, 1.5), Tone(62, .5), Tone(62, 2)], .. ode, cadence,
             Quarters(62, 62, 64, 60), bridge, [Tone(62), Tone(64, .5), Tone(65, .5), Tone(64), Tone(62)],
             [Tone(60), Tone(62), Tone(55, 2)], .. ode, cadence],
            [.. odeBass, Bass(48, 43), .. odeBass, Bass(43, 48),
             Bass(43, 48), Bass(43, 48), Bass(43, 48), Bass(53, 43), .. odeBass, Bass(43, 48)]);

        StudyEvent[] jingle = [Tone(64), Tone(64), Tone(64, 2)];
        StudyEvent[][] chorus = [jingle, jingle, [Tone(64), Tone(67), Tone(60, 1.5), Tone(62, .5)], [Tone(64, 4)],
            Quarters(65, 65, 65, 65), [Tone(65), Tone(64), Tone(64), Tone(64, .5), Tone(64, .5)]];
        StudyEvent[][] chorusBass = [Fifth(48), Fifth(48), Fifth(48), Fifth(48), Fifth(41), Bass(41, 48)];
        AddPiece(lessons, new("jingle", "Jingle Bells • refren", "J. Pierpont", "Library of Congress · 1857",
            "https://www.loc.gov/item/2023812429/"), 88,
            "Zwalniaj klawisz E przed każdym powtórzeniem. Porównaj dwa zakończenia refrenu.",
            "Rozłóż kwintę na cztery równe uderzenia. Zmień pozycję z C na F w piątym takcie.",
            "Utrzymaj puls lewej ręki, gdy prawa powtarza E. W ostatnim takcie przytrzymaj C.",
            [.. chorus, Quarters(64, 62, 62, 64), Bass(62, 67), .. chorus, Quarters(67, 67, 65, 62), [Tone(60, 4)]],
            [.. chorusBass, Bass(48, 43), Fifth(43), .. chorusBass, Fifth(43), [Tone(48, 4)]]);

        StudyEvent[][] minuet = [Turn(74, 67, 69, 71, 72), Quarters(74, 67, 67),
            Turn(76, 72, 74, 76, 78), Quarters(79, 67, 67), Turn(72, 74, 72, 71, 69), Turn(71, 72, 71, 69, 67)];
        AddPiece(lessons, new("minuet", "Menuet G-dur • część I", "C. Petzold", "Mutopia · BWV Anh. 114",
            mutopia + "75"), 72,
            "Licz do trzech. Po pierwszej ćwierćnucie zagraj cztery ósemki. Pamiętaj o F♯ przy kluczu.",
            "Zagraj bas bez ozdobników. W siódmym takcie zejdź od D przez H do G.",
            "Zaznacz pierwsze uderzenie każdego taktu. Porównaj zakończenia obu ośmiotaktowych fraz.",
            [.. minuet, Turn(66, 67, 69, 71, 67), [Tone(69, 3)], .. minuet,
             Turn(69, 71, 69, 67, 66), [Tone(67, 3)]],
            [[Tone(55, 2), Tone(57)], [Tone(59, 3)], [Tone(60, 3)], [Tone(59, 3)],
             [Tone(57, 3)], [Tone(55, 3)], Quarters(62, 59, 55), [Tone(50, 3)],
             [Tone(59, 2), Tone(57)], Quarters(55, 59, 55), [Tone(60, 3)], [Tone(59, 3)],
             [Tone(57, 2), Tone(54)], [Tone(55, 2), Tone(59)], Quarters(60, 62, 50), [Tone(55, 3)]],
            beats: 3, fifths: 1);

        StudyEvent[] turn = Sixteenths(76, 75, 76, 71, 74, 72);
        StudyEvent[] rise = [Tone(69, .5), Rest(.25), .. Sixteenths(60, 64, 69)];
        StudyEvent[] minor = [.. Sixteenths(45, 52, 57), Rest(.75)];
        StudyEvent[] dominant = [.. Sixteenths(40, 52, 56), Rest(.75)];
        AddPiece(lessons, new("elise", "Dla Elizy • temat", beethoven, "Mutopia · WoO 59", mutopia + "931"),
            52, "Wejdź po pauzie na E i D♯. Zagraj powrót tego samego motywu pod koniec piątego taktu.",
            "Poczekaj dwa takty. Zagraj rozłożone akordy a-moll i E-dur, a potem zostaw miejsce na odpowiedź.",
            "W metrum 3/8 licz po sześć szesnastek. Przekazuj ruch z lewej ręki do prawej po trzech nutach basu.",
            [[Rest(1), .. Sixteenths(76, 75)], turn, rise,
             [Tone(71, .5), Rest(.25), .. Sixteenths(64, 68, 71)],
             [Tone(72, .5), Rest(.25), .. Sixteenths(64, 76, 75)], turn, rise,
             [Tone(71, .5), Rest(.25), .. Sixteenths(64, 72, 71)], [Tone(69, 1.5)]],
            [[Rest(1.5)], [Rest(1.5)], minor, dominant, minor, [Rest(1.5)], minor, dominant, minor],
            beats: 3, beatType: 8);

        // First eleven bars of BWV 846. Simplify the sustained bass voices to two separate attacks.
        (int bass, int second, int low, int mid, int high)[] prelude =
        [
            (60, 64, 67, 72, 76), (60, 62, 69, 74, 77), (59, 62, 67, 74, 77), (60, 64, 67, 72, 76),
            (60, 64, 69, 76, 81), (60, 62, 66, 69, 74), (59, 62, 67, 74, 79), (59, 60, 64, 67, 72),
            (57, 60, 64, 67, 72), (50, 57, 62, 66, 72), (55, 59, 62, 67, 71)
        ];
        AddPiece(lessons, new("bach-c", "Preludium C-dur • takty 1–11", "J. S. Bach", "Mutopia · BWV 846",
            mutopia + "5"), 48,
            "Po pauzie ósemkowej powtórz trzy dźwięki dwa razy. Przygotuj nowy układ przed kolejnym taktem.",
            "Na początku każdej połowy taktu zagraj dwa dźwięki w odstępie szesnastki. Drugi przytrzymaj do pauzy.",
            "Graj po osiem szesnastek bez zatrzymania. Dwie należą do lewej ręki, a sześć do prawej.",
            prelude.Select(chord => RepeatHalf([Rest(.5), .. Sixteenths(chord.low, chord.mid, chord.high,
                chord.low, chord.mid, chord.high)])).ToArray(),
            prelude.Select(chord => RepeatHalf([Tone(chord.bass, .25), Tone(chord.second, .75), Rest(1)])).ToArray());

        static StudyEvent[] RepeatHalf(StudyEvent[] half) => [.. half, .. half];
        static StudyEvent[] Fifth(int root) => Quarters(root, root + 7, root, root + 7);
        static StudyEvent[] Turn(int a, int b, int c, int d, int e) =>
            [Tone(a), Tone(b, .5), Tone(c, .5), Tone(d, .5), Tone(e, .5)];
        static StudyEvent[] Sixteenths(params int[] notes) => notes.Select(p => Tone(p, .25)).ToArray();
    }
}
