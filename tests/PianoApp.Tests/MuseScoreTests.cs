using System.IO.Compression;
using System.Text;
using PianoApp.Core;

static class MuseScoreTests
{
    public static void Run(Action<string,Action> test, Action<bool,string> check, Action<Action> reject)
    {
        string chord(int pitch, string duration = "quarter", string extra = "", string tie = "") =>
            $"<Chord><durationType>{duration}</durationType>{extra}<Note><pitch>{pitch}</pitch>{tie}</Note></Chord>";
        string wrap(string staff, string version = "4.40") => $"<museScore version='{version}'><Score><Part><Staff id='1'/><trackName>Piano</trackName><Instrument id='piano'/></Part><Staff id='1'>{staff}</Staff></Score></museScore>";
        Score parse(string xml, string name = "Example.mscx") => ScoreImporter.Parse(Encoding.UTF8.GetBytes(xml),name);
        byte[] zip(string xml, bool manifest = true, string path = "score.mscx")
        {
            using var bytes = new MemoryStream();
            using (var archive = new ZipArchive(bytes,ZipArchiveMode.Create,true))
            {
                using (var writer = new StreamWriter(archive.CreateEntry(path).Open())) writer.Write(xml);
                if (manifest)
                    using (var writer = new StreamWriter(archive.CreateEntry("META-INF/container.xml").Open()))
                        writer.Write($"<container><rootfiles><rootfile full-path='{path}'/></rootfiles></container>");
            }
            return bytes.ToArray();
        }
        test("MuseScore compressed and plain import retain piano hands and ignore vocal part", () =>
        {
            var xml = """
                <museScore version="4.40"><Score><metaTag name="workTitle">Piano test</metaTag>
                <Part><Staff id="1"/><trackName>Voice</trackName></Part>
                <Part><Staff id="2"/><Staff id="3"/><trackName>Grand Piano</trackName><Instrument id="piano"/></Part>
                <Staff id="1"><Measure><voice><Chord><durationType>whole</durationType><Note><pitch>80</pitch></Note></Chord></voice></Measure></Staff>
                <Staff id="2"><Measure><voice><TimeSig><sigN>3</sigN><sigD>4</sigD></TimeSig><Tempo><tempo>1.5</tempo></Tempo>
                <Chord><durationType>half</durationType><dots>1</dots><Note><pitch>48</pitch></Note><Note><pitch>55</pitch></Note></Chord></voice></Measure></Staff>
                <Staff id="3"><Measure><voice><Chord><durationType>half</durationType><Note><pitch>72</pitch></Note></Chord><Rest><durationType>quarter</durationType></Rest></voice></Measure></Staff>
                </Score></museScore>
                """;
            foreach(var result in new[]{ parse(xml), ScoreImporter.Parse(zip(xml,true,"Scores/piano.mscx"),"Piano.MSCZ"), ScoreImporter.Parse(zip(xml,false),"Piano.mscz") })
            {
                check(result.Title=="Piano test" && result.Tempo==90 && result.Length==3,"Metadata and meter");
                check(result.Notes.Count==3 && result.Notes.Where(n=>n.Pitch<60).All(n=>n.Hand==Hand.Right),"Low right-hand notes preserved; voice excluded");
                check(result.Notes.Single(n=>n.Pitch==72).Hand==Hand.Left,"High left hand follows staff");
                check(result.Notes.First().Duration==3,"Dotted chord");
            }
        });
        test("MuseScore pickup changing meter voices and triplets retain timing", () =>
        {
            var xml=wrap($"<Measure len='1/4'><voice>{chord(60)}</voice></Measure>"
                +$"<Measure><voice><TimeSig><sigN>3</sigN><sigD>4</sigD></TimeSig><Tuplet><normalNotes>2</normalNotes><actualNotes>3</actualNotes></Tuplet>{chord(62,"eighth")}{chord(64,"eighth")}{chord(65,"eighth")}<endTuplet/><Rest><durationType>half</durationType></Rest></voice>"
                +$"<voice><location><fractions>1/4</fractions></location>{chord(67,"half")}</voice></Measure>");
            var result=parse(xml);
            check(result.MeasureStarts!.SequenceEqual(new[]{0d,1d}) && result.Length==4,"Pickup and meter");
            var triplets=result.Notes.Where(n=>n.Pitch is 62 or 64 or 65).ToArray();
            check(triplets.All(n=>Math.Abs(n.Duration-1d/3)<1e-6) && Math.Abs(triplets[2].Beat-5d/3)<1e-6,"Triplet rhythm");
            check(result.Notes.Single(n=>n.Pitch==67).Beat==2 && result.Notes.Single(n=>n.Pitch==67).Voice=="2","Independent second voice");
        });
        test("MuseScore ties cross bars without merging repeated attacks", () =>
        {
            var outgoing="<Spanner type='Tie'><Tie/><next><location><measures>1</measures><fractions>0/1</fractions></location></next></Spanner>";
            var incoming="<Spanner type='Tie'><prev><location><measures>-1</measures><fractions>0/1</fractions></location></prev></Spanner>";
            var xml=wrap($"<Measure><voice>{chord(60,"whole",tie:outgoing)}</voice></Measure>"
                +$"<Measure><voice>{chord(60,"half",tie:incoming)}{chord(60,"half")}</voice></Measure>","3.01");
            var result=parse(xml);
            check(result.Notes.Count==2 && result.Notes[0].Duration==6 && result.Notes[1].Beat==6,"Tie extends first attack only");
        });
        test("MuseScore 1.3 archive preserves flat staves tuplets ties and legacy signatures", () =>
        {
            var xml = """
                <museScore version="1.14"><Division>480</Division>
                <Part><Staff><keylist><key tick="0" idx="-1"/></keylist></Staff><Staff/>
                <Instrument><trackName>Piano</trackName></Instrument></Part>
                <Staff id="1"><Measure><KeySig><subtype>15</subtype><tick>0</tick></KeySig>
                <TimeSig><nom1>4</nom1><den>4</den></TimeSig><Tempo><tempo>1.5</tempo></Tempo>
                <Tuplet id="7"><normalNotes>2</normalNotes><actualNotes>3</actualNotes></Tuplet>
                <Chord><Tuplet>7</Tuplet><durationType>quarter</durationType><Note><pitch>58</pitch><tpc>12</tpc></Note></Chord>
                </Measure></Staff></museScore>
                """;
            // Build independent groups and a tie crossing a bar, as in old MuseScore files.
            xml = xml.Replace("</Measure></Staff></museScore>",
                "<Chord><Tuplet>7</Tuplet><durationType>quarter</durationType><Note><pitch>60</pitch></Note></Chord>"
                + "<Chord><Tuplet>7</Tuplet><durationType>quarter</durationType><Note><pitch>62</pitch></Note></Chord>"
                + "<Rest><durationType>half</durationType></Rest></Measure></Staff>"
                + "<Staff id='2'><Measure>"+chord(72,"whole",tie:"<Tie/>")+"</Measure><Measure>"
                +chord(72,"half")+chord(72,"half")+"</Measure></Staff></museScore>");
            var result = ScoreImporter.Parse(zip(xml),"Legacy.mscz");
            check(result.Tempo==90 && result.Length==8 && result.Notes.Count==5,"Legacy metadata and tied attacks");
            check(result.Notes.Where(n=>n.Hand==Hand.Right).All(n=>Math.Abs(n.Duration-2d/3)<1e-6),"Referenced triplets");
            check(result.Notes.First(n=>n.Hand==Hand.Left).Duration==6,"Tie spans bars despite high left-hand pitch");
            check(result.Notation!.Measures.First().Fifths==-1 && result.Notation.Notes.Count==6,"Legacy key and written tie heads");
            check(result.Notation.Notes.Any(n=>n.TieStart) && result.Notation.Notes.Any(n=>n.TieStop),"Written tie endpoints");
            reject(()=>parse(xml.Replace("<Tuplet>7</Tuplet>","<Tuplet>99</Tuplet>")));
        });
        test("MuseScore 2.06 archive retains pickup, tick positions, triplets and identified ties", () =>
        {
            var xml = $"""
                <museScore version="2.06"><Score><Division>480</Division>
                <metaTag name="workTitle">Older piano score</metaTag>
                <Part><Staff id="1"/><Staff id="2"><defaultClef>F</defaultClef></Staff>
                <trackName>Piano</trackName><Instrument><instrumentId>keyboard.piano</instrumentId></Instrument></Part>
                <Staff id="1">
                  <Measure len="1/8"><TimeSig><sigN>4</sigN><sigD>4</sigD></TimeSig><Tempo><tempo>2</tempo></Tempo>{chord(72,"eighth")}</Measure>
                  <Measure>
                    {chord(60,"half")}<tick>720</tick><Harmony/><tick>1200</tick>
                    <Tuplet id="1"><normalNotes>2</normalNotes><actualNotes>3</actualNotes></Tuplet>
                    {chord(62,"eighth","<Tuplet>1</Tuplet>")}{chord(63,"eighth","<Tuplet>1</Tuplet>")}{chord(65,"eighth","<Tuplet>1</Tuplet>")}
                    {chord(64,tie:"<Tie id='2'/>")}
                  </Measure>
                  <Measure>
                    {chord(64,"half",tie:"<endSpanner id='9'/><endSpanner id='2'/>")}{chord(64,"half")}
                    <move>1/2</move>{chord(67,extra:"<track>1</track>")}
                  </Measure>
                </Staff>
                <Staff id="2">
                  <Measure len="1/8"><Rest><durationType>eighth</durationType></Rest></Measure>
                  <Measure>{chord(48,"whole")}</Measure><Measure>{chord(50,"whole")}</Measure>
                </Staff>
                </Score></museScore>
                """;
            var result = ScoreImporter.Parse(zip(xml), "Older.mscz");
            check(result.Title == "Older piano score" && result.Tempo == 120, "MuseScore 2.06 metadata");
            check(result.MeasureStarts!.SequenceEqual(new[] { 0d, .5, 4.5 }) && result.Length == 8.5, "Pickup and measure lengths");
            var triplets = result.Notes.Where(n => n.Pitch is 62 or 63 or 65).ToArray();
            check(triplets.Length == 3 && triplets[0].Beat == 2.5 && triplets.All(n => Math.Abs(n.Duration - 1d/3) < 1e-6), "Tick repositioning and referenced triplet");
            var tied = result.Notes.Where(n => n.Pitch == 64).ToArray();
            check(tied.Length == 2 && Math.Abs(tied[0].Beat - 3.5) < 1e-6
                && Math.Abs(tied[0].Duration - 3) < 1e-6 && tied[1].Beat == 6.5, "Tie by ID preserves the following attack");
            check(result.Notation!.Notes.Count(n => n.TieStart) == 1 && result.Notation.Notes.Count(n => n.TieStop) == 1, "Written tie endpoints");
            check(result.Notes.Single(n => n.Pitch == 67) is { Beat: 6.5, Voice: "2", Hand: Hand.Right }, "Relative move and voice track");
            check(result.Notes.Count(n => n.Hand == Hand.Left) == 2, "Both piano staves retained");
        });
        test("MuseScore rejects unsupported versions malformed rhythm and oversized archive content", () =>
        {
            reject(()=>parse(wrap("<Measure/>","2.99")));
            reject(()=>parse(wrap($"<Measure><voice>{chord(60,"mystery")}</voice></Measure>")));
            reject(()=>parse(wrap($"<Measure><voice><Tuplet><normalNotes>2</normalNotes><actualNotes>0</actualNotes></Tuplet>{chord(60)}</voice></Measure>")));
            reject(()=>parse(wrap("<Measure><voice><MeasureRepeat/></voice></Measure>")));
            reject(()=>ScoreImporter.Parse(zip(new string(' ',ScoreImporter.MaxBytes+1)),"Large.mscz"));
            reject(()=>parse(wrap($"<Measure><voice>{chord(130)}</voice></Measure>")));
        });
    }
}
