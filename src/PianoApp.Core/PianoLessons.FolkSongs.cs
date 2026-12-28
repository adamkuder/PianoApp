namespace PianoApp.Core;

public static partial class PianoLessons
{
    // One complete pass of each tune, with a new teaching accompaniment.
    // Beat and duration are in quarter notes, including for 6/8.
    private static void AddFolkSongs(List<PianoLesson> lessons)
    {
        const string traditional = "Melodia tradycyjna";

        Song("sto-lat", "Sto lat", traditional, "Cantorion", "https://cantorion.org/music/4704/Sto-Lat",
            84, "Zagraj powtórzenia krótko. W drugiej połowie przygotuj skok z G na wysokie C.",
            [2, 4, 6, 8],
            [Quarters(67, 64, 67, 64), Run(67, 69, 67, 65, 64, 65),
             Quarters(65, 62, 65, 62), Run(65, 67, 65, 64, 62, 64),
             [Tone(67, .5), Tone(67, .5), Tone(64), Tone(67, .5), Tone(67, .5), Tone(64)],
             Run(67, 72, 71, 69, 68, 69), [Tone(71, 2), Tone(71), Tone(71)], [Tone(72, 4)]],
            [Bass(48, 48), Bass(48, 43), Bass(43, 43), Bass(43, 48),
             Bass(48, 48), Bass(48, 45), Bass(43, 43), [Tone(48, 4)]]);

        Song("birthday", "Happy Birthday to You", "M. J. Hill", "IMSLP",
            "https://imslp.org/wiki/Happy_Birthday_to_You_(Hill,_Mildred)", 72,
            "Zacznij od dwóch krótkich nut po pauzie. W szóstym takcie przenieś G o oktawę w górę.",
            [3, 5, 7, 9],
            [[Rest(2), Tone(55, .75), Tone(55, .25)], Quarters(57, 55, 60), Pick(59, 55),
             Quarters(57, 55, 62), Pick(60, 55), Quarters(67, 64, 60),
             [Tone(59), Tone(57), Tone(65, .75), Tone(65, .25)], Quarters(64, 60, 62), [Tone(60, 3)]],
            [[Rest(3)], Hold(48), Hold(43), Hold(43), Hold(48), Hold(48), Hold(41),
             [Tone(48, 2), Tone(43)], Hold(48)], beats: 3);

        StudyEvent[] call = [Tone(60, 2), Tone(64, .5), Tone(60, .5)];
        StudyEvent[] answer = [Tone(64, 2), Tone(62)];
        Song("amazing", "Amazing Grace", traditional, "Hymnary · New Britain",
            "https://hymnary.org/tune/new_britain", 68,
            "Wejdź na G po dwóch uderzeniach ciszy. Wydłużaj końce fraz, utrzymując bas na raz.",
            [5, 9, 13, 17],
            [[Rest(2), Tone(55)], call, answer, [Tone(60, 2), Tone(57)], [Tone(55, 2), Tone(55)],
             call, answer, Hold(67), [Tone(67, 2), Tone(64)],
             [Tone(67, 2), Tone(64, .5), Tone(60, .5)], answer, [Tone(60, 2), Tone(57)], [Tone(55, 2), Tone(55)],
             call, answer, Hold(60), [Tone(60, 2), Rest(1)]],
            [[Rest(3)], Hold(48), Hold(52), Hold(41), Hold(48), Hold(48), Hold(52), Hold(43), Hold(47),
             Hold(48), Hold(52), Hold(41), Hold(48), Hold(48), Hold(43), Hold(48), [Tone(48, 2), Rest(1)]], beats: 3);

        StudyEvent[] lullaby = [Tone(67, .75), Tone(69, .25), Tone(67, .5), Tone(64, 1.5)];
        StudyEvent[] rise = [Tone(69), Tone(69, .5), Tone(72, .75), Tone(71, .25), Tone(69, .5)];
        Song("silent-night", "Cicha noc", "F. X. Gruber", "Mutopia · Stille Nacht",
            "https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=81", 56,
            "W każdym takcie poczuj dwa duże uderzenia. Zagraj drugi dźwięk melodii lekko i krótko.",
            [2, 4, 8, 10, 12],
            [lullaby, lullaby, [Tone(74), Tone(74, .5), Tone(71, 1.5)], [Tone(72), Tone(72, .5), Tone(67, 1.5)],
             rise, lullaby, rise, lullaby,
             [Tone(74), Tone(74, .5), Tone(77, .75), Tone(74, .25), Tone(71, .5)],
             [Tone(72, 1.5), Tone(76, 1.5)],
             [Tone(72, .5), Tone(67, .5), Tone(64, .5), Tone(67, .75), Tone(65, .25), Tone(62, .5)],
             Hold(60)],
            [Pulse(48, 55), Pulse(48, 55), Pulse(43, 50), Pulse(48, 55),
             Pulse(41, 48), Pulse(48, 55), Pulse(41, 48), Pulse(48, 55),
             Pulse(43, 50), Pulse(48, 55), Pulse(48, 43), Hold(48)], beats: 6, beatType: 8);

        var opening = Lilt(67, 69, 71, 72, 71);
        var refrain = new[] { Tone(74, 1.5), Tone(74, .75), Tone(72, .25), Tone(71, .5) };
        var descent = Lilt(69, 66, 62, 64, 66);
        var turn = Lilt(67, 64, 64, 63, 64);
        StudyEvent[] close = [Tone(67, .75), Tone(66, .25), Tone(64, .5), Tone(63, .75), Tone(61, .25), Tone(63, .5)];
        StudyEvent[][] bass = [Pulse(52, 47), Pulse(50, 45), Pulse(52, 47), Pulse(47, 54),
            Pulse(52, 47), Pulse(50, 45), Pulse(52, 47), Hold(52)];
        Song("greensleeves", "Greensleeves", traditional, "Mutopia · Greensleaves",
            "https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=109", 60,
            "Prowadź melodię w metrum 6/8. Przed powrotem do E odczytaj uważnie D♯ i C♯.",
            [5, 9, 13, 17],
            [[Rest(2.5), Tone(64, .5)], opening, descent, turn, [Tone(66), Tone(59, 1.5), Tone(64, .5)],
             opening, descent, close, Hold(64),
             refrain, descent, turn, [Tone(66), Tone(59, 2)], refrain, descent, close, Hold(64)],
            [[Rest(3)], .. bass, .. bass], beats: 6, beatType: 8, fifths: 1);

        void Song(string id, string title, string composer, string edition, string url, int tempo, string hint,
            int[] ends, StudyEvent[][] right, StudyEvent[][] left, int beats = 4, int beatType = 4, int fifths = 0)
        {
            var piece = new RepertoirePiece(id, title, composer, edition, url, right.Length);
            AddSequence(lessons, piece, tempo, hint, ends,
                () => StudyScore(title, id, hint, tempo, right, left, Hand.Right, beats, fifths, beatType));
        }

        static StudyEvent[] Hold(int note) => [Tone(note, 3)];
        static StudyEvent[] Pick(int first, int pickup) => [Tone(first, 2), Tone(pickup, .75), Tone(pickup, .25)];
        static StudyEvent[] Pulse(int a, int b) => [Tone(a, 1.5), Tone(b, 1.5)];
        static StudyEvent[] Lilt(int a, int b, int c, int d, int e) =>
            [Tone(a), Tone(b, .5), Tone(c, .75), Tone(d, .25), Tone(e, .5)];
        static StudyEvent[] Run(int a, int b, int c, int d, int e, int f) =>
            [Tone(a, .5), Tone(b, .5), Tone(c, .5), Tone(d, .5), Tone(e), Tone(f)];
    }
}
