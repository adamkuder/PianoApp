using System.Text;
using System.Text.Json;
using PianoApp.Core;

static class NotationTests
{
    public static void Run(Action<string,Action> test, Action<bool,string> check)
    {
        Score Import() => ScoreImporter.Parse(Encoding.UTF8.GetBytes("""
            <score-partwise><part-list><score-part id="P1"><part-name>Piano</part-name></score-part></part-list><part id="P1">
            <measure number="1"><attributes><divisions>4</divisions><key><fifths>-2</fifths></key><time><beats>3</beats><beat-type>4</beat-type></time><staves>2</staves></attributes>
            <note><pitch><step>B</step><alter>-1</alter><octave>4</octave></pitch><duration>8</duration><type>half</type><staff>1</staff><tie type="start"/></note>
            <note><rest/><duration>4</duration><type>quarter</type><staff>1</staff></note>
            <backup><duration>12</duration></backup><note><rest measure="yes"/><duration>12</duration><staff>2</staff></note></measure>
            <measure number="2"><note><pitch><step>B</step><alter>-1</alter><octave>4</octave></pitch><duration>8</duration><type>half</type><staff>1</staff><tie type="stop"/></note>
            <note><pitch><step>B</step><octave>4</octave></pitch><duration>4</duration><type>quarter</type><staff>1</staff></note>
            <backup><duration>12</duration></backup><note><rest measure="yes"/><duration>12</duration><staff>2</staff></note></measure>
            <measure number="3"><attributes><key><fifths>1</fifths></key><time><beats>2</beats><beat-type>4</beat-type></time></attributes>
            <note><pitch><step>F</step><alter>1</alter><octave>4</octave></pitch><duration>8</duration><type>half</type><staff>1</staff></note>
            <backup><duration>8</duration></backup><note><rest measure="yes"/><duration>8</duration><staff>2</staff></note></measure>
            </part></score-partwise>
            """),"notation.musicxml");
        test("Bravura clefs, key signatures, meter and scrolling notes occupy separate columns", () =>
        {
            foreach (var width in new[] { 320, 360, 640, 960 })
            foreach (var density in new[] { 1f, 2.75f })
            foreach (var step in new[] { 2f, 6f, 12f, 30f })
            foreach (var symbol in new[] { 3f, 12f, 30f })
            foreach (var fifths in Enumerable.Range(-7, 15))
            foreach (var digits in new[] { 0, 1, 2 })
            {
                var header = StaffHeaderLayout.Fit(width * density, density, step * density, symbol * density, Math.Abs(fifths), digits);
                var unit = header.Unit;
                check(unit > 0 && unit <= step * density, "Header fits without enlarging the staff");
                // Bravura bounding boxes in half staff spaces, using the wider of the two clefs.
                var right = header.ClefX + 5.472f * unit;
                for (var i = 0; i < Math.Abs(fifths); i++)
                {
                    check(header.SignX(i) - right > (i == 0 ? 1f : .4f) * unit, "Gap before each sharp or flat");
                    right = header.SignX(i) + (fifths > 0 ? 1.992f : 1.808f) * unit;
                }
                for (var i = 0; i < digits; i++)
                {
                    var center = header.DigitCenter(i, digits);
                    check(center - 1.88f * unit > right, "Meter clears the key signature and preceding digits");
                    right = center + 1.88f * unit;
                }
                check(header.MusicLeft > right && header.MusicLeft <= width * density * .5f + .001f, "Clipping protects the header");
                check(header.Cursor - header.AccidentalBarInset > header.MusicLeft, "First barline fits after the meter");
                check(header.AccidentalBarInset > 4.288f * symbol * density && header.BarInset > 1.688f * symbol * density,
                    "The first whole note and its accidental clear the barline");
                check(header.Cursor + 1.688f * symbol * density < width * density, "The first note is visible");
            }
        });
        test("Changing note size keeps the clef, flats and compound meter aligned", () =>
        {
            var small = StaffHeaderLayout.Fit(360, 1, 12, 4, 5, 2);
            var big = StaffHeaderLayout.Fit(360, 1, 12, 30, 5, 2);
            check(small.Unit == big.Unit && small.ClefX == big.ClefX && small.SignX(4) == big.SignX(4)
                && small.MeterCenter == big.MeterCenter && small.MusicLeft == big.MusicLeft, "Header is independent of note size");
            check(big.DigitCenter(0, 1) == (big.DigitCenter(0, 2) + big.DigitCenter(1, 2)) / 2, "Center 8 below 12");
        });
        test("MusicXML retains written spelling rests signatures and tied heads separately from playback",()=>
        {
            var score=Import();var notation=score.Notation!;
            check(score.Notes.Count==3 && notation.Notes.Count==4,"Two heads produce one playback note");
            check(notation.Notes[0].DiatonicPitch==34 && notation.Notes[0].Alter==-1,"B-flat spelled as B-flat");
            check(notation.Notes[0].TieStart && notation.Notes[1].TieStop,"Written tie endpoints");
            check(notation.Rests.Count==4 && notation.Rests.Count(r=>r.WholeMeasure)==3,"Pitched staff rests retained");
            check(notation.Measures.Count==6 && notation.Measures[0].Fifths==-2 && notation.Measures[^1].Fifths==1,"Key changes on both staves");
            check(notation.Measures[^1].Beats==2 && notation.Measures[^1].BeatType==4,"Meter change");
            var acc=ScoreNotation.Accidentals(notation.Notes,notation.Measures);
            check(acc[0]==null && acc[1]==null && acc[2]==0 && acc[3]==null,"Key accidentals omitted and cancellation shown");
        });
        test("Written notation survives library roundtrip and section extraction",()=>
        {
            var score=JsonSerializer.Deserialize<Score>(JsonSerializer.Serialize(Import()))!;
            var section=PracticeSection.FromMeasures(score,2,2).Extract(score);
            check(section.Notation!.Measures.All(m=>m.Number==2 && m.Beat==0 && m.Fifths==-2),"Original bar numbers and inherited key");
            check(section.Notation.Notes.Count==2 && !section.Notation.Notes[0].TieStop,"Section starts with a fresh attack");
            check(section.Notation.Rests.Single().Beat==0 && section.Notation.Rests.Single().Duration==3,"Rest rebased");
            check(section.Notation.Notes[0].Note.Duration==2 && section.Length==3,"Written duration and section length");
        });
        test("MuseScore preserves native flats key signatures and dotted rests",()=>
        {
            var xml="""
                <museScore version="4.40"><Score><Part><Staff id="1"/><trackName>Piano</trackName><Instrument id="piano"/></Part>
                <Staff id="1"><Measure><voice><TimeSig><sigN>3</sigN><sigD>4</sigD></TimeSig><KeySig><accidental>-2</accidental></KeySig>
                <Chord><durationType>quarter</durationType><dots>1</dots><Note><pitch>70</pitch><tpc>12</tpc></Note></Chord>
                <Rest><durationType>quarter</durationType><dots>1</dots></Rest></voice></Measure></Staff></Score></museScore>
                """;
            var score=ScoreImporter.Parse(Encoding.UTF8.GetBytes(xml),"flat.mscx");
            check(score.Notation!.Notes.Single().DiatonicPitch==34 && score.Notation.Notes.Single().Alter==-1,"TPC B-flat");
            check(score.Notation.Measures.Single().Fifths==-2 && score.Notation.Measures.Single().Beats==3,"Native signatures");
            check(score.Notation.Rests.Single().Duration==1.5 && score.Notation.Rests.Single().DisplayDuration==1.5,"Dotted rest");
        });
        test("Accidentals reset at bars and respect octaves",()=>
        {
            WrittenNote W(int pitch,double beat,int step,int alter)=>new(new(pitch,beat,.5,Hand.Right,"P",1,"1"),step,alter);
            WrittenNote[] notes=[W(61,0,28,1),W(61,.5,28,1),W(60,1,28,0),W(73,2,35,1),W(61,4,28,1)];
            WrittenMeasure[] bars=[new(0,4,1,4,4,0,"P",1),new(4,4,2,4,4,0,"P",1)];
            check(ScoreNotation.Accidentals(notes,bars).SequenceEqual(new int?[]{1,null,0,1,1}),"Chromatic state per octave and bar");
        });
        test("Hand corrections also update tied written segments",()=>
        {
            var corrected=HandAssignment.Assign(Import(),null,Hand.Left,0,1,70,70);
            check(corrected.Notation!.Notes.Take(2).All(w=>w.Note.Hand==Hand.Left),"Both heads follow the corrected sustained playback note");
        });
    }
}
