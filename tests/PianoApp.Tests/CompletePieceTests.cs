using PianoApp.Core;

internal static class CompletePieceTests
{
    public static void Run(Action<string, Action> test, Action<bool, string> check)
    {
        var lessons = PianoLessons.All.Where(l => l.Piece is { MeasureCount: > 0 }).ToArray();
        var courses = lessons.GroupBy(l => l.Piece!.Id).ToArray();
        test("Complete piano scores have consecutive short lessons and a single performance", () =>
        {
            check(courses.Length == 13 && lessons.Count(l => l.Fragment != null) == 134, "Full course catalog");
            foreach (var course in courses)
            {
                var final = course.Single(l => l.IsPerformance);
                var full = final.CreateScore();
                check(course.Last() == final && full.MeasureStarts!.Count == final.Piece!.MeasureCount, final.Title);
                check(BuiltInScores.IsBundledPerformance(full) && !BuiltInScores.IsBundledPerformance(full with { Tempo = 40 }),
                    "Keep hand edits and avoid saving duplicate scores");
                var first = 1;
                var elapsed = 0d;
                var steps = course.ToArray();
                for (var i = 0; i < steps.Length - 1; i++)
                {
                    var lesson = steps[i];
                    var span = lesson.Fragment!;
                    var excerpt = lesson.CreateScore();
                    check(span.First == first && span.Last - span.First is >= 1 and <= 7, lesson.Title);
                    check(PianoLessons.Next(lesson.Source) == steps[i+1] && lesson.Tempo < final.Tempo, "Next lesson " + lesson.Source);
                    check(!lesson.IsPerformance && excerpt.LibraryId == lesson.Source && excerpt.LibraryId != full.LibraryId
                        && BuiltInScores.RemovalPreference(lesson.Source) == null, "Independent fragment progress");
                    check(excerpt.MeasureStarts!.Count == span.Last - span.First + 1 && excerpt.MeasureStarts[0] == 0,
                        "Local start " + lesson.Source);
                    var bars = excerpt.Notation!.Measures;
                    check(bars.Min(m => m.Number) == first && bars.Max(m => m.Number) == span.Last, "Printed measures " + lesson.Title);
                    check(Math.Abs(elapsed - full.MeasureStarts![first - 1]) < .00001, "Contiguous audio " + lesson.Source);
                    var end = elapsed + excerpt.Length;
                    var expected = full.Notes.Where(n => n.Beat >= elapsed - .000001 && n.Beat < end - .000001)
                        .Select(n => (n.Pitch, n.Hand, Time: Math.Round(n.Beat - elapsed, 5))).ToHashSet();
                    var actual = excerpt.Notes.Select(n => (n.Pitch, n.Hand, Time: Math.Round(n.Beat, 5))).ToHashSet();
                    check(expected.IsSubsetOf(actual), "No lost attacks " + lesson.Source);
                    check(excerpt.Notes.All(n => n.Duration > .000001 && n.Beat >= 0
                        && n.Beat + n.Duration <= excerpt.Length + .000001), "No phantom notes " + lesson.Title);
                    elapsed = end;
                    first = span.Last + 1;
                }
                check(first == full.MeasureStarts!.Count + 1 && Math.Abs(elapsed - full.Length) < .00001, course.Key);
            }
        });

        test("All new fragments and complete performances can be played to the last attack", () =>
        {
            foreach (var lesson in lessons)
            {
                var score = lesson.CreateScore();
                foreach (var hand in Enum.GetValues<Hand>())
                {
                    if (!lesson.AcceptsHand(hand)) continue;
                    var session = new PracticeSession(score, hand, lesson.Mode, lesson.Tempo);
                    check(!session.Finished, "Nonempty part " + lesson.Source);
                    foreach (var chord in session.Notes.GroupBy(n => Math.Round(n.Beat, 5)))
                    {
                        var pitches = chord.Select(n => n.Pitch).Distinct().ToArray();
                        check(pitches.Length == chord.Count(), "Single key per attack " + lesson.Source);
                        foreach (var pitch in pitches) session.Press(pitch);
                        foreach (var pitch in pitches) session.Release(pitch);
                    }
                    check(session.Finished && session.Correct == session.Notes.Count && session.Wrong == 0
                        && session.Missed == 0, $"Play {lesson.Source} {hand}");
                }
            }
        });

        test("Complete scores retain repeats, chord assignments and the restored Bach bar", () =>
        {
            Score Piece(string id) => PianoLessons.Find($"lesson:repertoire:{id}:play")!.CreateScore();
            var bach = Piece("prelude-c");
            var bar = PracticeSection.FromMeasures(bach, 26, 26).Extract(bach);
            check(bach.MeasureStarts!.Count == 35 && bar.Notes.Take(5).Select(n => n.Pitch).SequenceEqual([43, 50, 55, 60, 65]),
                "BWV 846 missing bar restored");
            var elise = Piece("elise-full");
            check(elise.MeasureStarts!.Count == 127 && elise.MeasureStarts[9] == 12 && elise.MeasureStarts[10] == 12.5,
                "First ending followed by the repeated pickup");
            var minuet = Piece("minuet-g");
            check(minuet.MeasureStarts!.Count == 64 && minuet.Notes.Count == 408, "Both halves repeated");
            var ending = Piece("chopin-em").Notes.Where(n => n.Beat == 95).ToArray();
            check(ending.Count(n => n.Hand == Hand.Right) == 4 && ending.Count(n => n.Hand == Hand.Left) == 3,
                "Chopin chord split by voice");
            check(Piece("elise").MeasureStarts!.Count == 9 && Piece("bach-c").MeasureStarts!.Count == 11,
                "Original arrangements still available");
        });

        test("Complete easy arrangements retain their openings and compound meter", () =>
        {
            void Opening(string id, int count, params int[] pitches)
            {
                var song = PianoLessons.Find($"lesson:repertoire:{id}:play")!.CreateScore();
                check(song.MeasureStarts!.Count == count, id + " measure count");
                check(song.Notes.Where(n => n.Hand == Hand.Right).Take(pitches.Length)
                    .Select(n => n.Pitch).SequenceEqual(pitches), id + " melody");
            }
            Opening("sto-lat", 8, 67, 64, 67, 64, 67, 69, 67, 65, 64, 65);
            Opening("birthday", 9, 55, 55, 57, 55, 60, 59);
            Opening("amazing", 17, 55, 60, 64, 60, 64, 62);
            Opening("silent-night", 12, 67, 69, 67, 64);
            Opening("greensleeves", 17, 64, 67, 69, 71, 72, 71);
            var greensleeves = PianoLessons.Find("lesson:repertoire:greensleeves:play")!.CreateScore();
            var written = greensleeves.Notation!;
            check(written.Measures.All(m => m.Beats == 6 && m.BeatType == 8 && m.Duration == 3), "Two dotted quarters");
            check(written.Rests.Where(r => r.Hand == Hand.Right && r.Beat < 3)
                .Select(r => r.Duration).SequenceEqual([1.5, 1]), "Printable rests before the pickup");
            var beams = StaffNotation.BeamGroups(greensleeves.Notes, written.Measures);
            check(beams.Any(g => g.Length == 3) && beams.All(g => g.Select(i =>
                Math.Floor(greensleeves.Notes[i].Beat / 1.5)).Distinct().Count() == 1), "Beams respect dotted beats");
        });

        test("A fragment bookmark displays score numbers but resolves to the local loop", () =>
        {
            var excerpt = PianoLessons.Find("lesson:repertoire:prelude-c:bars-24-27")!.CreateScore();
            var view = new PracticeViewSettings(NoteDisplay.Staff, true, true, true, new(1,1,1), new(1,1,1));
            var bookmark = new PracticeBookmark(9, 9.25, Hand.Left, PracticeMode.Wait, 44, 2, 4, view, 15);
            var (loop, position, target) = bookmark.Resolve(excerpt);
            var offset = PianoLessons.MeasureOffset(excerpt);
            check(offset == 23 && offset + bookmark.Measure(excerpt) == 26, "Printed measure number");
            check(loop!.FirstMeasure == 2 && loop.LastMeasure == 4 && position == 5 && target == 5.25,
                "Resume within a local loop");
            check(loop.Extract(excerpt).Notation!.Measures.First().Number == 25, "Original numbering on looped staff");
        });
    }
}
