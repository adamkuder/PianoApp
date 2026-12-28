using PianoApp.Core;
using PianoApp.Mobile;
using System.IO.Compression;
using System.Text;

var passed = 0;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
void Test(string name, Action run) { run(); passed++; Console.WriteLine("PASS " + name); }
void Reject(Action run)
{
    try { run(); } catch (FormatException) { return; }
    throw new Exception("Expected FormatException");
}
Score Single() => new("Test", [new(60, 0, 1, Hand.Right)]);

Test("Virtual Piano keys, chords, fast sequences and rests", () =>
{
    var score = VirtualPianoImporter.Parse("1 ! t [yui] - {op}", "Test");
    Check(score.Notes[0].Pitch == 36 && score.Notes[1].Pitch == 37 && score.Notes[2].Pitch == 60, "Pitches");
    Check(score.Notes[3].Beat == score.Notes[5].Beat, "Chord");
    Check(score.Notes[^1].Duration == .25 && score.Notes[^1].Beat == 2.75, "Timing");
    Check(score.Notes[0].Hand == Hand.Left && score.Notes[2].Hand == Hand.Right, "Hands");
});
Test("Virtual Piano rejects malformed input", () =>
{
    foreach (var text in new[] { "", "[]", "[ab", "{ab", "abc}", "abc~", "???", "https://playpianosheets.com" })
        Reject(() => VirtualPianoImporter.Parse(text, "Invalid"));
});
Test("Wait mode ignores time and requires right pitch", () =>
{
    var session = new PracticeSession(Single(), Hand.Both, PracticeMode.Wait, 80);
    session.Tick(10); session.Press(61);
    Check(!session.Finished && session.Wrong == 1 && session.Beat == 0, "Wait/wrong");
    session.Press(60); Check(session.Finished && session.Correct == 1, "Advance");
});
Test("Wait chords require simultaneous keys and allow retry", () =>
{
    var score = new Score("Chord", [new(60, 0, 1, Hand.Right), new(64, 0, 1, Hand.Right)]);
    var session = new PracticeSession(score, Hand.Both, PracticeMode.Wait, 80);
    session.Press(60); session.Release(60); session.Press(64);
    Check(!session.Finished, "Sequential notes must not complete chord");
    session.Press(60); Check(session.Finished && session.Correct == 2, "Retry chord");
});
Test("Repeated note needs release", () =>
{
    var score = new Score("Repeat", [new(60, 0, 1, Hand.Right), new(60, 1, 1, Hand.Right)]);
    var session = new PracticeSession(score, Hand.Both, PracticeMode.Wait, 80);
    session.Press(60); session.Press(60); Check(!session.Finished, "Held note repeated");
    session.Release(60); session.Press(60); Check(session.Finished, "Rearticulation");
});
Test("Held-key feedback follows the attack that was actually hit", () =>
{
    var session = new PracticeSession(new Score("Repeated keys", [
        new Note(60, 0, 1, Hand.Right), new Note(64, 0, 1, Hand.Right), new Note(60, 2, 1, Hand.Right)
    ]), Hand.Both, PracticeMode.Flow, 60, countIn: false);

    session.Press(60);
    session.Press(64);
    session.Press(61);
    Check(session.HeldHitIndex(60) == 0 && session.HeldHitIndex(64) == 1, "Each chord key keeps its own accepted attack");
    Check(session.Held.Contains(61) && session.HeldHitIndex(61) == -1, "A wrong key is held without a hit");

    session.Release(60);
    session.Tick(1);
    session.Press(60);
    Check(session.WasHit(0) && session.HeldHitIndex(60) == -1, "An early repeat does not inherit the previous hit");

    session.ClearHeld();
    Check(session.Held.Count == 0 && session.HeldHitIndex(64) == -1 && session.WasHit(1), "Clearing keys preserves score hits");
    session.Tick(1);
    session.Press(60);
    Check(session.HeldHitIndex(60) == 2, "A correct repeat highlights the new attack");
});
Test("Hand selection and empty hand", () =>
{
    var session = new PracticeSession(Score.Demo(), Hand.Left, PracticeMode.Wait, 80);
    Check(session.Notes.Count == 16 && session.Notes.All(n => n.Hand == Hand.Left), "Filter");
    Check(new PracticeSession(Single(), Hand.Left, PracticeMode.Wait, 80).Finished, "Empty hand");
});
PlaybackStartTests.Run(Test, Check);
MeasureRetryTests.Run(Test, Check);
Test("Rhythm count-in and early hit", () =>
{
    var session = new PracticeSession(Single(), Hand.Both, PracticeMode.Rhythm, 60);
    session.Tick(3.9); session.Press(60);
    Check(session.Correct == 1 && Math.Abs(session.LastOffsetMs + 100) < .001, "Early hit");
    session.Tick(2); Check(session.Finished && session.Missed == 0, "Finished");
});
Test("Flow never waits and counts missed notes once", () =>
{
    var session = new PracticeSession(Single(), Hand.Both, PracticeMode.Flow, 60);
    session.Tick(4.3); session.Press(60); session.Tick(2);
    Check(session.Correct == 0 && session.Missed == 1 && session.Wrong == 1 && session.Finished, "Flow");
});
Test("MIDI stream split packets, realtime and running status", () =>
{
    var events = new List<(int, bool)>();
    var decoder = new MidiDecoder((pitch, on) => events.Add((pitch, on)));
    decoder.Feed([0x90, 60]); decoder.Feed([0xf8, 100, 64, 90, 60, 0, 0x80, 64, 60]);
    Check(events.SequenceEqual(new[] { (60, true), (64, true), (60, false), (64, false) }), "Events");
});
Test("MIDI SysEx and all-notes-off", () =>
{
    var events = 0; var resets = 0;
    var decoder = new MidiDecoder((_, _) => events++, () => resets++);
    decoder.Feed([0xf0, 1, 2, 0xf8, 3, 0xf7, 0xb0, 123, 0, 0xc0, 5, 0x90, 60, 1]);
    Check(events == 1 && resets == 1, "System/controller");
});

const string xml = """
<?xml version="1.0"?>
<!DOCTYPE score-partwise PUBLIC "-//Recordare//DTD MusicXML 4.0 Partwise//EN" "http://www.musicxml.org/dtds/partwise.dtd">
<score-partwise version="4.0"><work><work-title>Test XML</work-title></work><part-list/><part id="P1">
<measure number="1"><attributes><divisions>2</divisions><time><beats>4</beats><beat-type>4</beat-type></time></attributes>
<direction><sound tempo="96"/></direction>
<note><pitch><step>C</step><octave>4</octave></pitch><duration>8</duration><tie type="start"/><staff>1</staff></note>
<note><chord/><pitch><step>E</step><octave>4</octave></pitch><duration>8</duration><staff>1</staff></note>
<backup><duration>8</duration></backup>
<note><pitch><step>C</step><octave>3</octave></pitch><duration>4</duration><staff>2</staff></note>
<note><rest/><duration>4</duration><staff>2</staff></note></measure>
<measure number="2"><note><pitch><step>C</step><octave>4</octave></pitch><duration>2</duration><tie type="stop"/><staff>1</staff></note>
<note><pitch><step>F</step><alter>1</alter><octave>4</octave></pitch><duration>2</duration><staff>1</staff></note></measure>
</part></score-partwise>
""";
Test("MusicXML voices, chords, rests, ties and accidentals", () =>
{
    var score = ScoreImporter.Parse(Encoding.UTF8.GetBytes(xml), "test.musicxml");
    Check(score.Title == "Test XML" && score.Tempo == 96 && score.Notes.Count == 4, "Metadata");
    Check(score.Notes.Single(n => n.Pitch == 60).Duration == 5, "Tie");
    Check(score.Notes.Single(n => n.Pitch == 48).Beat == 0 && score.Notes.Single(n => n.Pitch == 48).Hand == Hand.Left, "Backup");
    Check(score.Notes.Single(n => n.Pitch == 66).Beat == 5, "Accidental");
});
Test("MXL container rootfile", () =>
{
    using var memory = new MemoryStream();
    using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
    {
        using (var writer = new StreamWriter(zip.CreateEntry("META-INF/container.xml").Open()))
            writer.Write("<container><rootfiles><rootfile full-path='score.xml'/></rootfiles></container>");
        using (var writer = new StreamWriter(zip.CreateEntry("score.xml").Open())) writer.Write(xml);
    }
    Check(ScoreImporter.Parse(memory.ToArray(), "song.mxl").Notes.Count == 4, "MXL");
});
Test("XML does not resolve external entities", () =>
{
    var payload = "<!DOCTYPE x [<!ENTITY secret SYSTEM 'file:///not-readable'>]><score-partwise><work>&secret;</work></score-partwise>";
    try { ScoreImporter.Parse(Encoding.UTF8.GetBytes(payload), "bad.xml"); }
    catch (System.Xml.XmlException) { return; }
    throw new Exception("Entity was accepted");
});
Test("PDF conversion requirement", () => Reject(() => ScoreImporter.Parse("%PDF-1.7"u8.ToArray(), "song.pdf")));
Test("MIDI file running status, duration, tempo and hands", () =>
{
    byte[] bytes = [77,84,104,100,0,0,0,6,0,0,0,1,0,96,77,84,114,107,0,0,0,0,
        0,255,81,3,7,161,32, 0,144,48,100, 0,60,100, 96,128,48,0, 0,60,0, 0,255,47,0];
    bytes[21] = (byte)(bytes.Length - 22);
    var score = ScoreImporter.Parse(bytes, "test.mid");
    Check(score.Notes.Count == 2 && score.Tempo == 120, "Metadata");
    Check(score.Notes.All(n => n.Duration == 1 && n.Beat == 0), "Time");
    Check(score.Notes[0].Hand == Hand.Left && score.Notes[1].Hand == Hand.Right, "Hands");
});
Test("Pasted Unicode dashes behave like ASCII pauses", () =>
{
    var expected = VirtualPianoImporter.Parse("t-y--u---i", "ASCII");
    var actual = VirtualPianoImporter.Parse("\uFEFFt–y—‑u−‐‒i\u200B", "Unicode");
    Check(actual.Notes.SequenceEqual(expected.Notes), "Dash timing");
});
Test("Question markers preserve known chord notes and report omissions", () =>
{
    var expected = VirtualPianoImporter.Parse("[^d] [^] [dg^J]", "Known");
    var actual = VirtualPianoImporter.Parse("[^d?] [^?] [dg^J?]", "Markers");
    Check(actual.Notes.SequenceEqual(expected.Notes), "Chord pitches/timing changed");
    Check(actual.Notice.Contains("Pominięte znaki ?: 3"), "Missing import warning");
});
Test("Complete user sheet imports through paste and TXT routes", () =>
{
    var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "user-sheet.txt");
    var text = File.ReadAllText(path);
    var pasted = VirtualPianoImporter.Parse(text, "User sheet");
    var file = ScoreImporter.Parse(File.ReadAllBytes(path), "user-sheet.txt");
    Check(pasted.Notes.Count > 1500, "Unexpectedly short sheet");
    Check(file.Notes.SequenceEqual(pasted.Notes), "File and paste differ");
    Check(pasted.Notes.All(n => n.Pitch is >= 36 and <= 96 && n.Duration > 0), "Invalid note");
    Check(pasted.Notice.Contains("Pominięte znaki ?:"), "Missing marker warning");
    Console.WriteLine($"  Full sheet: {pasted.Notes.Count} notes, {pasted.Length} beats");
});
Test("Keyboard fits complete octaves and includes black boundary notes", () =>
{
    var range = KeyboardRange.ForNotes([new(37, 0, 1, Hand.Left), new(94, 1, 1, Hand.Right)]);
    Check(range == new KeyboardRange(36, 95), "Octave boundaries");
    Check(range.WhiteKeys.Length == 35, "White key count");
    foreach (var pitch in new[] { 37, 94 })
        Check(range.WhiteKeys.Contains(pitch - 1) && range.WhiteKeys.Contains(pitch + 1), "Black key has no neighbours");
    Check(KeyboardRange.ForNotes([new(60, 0, 1, Hand.Right)]) == new KeyboardRange(60, 71), "Single octave");
});
Test("Keyboard handles empty scores and MIDI extremes", () =>
{
    Check(KeyboardRange.ForNotes([]) == new KeyboardRange(60, 71), "Empty range");
    var range = KeyboardRange.ForNotes([new(0, 0, 1, Hand.Left), new(127, 0, 1, Hand.Right)]);
    Check(range.First == 0 && range.Last == 127 && range.WhiteKeys.Last() == 127, "MIDI range");
});
Test("Hold time follows tempo and progress is bounded", () =>
{
    var guide = new HoldGuide();
    guide.Start(60, 2, 120);
    guide.Tick(.25);
    Check(guide.Active[60].RequiredSeconds == 1 && guide.Active[60].Progress == .25, "Tempo conversion");
    guide.Start(60, 2, 120);
    Check(guide.Active[60].Progress == .25, "Repeated note-on restarted countdown");
    guide.Tick(2);
    Check(guide.Active[60].Progress == 1 && !guide.HasPending, "Completion clamp");
    guide.Release(60);
    Check(guide.Active.Count == 0 && guide.LastRelease?.RemainingSeconds == 0, "Release");
});
Test("Chord durations are independent and early release is reported", () =>
{
    var guide = new HoldGuide();
    guide.Start(48, 4, 60);
    guide.Start(60, 1, 60);
    guide.Tick(.5);
    guide.Release(60);
    Check(guide.LastRelease?.RemainingSeconds == .5, "Early release");
    Check(guide.Active[48].RemainingSeconds == 3.5, "Other voice changed");
    guide.Start(62, 1, 60);
    guide.Tick(.5);
    Check(guide.Active[48].RemainingSeconds == 3 && guide.Active[62].RemainingSeconds == .5, "Overlapping voices");
    guide.Clear();
    Check(!guide.HasPending && guide.Active.Count == 0 && guide.LastRelease == null, "Reset/disconnect");
});
Test("User sheet fits the displayed keyboard range", () =>
{
    var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "user-sheet.txt"));
    var score = VirtualPianoImporter.Parse(text, "User sheet");
    var range = KeyboardRange.ForNotes(score.Notes);
    Check(score.Notes.All(n => n.Pitch >= range.First && n.Pitch <= range.Last), "Clipped key");
    Check(range.First < 48 || range.Last > 72, "Regression fixture must exceed old fixed range");
});
Test("Sliding the keyboard keeps full-size keys and the note strike line aligned", () =>
{
    var note = new Note(60, 2, 1, Hand.Right);
    foreach (var progress in new[] { 0f, .25f, .5f, 1f, .75f, .2f, 0f })
    {
        var frame = KeyboardFrame.At(300, 70, progress);
        Check(frame.Top == 300 - 70 * progress, "Keyboard travel");
        Check(frame.Bottom(false) - frame.Top == 70 && frame.Bottom(true) - frame.Top == 42, "Key stretched");
        Check(PianoLayout.NoteBounds(note, 2, frame.Top, frame.Top / 5).Bottom == frame.Top, "Misaligned onset");
    }
});
Test("Falling note lanes align with every piano key", () =>
{
    var keys = PianoLayout.Create(new KeyboardRange(36, 95));
    Check(keys.Count == 60 && keys.Select(k => k.Pitch).Distinct().Count() == 60, "Missing lane");
    Check(keys.All(k => k.Left >= 0 && k.Left + k.Width <= 1.000001), "Key outside screen");
    var c = keys.Single(k => k.Pitch == 60);
    var sharp = keys.Single(k => k.Pitch == 61);
    Check(Math.Abs(sharp.Left + sharp.Width / 2 - (c.Left + c.Width)) < .000001, "Black key not centered on white boundary");
});
Test("Notes fall downward and their tails encode duration", () =>
{
    var note = new Note(60, 2, 1, Hand.Right);
    var before = PianoLayout.NoteBounds(note, 1, 250, 40);
    var onset = PianoLayout.NoteBounds(note, 2, 250, 40);
    var held = PianoLayout.NoteBounds(note, 2.5, 250, 40);
    Check(before.Bottom == 210 && onset.Bottom == 250 && held.Top == 230, "Vertical motion");
    Check(onset.Bottom - onset.Top == 40, "Duration length");
});
Test("Wait-mode timeline advances smoothly and stops at next note", () =>
{
    var score = new Score("Two notes", [new(60, 0, 1, Hand.Right), new(62, 2, 1, Hand.Right)]);
    var session = new PracticeSession(score, Hand.Both, PracticeMode.Wait, 60);
    var timeline = new FallingTimeline();
    timeline.Reset(session);
    session.Press(60);
    Check(timeline.Beat == 0 && session.TargetBeat == 2, "Timeline jumped on press");
    timeline.Advance(.25, session);
    Check(timeline.Beat == .25, "No gradual movement");
    timeline.Advance(10, session);
    Check(timeline.Beat == 2 && !session.Finished, "Must wait at next key");
});
Test("Seeking restarts scoring at chosen onset and permits rewind", () =>
{
    var score = Score.Demo();
    var later = new PracticeSession(score, Hand.Right, PracticeMode.Flow, 60, 8, countIn: false);
    Check(later.Beat == 8 && later.Notes.Count == 8, "Seek position/count");
    later.Press(score.Notes.First(n => n.Hand == Hand.Right && n.Beat == 8).Pitch);
    Check(later.Correct == 1, "Cannot play selected onset");
    later.Tick(.1);
    Check(later.Missed == 0 && Math.Abs(later.Beat - 8.1) < .000001, "Earlier notes counted as missed");
    var rewind = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60, 2, countIn: false);
    Check(rewind.Beat == 2 && rewind.Correct == 0 && rewind.Notes.Count == 14, "Rewind failed");
});
Test("Hold tail retains the assigned hand color", () =>
{
    var holds = new HoldGuide();
    holds.Start(72, 2, 60, Hand.Left);
    holds.Tick(.5);
    Check(holds.Active[72].Hand == Hand.Left && holds.Active[72].RemainingSeconds == 1.5, "Hand was inferred from pitch");
});
Test("Scrubbing resumes playback without another Start", () =>
{
    var scrub = new ScrubPlayback();
    scrub.Begin(true);
    scrub.Begin(false);
    Check(scrub.Active && scrub.End(), "Playback state lost during repeated seek events");
    Check(!scrub.Active && !scrub.End(), "Resume happened twice");
});
Test("Scrubbing preserves manual pause and never resumes after leaving app", () =>
{
    var scrub = new ScrubPlayback();
    scrub.Begin(false);
    Check(!scrub.End(), "Paused player resumed unexpectedly");
    scrub.Begin(true);
    scrub.Cancel();
    Check(!scrub.End(), "Playback resumed after lifecycle cancellation");
});
Test("Browsing the staff preserves the playback timeline and scored notes", () =>
{
    var score = Score.Demo();
    var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60, countIn: false);
    var timeline = new FallingTimeline();
    timeline.Reset(session);
    session.Press(60);
    timeline.Advance(1, session);
    var viewport = new StaffViewport();

    viewport.Scroll(-.75, timeline.Beat, score.Length);
    Check(viewport.IsBrowsing && viewport.GetBeat(timeline.Beat) == .25, "Browsing starts from the current playback beat");
    Check(timeline.Beat == 1 && session.TargetBeat == 1 && session.WasHit(0), "Browsing preserves position, target and hit history");

    session.Press(62);
    timeline.Advance(1, session);
    Check(timeline.Beat == 2 && viewport.GetBeat(timeline.Beat) == .25, "Playback advances while the preview stays in place");
    viewport.FollowPlayback();
    Check(!viewport.IsBrowsing && viewport.GetBeat(timeline.Beat) == 2 && session.WasHit(1), "Following catches up to playback without restarting it");
});
Test("Staff browsing clamps to the score and can reverse direction at an edge", () =>
{
    var viewport = new StaffViewport();
    viewport.Scroll(-1, 0, 8);
    Check(!viewport.IsBrowsing, "Dragging before the start does not stop following");
    viewport.Scroll(20, 2, 8);
    Check(viewport.GetBeat(2) == 8, "The preview stops at the end of the score");
    viewport.Scroll(-.5, 2, 8);
    Check(viewport.GetBeat(2) == 7.5, "The next drag can immediately reverse direction");
    viewport.Scroll(-20, 2, 8);
    Check(viewport.GetBeat(2) == 0, "The preview stops at the beginning of the score");
});
Test("Staff positions match treble and bass lines and middle C ledger", () =>
{
    Check(StaffNotation.StaffStep(64, Hand.Right) == 0, "Treble bottom line E4");
    Check(StaffNotation.StaffStep(60, Hand.Right) == -2, "Middle C ledger");
    Check(StaffNotation.StaffStep(43, Hand.Left) == 0, "Bass bottom line G2");
    Check(StaffNotation.StaffStep(60, Hand.Left) == 10, "Middle C above bass");
    Check(StaffNotation.StaffStep(61, Hand.Right) == StaffNotation.StaffStep(60, Hand.Right), "Sharp spelling");
});
Test("Staff note symbols represent durations and augmentation dots", () =>
{
    Check(StaffNotation.Rhythm(4) == (true, false, 0, false), "Whole note");
    Check(StaffNotation.Rhythm(2) == (true, true, 0, false), "Half note");
    Check(StaffNotation.Rhythm(1) == (false, true, 0, false), "Quarter note");
    Check(StaffNotation.Rhythm(.75) == (false, true, 1, true), "Dotted eighth");
    Check(StaffNotation.Rhythm(.25) == (false, true, 2, false), "Sixteenth");
});
Test("Staff line spacing and note symbol size scale independently", () =>
{
    var scale = new StaffViewScale(Notes: 1, Lines: 1, Spacing: 1);
    var largerNotes = scale with { Notes = 2 };
    var widerLines = scale with { Lines = 1.5f };
    Check(largerNotes.ApplyTo(4, 7) == (4f, 14f), "Larger notes keep the pitch positions of the compact staff");
    Check(widerLines.ApplyTo(4, 7) == (6f, 7f), "Wider staff lines keep the original symbol size");
    Check((scale with { Spacing = 2 }).ApplyTo(4, 7) == (4f, 7f), "Horizontal spacing keeps both vertical scales");
});
Test("Legacy staff zoom preserves line, symbol and horizontal scales", () =>
{
    Check(StaffViewScale.FromLegacy(2, 1.5f).Clamped() == new StaffViewScale(2, 2, 3), "Preserve old rendering scales");
    Check(StaffViewScale.FromLegacy(2.5f, 2).Clamped().Spacing == 5, "Preserve the widest previous horizontal spacing");
    Check(Math.Abs(StaffViewScale.FromLegacy(.6f, .6f).Clamped().Spacing - .36f) < .00001f, "Preserve the narrowest previous spacing");
});
Test("Bookmark restores a precise position inside a variable-meter loop", () =>
{
    var score = new Score("Meter", [new(60, 3, 1, Hand.Right), new(62, 5.5, 1, Hand.Right)],
        MeasureStarts: [0, 3, 5, 9], TotalBeats: 10);
    var view = new PracticeViewSettings(NoteDisplay.Staff, false, true, false, new(1.2f, .8f, 1.3f), new(.9f, 1, 1.5f));
    var bookmark = new PracticeBookmark(5.25, 5.5, Hand.Right, PracticeMode.Wait, 60, 2, 3, view, 123);
    var (loop, position, startBeat) = bookmark.Resolve(score);
    Check(loop is { Start: 3, End: 9 } && position == 2.25 && startBeat == 2.5, "Retain partial beats and the next wait target");
    var resumed = new PracticeSession(loop!.Extract(score), bookmark.Hand, bookmark.Mode, bookmark.Tempo, startBeat, countIn: false);
    Check(resumed.Notes.Single().Pitch == 62, "Do not repeat the earlier note");
    Check(bookmark.Measure(score) == 3 && (bookmark with { Beat = 9 }).Measure(score) == 3, "Loop end stays in the last selected measure");
    var noLongerAvailable = (bookmark with { LastMeasure = 99 }).Resolve(score);
    Check(noLongerAvailable.Section == null && noLongerAvailable.Position == 5.25, "Restore by absolute beat when the saved loop no longer fits");
});
Test("Playhead follows uneven measure boundaries, count-in and the last sustain", () =>
{
    var score = new Score("Meter", [], MeasureStarts: [0, 1, 4.5, 6], TotalBeats: 9);
    var measures = PracticeSection.Divide(score, 1);
    Check(PracticeSection.AtBeat(measures, -1) == null && PracticeSection.AtBeat([], 0) == null, "No highlight before the piece");
    Check(PracticeSection.AtBeat(measures, 0) == measures[0] && PracticeSection.AtBeat(measures, .99999) == measures[0], "Pickup");
    Check(PracticeSection.AtBeat(measures, 1) == measures[1] && PracticeSection.AtBeat(measures, 4.5) == measures[2], "New bar starts at its first beat");
    Check(PracticeSection.AtBeat(measures, 9.18) == measures[^1], "Hold last measure at end");
    var loop = PracticeSection.FromMeasures(score, 2, 3);
    var local = PracticeSection.Divide(loop.Extract(score), 1);
    Check(PracticeSection.AtBeat(local, 3.5)!.FirstMeasure + loop.FirstMeasure - 1 == 3, "Show absolute measure in a loop");
    Check(PracticeSection.AtBeat(PracticeSection.Divide(Score.Demo(), 1), 8)!.FirstMeasure == 3, "Four-beat fallback without metadata");
});
Test("Older saved views open with light paper and keep their original layout", () =>
{
    var view = new PracticeViewSettings(NoteDisplay.Bars, false, true, false, new(.7f, 1, .9f), new(1, 1.5f, 1));
    var json = System.Text.Json.JsonSerializer.SerializeToNode(view)!.AsObject();
    Check(json.Remove("NightMode"), "Create a pre-theme save");
    var restored = System.Text.Json.JsonSerializer.Deserialize<PracticeViewSettings>(json.ToJsonString());
    Check(restored == view && !restored.NightMode, "Old settings remain intact");
});
Test("Library backup round-trips same-title scores with independent practice and favorites", () =>
{
    var first = Single() with { LibraryId = "song-a" };
    var second = Single() with { LibraryId = "song-b" };
    var view = new PracticeViewSettings(NoteDisplay.Staff, true, false, true, new(1.2f, .8f, 1.3f), new(.9f, 1, 1.5f));
    var bookmark = new PracticeBookmark(.125, null, Hand.Right, PracticeMode.Flow, 60, 0, 0, view, 123);
    var snapshot = new LibraryBackup(1, DateTimeOffset.UnixEpoch, [first, second],
        new() { [first.LibraryId] = bookmark, [second.LibraryId] = bookmark with
            { Tempo = 90, Hand = Hand.Both, View = view with { NightMode = true } } }, [second.LibraryId]);
    var json = System.Text.Json.JsonSerializer.Serialize(snapshot);
    var restored = System.Text.Json.JsonSerializer.Deserialize<LibraryBackup>(json)!;
    Check(restored.Songs.Count == 2 && restored.Songs[0].Title == restored.Songs[1].Title, "Keep both same-title scores");
    Check(restored.Bookmarks[first.LibraryId] == bookmark && restored.Bookmarks[second.LibraryId].Tempo == 90, "Round-trip independent progress and view settings");
    Check(restored.Bookmarks[second.LibraryId].View.NightMode, "Independent night mode per song");
    Check(restored.Favorites.SequenceEqual([second.LibraryId]), "Keep the selected favorite by ID");
});
Test("Library search combines title matching with favorites keyed by song ID", () =>
{
    var first = Single() with { LibraryId = "a", Title = "Prélude" };
    var second = first with { LibraryId = "b" };
    var waltz = first with { LibraryId = "c", Title = "Walc" };
    Score[] songs = [first, second, waltz];
    Score[] Search(string term, LibraryFilter filter) =>
        LibraryCatalog.Select(songs, term, filter, song => song.LibraryId == "b", _ => 0);
    Check(Search("  PRELUDE ", LibraryFilter.All).SequenceEqual([first, second]), "Case, accents and surrounding whitespace");
    Check(Search("lud", LibraryFilter.Favorites).SequenceEqual([second]), "Only the starred copy");
    Check(Search("Walc", LibraryFilter.Favorites).Length == 0, "Empty results within a filter");
    Check(Search("", LibraryFilter.All).SequenceEqual(songs), "Reset filters without changing order");
});
Test("Recently played list uses actual timestamps and ignores untouched songs", () =>
{
    Score[] songs = Enumerable.Range(0, 4).Select(i => Single() with { LibraryId = i.ToString(), Title = i == 2 ? "Jazz" : "Fuga" }).ToArray();
    long[] played = [0, 20, 50, 30];
    Score[] Recent(string term) => LibraryCatalog.Select(songs, term, LibraryFilter.Recent,
        _ => false, item => played[int.Parse(item.LibraryId)]);
    Check(Recent("").SequenceEqual([songs[2], songs[3], songs[1]]), "Newest first");
    Check(Recent("fug").SequenceEqual([songs[3], songs[1]]), "Search inside recent songs");
    played[0] = 60;
    Check(Recent("")[0] == songs[0], "Return from gameplay updates recents");
});
Test("A course highlights the last unfinished lesson or the first outstanding lesson", () =>
{
    var view = new PracticeViewSettings(NoteDisplay.Staff, true, false, true, new(1, 1, 1), new(1, 1, 1));
    var bookmark = new PracticeBookmark(2, 2, Hand.Right, PracticeMode.Wait, 75, 0, 0, view, 25);
    var passed = new LessonProgress(PianoLessons.All[0], true, bookmark with { LastPlayed = 90 });
    var unplayed = new LessonProgress(PianoLessons.All[1], false, null);
    var failed = new LessonProgress(PianoLessons.All[2], false, bookmark with { Completed = true, LastPlayed = 80 });
    var earlier = new LessonProgress(PianoLessons.All[3], false, bookmark);
    var latest = new LessonProgress(PianoLessons.All[4], false, bookmark with { LastPlayed = 50 });
    Check(LessonProgress.Next([passed, unplayed, failed, earlier, latest]) == latest, "Resume unfinished practice in this course");
    Check(LessonProgress.Next([passed, unplayed, failed]) == unplayed, "First remaining exercise");
    Check(LessonProgress.Next([passed, failed]) == failed && !failed.CanResume, "A failed full run needs a fresh start");
    Check(LessonProgress.Next([passed]) == null && LessonProgress.Next([]) == null, "No false next lesson");
    Check(!(latest with { Bookmark = bookmark with { LastPlayed = 0 } }).CanResume, "Opening options alone is not practice");
});
Test("Lesson cards advertise the tempo used when starting each exercise", () =>
{
    foreach (var lesson in PianoLessons.All)
        Check(lesson.Tempo == lesson.CreateScore().Tempo, lesson.Source);
});
Test("Next song follows library order and wraps to built-in exercise", () =>
{
    var first = Single();
    var second = new Score("Second", [new(64, 0, 1, Hand.Right)]);
    Score[] library = [first, second];
    Check(ReferenceEquals(SongQueue.Next(Score.Demo(), library), first), "Demo to first import");
    Check(ReferenceEquals(SongQueue.Next(first, library), second), "Import order");
    var wrapped = SongQueue.Next(second, library);
    Check(wrapped?.Title == Score.Demo().Title, "Wrap to exercise");
    Check(ReferenceEquals(SongQueue.Next(wrapped!, library), first), "Cycle to library");
});
Test("Next song reports empty library without duplicating current song", () =>
{
    Check(SongQueue.Next(Score.Demo(), []) == null, "Empty library should open import screen");
    var only = Single();
    Check(!ReferenceEquals(SongQueue.Next(only, [only]), only), "Repeated same song instead of next");
});
Test("MusicXML preserves piano staves when piano is second part after voice", () =>
{
    const string input = """
    <score-partwise><part-list><score-part id="V"><part-name>Voice</part-name></score-part><score-part id="P"><part-name>Piano</part-name></score-part></part-list>
    <part id="V"><measure><attributes><divisions>1</divisions><clef><sign>G</sign></clef></attributes><note><pitch><step>G</step><octave>4</octave></pitch><duration>1</duration></note></measure></part>
    <part id="P"><measure><attributes><divisions>1</divisions><staves>2</staves></attributes>
    <note><pitch><step>C</step><octave>3</octave></pitch><duration>1</duration><staff>1</staff><voice>1</voice></note>
    <backup><duration>1</duration></backup><note><pitch><step>C</step><octave>5</octave></pitch><duration>1</duration><staff>2</staff><voice>2</voice></note>
    </measure></part></score-partwise>
    """;
    var score = ScoreImporter.Parse(Encoding.UTF8.GetBytes(input), "voice-piano.xml");
    Check(score.Notes.Single(n => n.Pitch == 48).Hand == Hand.Right, "Second part wrongly forced to left");
    Check(score.Notes.Single(n => n.Pitch == 72).Hand == Hand.Left, "High left hand lost");
    Check(score.Notes.Single(n => n.Pitch == 72).Staff == 2 && score.Notes.Single(n => n.Pitch == 72).Voice == "2", "Source metadata lost");
});
Test("Explicit hand labels distinguish hands regardless of octave", () =>
{
    Check(HandAssignment.FromLabel("Piano L.H.") == Hand.Left, "LH label");
    Check(HandAssignment.FromLabel("Right Hand") == Hand.Right, "Right label");
    Check(HandAssignment.FromLabel("Bright Piano") == null, "Substring falsely matched right");
    Check(HandAssignment.FromLabel("Piano") == null, "Unnamed hand guessed");
});
Test("MIDI named tracks override C4 split and keep track identities", () =>
{
    byte[] Track(string name, byte pitch)
    {
        var label = Encoding.UTF8.GetBytes(name);
        byte[] content = [0, 255, 3, (byte)label.Length, ..label, 0, 144, pitch, 100, 96, 128, pitch, 0, 0, 255, 47, 0];
        return [77, 84, 114, 107, 0, 0, 0, (byte)content.Length, ..content];
    }
    byte[] bytes = [77,84,104,100,0,0,0,6,0,1,0,2,0,96, ..Track("Left Hand",72), ..Track("Right Hand",48)];
    var imported = ScoreImporter.Parse(bytes, "hands.mid");
    Check(imported.Notes.Single(n => n.Pitch == 72).Hand == Hand.Left, "High LH track");
    Check(imported.Notes.Single(n => n.Pitch == 48).Hand == Hand.Right, "Low RH track");
    Check(imported.Notes.Select(HandAssignment.Group).Distinct().Count() == 2, "Track groups merged");
});
Test("Manual hand correction targets group, time and pitch without changing rhythm", () =>
{
    var original = new Score("Correction", [new(64,0,1,Hand.Right,Track:0), new(64,1,2,Hand.Right,Track:0), new(64,1,2,Hand.Right,Track:1), new(72,1,1,Hand.Right,Track:0)]);
    var corrected = HandAssignment.Assign(original, HandAssignment.Group(original.Notes[0]), Hand.Left, 1, 2, 60, 65);
    Check(corrected.Notes[1].Hand == Hand.Left && corrected.Notes.Count(n => n.Hand == Hand.Left) == 1, "Correction scope");
    Check(original.Notes.All(n => n.Hand == Hand.Right), "Original mutated");
    Check(corrected.Notes[1].Beat == 1 && corrected.Notes[1].Duration == 2, "Timing changed");
});
Test("Older library notes remain readable without source metadata", () =>
{
    var old = System.Text.Json.JsonSerializer.Deserialize<Note>("{\"Pitch\":60,\"Beat\":0,\"Duration\":1,\"Hand\":2}")!;
    Check(old.Track == -1 && old.Staff == 0 && old.Hand == Hand.Right, "Old note defaults");
    var updated = old with { Part = "P1", Staff = 2, Voice = "2", Hand = Hand.Left };
    Check(System.Text.Json.JsonSerializer.Deserialize<Note>(System.Text.Json.JsonSerializer.Serialize(updated)) == updated, "Metadata persistence");
});
Test("Piano Man PDF score preserves all measures, rhythm and hand staves", () =>
{
    var score = BuiltInScores.PianoMan();
    Check(score.Tempo == 152 && score.Length == 270, "90 measures in 3/4 at 152 BPM");
    Check(score.Notes.Count == 577, $"Expected 602 heads minus 24 ties and one doubled voice, got {score.Notes.Count}");
    Check(score.Notes.All(n => n.Hand == (n.Staff == 1 ? Hand.Right : Hand.Left)), "Staff hand assignment");
    var opening = score.Notes.Where(n => n.Hand == Hand.Right && n.Beat < 3).ToArray();
    Check(opening.Select(n => n.Pitch).SequenceEqual(new[] { 64, 60, 64, 67, 72 }), "Opening pitches");
    Check(opening.Select(n => n.Beat).SequenceEqual(new[] { 0d, 1, 1.5, 2, 2.5 }), "Opening rhythm");
    Check(score.Notes.Single(n => n.Hand == Hand.Left && n.Pitch == 48 && n.Beat == 0).Duration == 9, "Bass tie through measures 1-3");
    Check(score.Notes.Any(n => n.Hand == Hand.Left && n.Pitch == 65 && n.Beat == 75), "Left hand treble clef in measure 26");
    Check(score.Notes.Any(n => n.Hand == Hand.Right && n.Pitch == 54 && n.Beat == 42), "Right hand F sharp below C4 in measure 15");
    Check(score.Notes.Any(n => n.Hand == Hand.Left && n.Pitch == 42 && n.Beat == 213), "G major key signature in measure 72");
    Check(score.Notes.Where(n => n.Beat >= 264).All(n => n.Beat == 264 && n.Duration == 6), "Final tied chord");
    Check(score.Notes.All(n => n.Beat >= 0 && n.Duration > 0 && n.Beat + n.Duration <= 270), "Note bounds");
});
Test("Accompaniment plays only the opposite hand at the selected tempo", () =>
{
    var source = new Score("Duet", [new(72,0,1,Hand.Left), new(48,0,2,Hand.Right), new(74,1,.5,Hand.Left)]);
    var left = ScoreImporter.Parse(Accompaniment.CreateMidi(source, Hand.Right, 120, 0)!, "left.mid");
    Check(left.Tempo == 120 && left.Notes.Select(n => n.Pitch).SequenceEqual(new[] { 72, 74 }), "Hand metadata must override pitch");
    Check(left.Notes[1].Beat == 1 && left.Notes[1].Duration == .5, "MIDI timing");
    var right = ScoreImporter.Parse(Accompaniment.CreateMidi(source, Hand.Left, 60, 0)!, "right.mid");
    Check(right.Notes.Count == 1 && right.Notes[0].Pitch == 48 && right.Notes[0].Duration == 2, "Right accompaniment");
    Check(Accompaniment.CreateMidi(source, Hand.Both, 120, 0) == null, "Both hands must be silent");
    Check(Accompaniment.CreateMidi(source, Hand.Left, 120, 3) == null, "No remaining notes");
});
Test("Accompaniment seeking clips held notes and preserves retriggers", () =>
{
    var source = new Score("Overlap", [new(48,0,3,Hand.Left), new(48,1,3,Hand.Left), new(48,4,1,Hand.Left), new(64,0,6,Hand.Right)]);
    var clip = ScoreImporter.Parse(Accompaniment.CreateMidi(source, Hand.Right, 80, 2)!, "clip.mid");
    Check(clip.Notes.Count == 2, "Overlapping unisons merged");
    Check(clip.Notes[0].Beat == 0 && clip.Notes[0].Duration == 2, "Held note clipped at seek");
    Check(clip.Notes[1].Beat == 2 && clip.Notes[1].Duration == 1, "Note off precedes next attack");
    var rewind = ScoreImporter.Parse(Accompaniment.CreateMidi(source, Hand.Right, 80, 0)!, "rewind.mid");
    Check(rewind.Notes[0].Duration == 4, "Rewind restores full duration");
});
Test("Accompaniment waits for the student and continues through the ending", () =>
{
    var score = new Score("Wait", [new(60,1,1,Hand.Right), new(62,3,1,Hand.Right), new(48,0,6,Hand.Left)]);
    var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60);
    Check(Accompaniment.ShouldPlay(session, 0, 0), "Play introduction before student's first note");
    Check(!Accompaniment.ShouldPlay(session, 0, 1), "Wait at first note");
    session.Press(61);
    Check(!Accompaniment.ShouldPlay(session, 0, 1), "Wrong note must not release accompaniment");
    session.Press(60);
    Check(Accompaniment.ShouldPlay(session, 0, 1), "Correct note resumes accompaniment");
    Check(!Accompaniment.ShouldPlay(session, 0, 3), "Wait at next note");
    session.Press(62);
    Check(Accompaniment.ShouldPlay(session, 0, 4), "Remaining accompaniment plays after last student note");
    var flow = new PracticeSession(score, Hand.Right, PracticeMode.Flow, 60);
    Check(!Accompaniment.ShouldPlay(flow, 0, 0), "Count-in stays silent");
    flow.Tick(4);
    Check(Accompaniment.ShouldPlay(flow, 0, 0), "Starts after count-in");
});
Test("Sections follow actual Piano Man 3/4 bars including the final short section", () =>
{
    var score = BuiltInScores.PianoMan();
    var sections = PracticeSection.Divide(score, 4);
    Check(sections.Count == 23, "90 bars in groups of four");
    Check(sections[0].Start == 0 && sections[0].End == 12, "3/4 not 4/4");
    Check(sections[1].FirstMeasure == 5 && sections[1].LastMeasure == 8 && sections[1].Start == 12, "Section two");
    Check(sections[^1].Start == 264 && sections[^1].End == 270, "Final two bars");
    Check(PracticeSection.Divide(score, 1).Count == 90, "Single bar practice");
});
Test("Section extraction clips sustained notes in both hands and keeps final rests", () =>
{
    var source = new Score("Section", [new(48,0,10,Hand.Left), new(60,5,1,Hand.Right), new(62,8,1,Hand.Right)],
        MeasureStarts: [0,4,8], TotalBeats: 12);
    var clip = PracticeSection.Divide(source, 1)[1].Extract(source);
    Check(clip.Length == 4 && clip.Notes.Count == 2, "No note from next section");
    Check(clip.Notes[0].Beat == 0 && clip.Notes[0].Duration == 4 && clip.Notes[0].Hand == Hand.Left, "Sustain crosses both boundaries");
    Check(clip.Notes[1].Beat == 1 && clip.Notes[1].Duration == 1, "Rebased melody");
    Check(source.Notes[0].Duration == 10 && source.Notes[1].Beat == 5, "Original preserved");
    var session = new PracticeSession(clip, Hand.Right, PracticeMode.Flow, 60, countIn:false);
    session.Tick(2.5);
    Check(!session.Finished, "Trailing rests must finish before repeating");
    session.Tick(2);
    Check(session.Finished, "Full section completes");
    var midi = ScoreImporter.Parse(Accompaniment.CreateMidi(clip, Hand.Right, 60, 0)!, "section.mid");
    Check(midi.Notes.Single().Duration == 4, "Accompaniment clipped too");
});
Test("Wait section timeline reaches end and a repeat starts without another count-in", () =>
{
    var score = new Score("Loop", [new(60,0,1,Hand.Right)], TotalBeats:4);
    var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60);
    session.Press(60);
    var timeline = new FallingTimeline();
    timeline.Reset(session);
    timeline.Advance(2, session, score.Length);
    Check(timeline.Beat == 2, "Wait loop preserves trailing silence");
    timeline.Advance(2, session, score.Length);
    Check(timeline.Beat == 4, "Wait loop boundary");
    var repeat = new PracticeSession(score, Hand.Right, PracticeMode.Rhythm, 60, countIn:false);
    Check(repeat.Beat == 0 && repeat.Correct == 0 && !repeat.Finished && repeat.Held.Count == 0, "Fresh repeat");
});
Test("Section fallback supports older libraries and empty scores", () =>
{
    var old = new Score("Old", [new(60,0,19,Hand.Right)]);
    var sections = PracticeSection.Divide(old,4);
    Check(sections.Count == 2 && sections[1].Start == 16 && sections[1].End == 19, "Fallback four-beat bars");
    Check(PracticeSection.Divide(new Score("Empty", []),4).Count == 0, "Empty score");
});
Test("Waiting for the next key does not truncate an already started bass note", () =>
{
    var score = new Score("Sustain", [new(60,0,1,Hand.Right), new(62,1,1,Hand.Right),
        new(48,0,4,Hand.Left), new(50,1,1,Hand.Left)]);
    var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60);
    var sequence = new WaitAccompaniment(score, Hand.Right, 0);
    Check(sequence.Advance(session, 0).Count == 0, "Wait before first attack");
    session.Press(60);
    var first = sequence.Advance(session, 0).Single();
    var midi = ScoreImporter.Parse(Accompaniment.CreateMidi(first.Score, Hand.Right, 60, first.Start)!, "bass.mid");
    Check(midi.Notes.Single().Duration == 4, "Four-beat bass remains four beats across the one-beat gate");
    Check(sequence.Advance(session, 8).Count == 0 && sequence.Beat == 1, "No new attacks while waiting");
    session.Press(62);
    var second = sequence.Advance(session, 0).Single();
    Check(second.Score.Notes.Count == 1 && second.Score.Notes[0].Pitch == 50, "Do not restart the sustained bass");
    sequence.Advance(session, 3);
    Check(sequence.Finished, "Sequence eventually completes");
});
Test("Wait accompaniment retains chords and offbeat notes between gates", () =>
{
    var score = new Score("Offbeats", [new(48,0,1,Hand.Left), new(50,2,1,Hand.Left),
        new(60,0,3,Hand.Right), new(64,0,2,Hand.Right), new(67,.5,.5,Hand.Right), new(69,2,1,Hand.Right)]);
    var session = new PracticeSession(score, Hand.Left, PracticeMode.Wait, 120);
    var sequence = new WaitAccompaniment(score, Hand.Left, 0);
    session.Press(48);
    var first = sequence.Advance(session, 0).Single();
    var midi = ScoreImporter.Parse(Accompaniment.CreateMidi(first.Score, Hand.Left, 120, first.Start)!, "chord.mid");
    Check(midi.Notes.Count == 3 && midi.Notes[2].Beat == .5, "Chord and offbeat preserved");
    Check(sequence.Advance(session, 1).Count == 0 && sequence.Beat == 2, "Stop scheduling at the next target");
});
Test("Seeking restarts only the remaining portion of a held accompaniment note", () =>
{
    var score = new Score("Seek", [new(60,2,1,Hand.Right), new(62,3,1,Hand.Right), new(48,0,6,Hand.Left)]);
    var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60, 2, countIn:false);
    var sequence = new WaitAccompaniment(score, Hand.Right, 2);
    session.Press(60);
    var segment = sequence.Advance(session, 0).Single();
    Check(segment.Start == 2 && segment.Score.Notes.Single().Duration == 4, "Seek clips only the elapsed portion");
    var silent = new WaitAccompaniment(score, Hand.Both, 0);
    Check(silent.Finished && silent.Advance(session, 1).Count == 0, "Both hands remain silent");
});
Test("Chord lessons contain correct major minor and dominant seventh pitches", () =>
{
    var chords = ChordLessons.Chords.ToDictionary(c => c.Symbol);
    Check(chords["C"].Pitches(Hand.Right).SequenceEqual(new[] { 60,64,67 }), "C major");
    Check(chords["Am"].Pitches(Hand.Right).SequenceEqual(new[] { 69,72,76 }), "A minor");
    Check(chords["D"].Pitches(Hand.Right).SequenceEqual(new[] { 62,66,69 }), "F sharp in D major");
    Check(chords["Hm"].Pitches(Hand.Left).SequenceEqual(new[] { 59,62,66 }), "Polish H minor left hand");
    Check(chords["C7"].Pitches(Hand.Right).SequenceEqual(new[] { 60,64,67,70 }), "C dominant seventh not Cmaj7");
    Check(chords["G7"].Pitches(Hand.Right).SequenceEqual(new[] { 67,71,74,77 }), "G dominant seventh");
});
Test("Every chord lesson supports both hands MIDI targets and looping sections", () =>
{
    foreach (var lesson in ChordLessons.All)
    {
        var score = lesson.CreateScore();
        Check(score.Notes.All(n => n.Pitch is >= 0 and <= 127 && n.ChordName.Length > 0), "Pitches and labels");
        Check(score.MeasureStarts!.Count == lesson.Chords.Length * lesson.Repeats, "One chord per bar");
        var left = score.Notes.Where(n => n.Hand == Hand.Left).ToArray();
        var right = score.Notes.Where(n => n.Hand == Hand.Right).ToArray();
        Check(left.Length == right.Length && left.Zip(right).All(pair => pair.First.Pitch + 12 == pair.Second.Pitch), "Same voicing one octave apart");
        var session = new PracticeSession(score, Hand.Right, PracticeMode.Wait, 60);
        foreach (var group in right.GroupBy(n => n.Beat))
        {
            foreach (var note in group) session.Press(note.Pitch);
            foreach (var note in group) session.Release(note.Pitch);
        }
        Check(session.Finished && session.Wrong == 0 && session.Correct == right.Length, "Complete lesson through MIDI pitches");
        Check(PracticeSection.Divide(score,1).Count == lesson.Chords.Length * lesson.Repeats, "Single chord loop available");
    }
    Check(ChordLessons.Next(ChordLessons.All[^1].CreateScore().Source) == ChordLessons.All[0], "Lesson queue wraps");
    Check(ChordLessons.Next("song.mid") == null, "Ordinary songs unaffected");
});
Test("Custom loop can expand to any inclusive consecutive measure range", () =>
{
    var score = BuiltInScores.PianoMan();
    var single = PracticeSection.FromMeasures(score,2,2);
    var expanded = PracticeSection.FromMeasures(score,2,6);
    Check(single.Start == 3 && single.End == 6, "One bar");
    Check(expanded.Start == 3 && expanded.End == 18 && expanded.Extract(score).Length == 15, "Five bars including the final selected bar");
    Check(PracticeSection.FromMeasures(score,1,90).Extract(score).Length == score.Length, "Entire song loop");
    Check(PracticeSection.FromMeasures(score,89,90).End == 270, "Last measure included");
    foreach (var range in new[] { (0,2), (3,2), (1,91) })
    {
        var rejected = false;
        try { PracticeSection.FromMeasures(score,range.Item1,range.Item2); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Check(rejected, "Invalid range rejected");
    }
});
Test("Custom range respects variable measure lengths and chord lessons", () =>
{
    var score = new Score("Meter", [new(60,0,10,Hand.Right)], MeasureStarts:[0,3,5,9], TotalBeats:10);
    var range = PracticeSection.FromMeasures(score,2,3);
    Check(range.Start == 3 && range.End == 9, "Uses actual boundaries");
    var lesson = ChordLessons.All[^1].CreateScore();
    Check(PracticeSection.FromMeasures(lesson,2,4).Extract(lesson).Length == 12, "Three chords in one loop");
});
Test("Presley PDF imports piano staves without assigning the vocal staff to a hand", () =>
{
    var score = BuiltInScores.FallingInLove();
    Check(score.Notes.Count == 379 && score.Length == 138, "All 23 bars of 12/8");
    Check(score.MeasureStarts!.SequenceEqual(Enumerable.Range(0,23).Select(i => i*6d)), "Actual bar boundaries");
    Check(score.Notes.Count(n => n.Hand == Hand.Right) == 295 && score.Notes.Count(n => n.Hand == Hand.Left) == 84, "Piano only");
    Check(score.Notes.All(n => n.Hand == (n.Staff == 1 ? Hand.Right : Hand.Left)), "Correct staves");
    var opening = score.Notes.Where(n => n.Hand == Hand.Right && n.Beat < 3).ToArray();
    Check(opening.Select(n => n.Pitch).SequenceEqual(new[] { 57,62,66,62,57 }), "RH A3 D4 F sharp4 D4 A3");
    Check(opening[0].Beat == .5 && opening.All(n => n.Duration == .5), "Opening rest and eighth notes");
    Check(score.Notes.Any(n => n.Hand == Hand.Left && n.Pitch == 38 && n.Beat == 6 && n.Duration == 6), "Dotted whole bass");
    Check(score.Notes.Any(n => n.Hand == Hand.Right && n.Beat == 64.5 && n.Pitch == 65), "Written E sharp in C sharp seven");
    Check(score.Notes.Any(n => n.Hand == Hand.Right && n.Beat == 81.5 && n.Pitch == 63), "D sharp in B seven");
    Check(score.Notes.All(n => n.Beat+n.Duration <= 138), "No extra vocal or lyric-derived repeats");
    Check(PracticeSection.FromMeasures(score,2,4).Extract(score).Length == 18, "Practice range in 12/8");
    Check(BuiltInScores.RemovalPreference(score.Source) == "fallingInLoveRemoved"
        && BuiltInScores.RemovalPreference(BuiltInScores.PianoManSource) == "pianoManRemoved"
        && BuiltInScores.RemovalPreference("import.musicxml") == null, "Independent removal preferences");
});
Test("Recorded piano samples cover every MIDI key within SoundPool rate limits", () =>
{
    for (var pitch = 0; pitch <= 127; pitch++)
    {
        var sample = PianoSamples.ForPitch(pitch);
        Check(sample.Rate is >= .5f and <= 2f, "Playback rate range");
        Check(Math.Abs(sample.Root + 12*Math.Log2(sample.Rate)-pitch)<.0001, "Correct pitch");
        if (pitch is >= 21 and <= 108) Check(Math.Abs(sample.Root-pitch)<=1, "Only one semitone interpolation on piano range");
    }
    Check(PianoSamples.ReleaseVolume(1,4)==1 && PianoSamples.ReleaseVolume(4,4)==1, "Do not fade held notes");
    Check(PianoSamples.ReleaseVolume(4.3,4) is >0 and <1, "Gradual release");
    Check(PianoSamples.ReleaseVolume(5,4)==0, "Release finishes");
});
Test("Sample scheduler preserves long notes and offbeats while waiting", () =>
{
    var score = new Score("Samples", [new(60,0,1,Hand.Right),new(62,1,1,Hand.Right),
        new(48,0,4,Hand.Left),new(55,.5,.5,Hand.Left),new(50,1,1,Hand.Left)]);
    var session = new PracticeSession(score,Hand.Right,PracticeMode.Wait,60);
    var sequence = new SampleAccompaniment(score,Hand.Right,0);
    Check(sequence.Advance(session,0).Count==0,"No attack before student");
    session.Press(60);
    var first=sequence.Advance(session,0).Single();
    Check(first.Pitch==48 && first.Seconds==4,"Full bass duration");
    Check(sequence.Advance(session,.5).Single().Pitch==55,"Offbeat sample");
    Check(sequence.Advance(session,2).Count==0,"Wait does not retrigger or release bass");
    session.Press(62);
    Check(sequence.Advance(session,0).Single().Pitch==50,"Next sample resumes");
});
Test("Sample scheduler respects count-in seeking and selected hand", () =>
{
    var score=new Score("Seek",[new(48,0,4,Hand.Left),new(60,2,2,Hand.Right)]);
    var session=new PracticeSession(score,Hand.Right,PracticeMode.Flow,120,2);
    var sequence=new SampleAccompaniment(score,Hand.Right,2);
    Check(sequence.Advance(session,0).Count==0,"Count-in silence");
    session.Tick(2);
    var attack=sequence.Advance(session,2).Single();
    Check(attack.Pitch==48 && attack.Seconds==1,"Remaining two beats at 120 BPM");
    Check(sequence.Advance(session,0).Count==0,"No repeated scheduling");
    Check(new SampleAccompaniment(score,Hand.Both,2).Advance(session,0).Count==0,"Both hands silent");
});
Test("Notation beams connect short notes without crossing beat boundaries", () =>
{
    Note[] notes = [new(60,0,.5,Hand.Right),new(62,.5,.25,Hand.Right),new(64,.75,.25,Hand.Right),
        new(65,1,.5,Hand.Right),new(67,1.5,.5,Hand.Right)];
    var groups = StaffNotation.BeamGroups(notes);
    Check(groups.Count == 2 && groups[0].SequenceEqual(new[]{0,1,2}) && groups[1].SequenceEqual(new[]{3,4}), "Mixed eighths and sixteenths grouped by beat");
});
Test("Notation beams separate chords rests and independent hands or voices", () =>
{
    Note[] notes = [new(60,0,.25,Hand.Right),new(64,0,.25,Hand.Right),new(62,.25,.25,Hand.Right),
        new(65,.75,.25,Hand.Right),new(48,0,.5,Hand.Left),new(50,.5,.5,Hand.Left),
        new(72,.5,.25,Hand.Right,Voice:"2")];
    var groups = StaffNotation.BeamGroups(notes);
    Check(groups.Count==1 && groups[0].SequenceEqual(new[]{4,5}), "Only continuous left-hand line gets a beam");
});
MuseScoreTests.Run(Test, Check, Reject);
NotationTests.Run(Test, Check);
CompletePieceTests.Run(Test, Check);
Test("Expanded lessons have stable unique IDs and playable annotated scores", () =>
{
    Check(PianoLessons.All.Count>=30 && PianoLessons.All.Select(l=>l.Source).Distinct().Count()==PianoLessons.All.Count,"Unique expanded catalog");
    foreach(var lesson in PianoLessons.All)
    {
        var score=lesson.CreateScore();
        Check(score.Source==lesson.Source && score.Notes.Count>0 && score.Notation!=null,"Stable score and notation");
        Check(score.Notes.All(n=>n.Pitch is >=0 and <=127 && n.Finger is >=0 and <=5 && n.Duration>0 && n.Beat+n.Duration<=score.Length+.00001),"Valid note ranges and duration");
        Check(score.Notes.Any(n=>n.Hand==Hand.Left) && score.Notes.Any(n=>n.Hand==Hand.Right),"Both hands available in " + lesson.Source);
    }
    Check(PianoLessons.Next(PianoLessons.All[^1].Source)==PianoLessons.All[0],"Course wraps");
});
Test("Lesson assessment cannot pass partial runs or rhythm lessons in Wait mode", () =>
{
    Check(LessonAssessment.Accuracy(10,9,0)==90 && LessonAssessment.Accuracy(10,10,2)==83,"Misses and wrong notes reduce accuracy");
    Check(!LessonAssessment.Passed(100,true,false,PracticeMode.Rhythm,PracticeMode.Rhythm),"Seeking cannot pass");
    Check(!LessonAssessment.Passed(100,false,true,PracticeMode.Wait,PracticeMode.Wait),"Incomplete cannot pass");
    Check(!LessonAssessment.Passed(100,true,true,PracticeMode.Wait,PracticeMode.Rhythm),"Rhythm requires timing");
    Check(LessonAssessment.Passed(90,true,true,PracticeMode.Rhythm,PracticeMode.Rhythm),"Full successful attempt passes");
});
Test("Scale fingering and coordination exercises retain musical structure", () =>
{
    var scale=PianoLessons.Find("lesson:course:scale-c")!.CreateScore();
    Check(scale.Notes.Where(n=>n.Hand==Hand.Right).Take(8).Select(n=>n.Finger).SequenceEqual(new[]{1,2,3,1,2,3,4,5}),"C scale right-hand fingering");
    var bass=PianoLessons.Find("lesson:course:bass-melody")!.CreateScore();
    Check(bass.Notes.Count(n=>n.Hand==Hand.Left)==4 && bass.Notes.Where(n=>n.Hand==Hand.Left).All(n=>n.Duration==4),"Sustained bass under melody");
    var rhythm=PianoLessons.Find("lesson:course:rhythm-rest")!.CreateScore();
    Check(rhythm.Notation!.Rests.Count>0,"Rhythm lesson contains actual rests");
});
Test("Progressive reading and chord studies can be completed in their recommended modes", () =>
{
    // The full piano scores below have multiple independent voices per staff.
    var studies = PianoLessons.All.Where(lesson => lesson.PreferredDisplay == NoteDisplay.Staff
        && lesson.Piece is not { MeasureCount: > 0 }).ToArray();
    Check(studies.Count(lesson => lesson.Group == PianoLessons.ReadingGroup) == 8
        && studies.Count(lesson => lesson.Group == PianoLessons.ChordPracticeGroup) == 8, "Eight studies per path");
    foreach (var lesson in studies)
    {
        var score = lesson.CreateScore();
        var session = new PracticeSession(score, lesson.SuggestedHand, lesson.Mode, score.Tempo, countIn: false);
        var previousBeat = 0d;
        foreach (var onset in session.Notes.GroupBy(note => note.Beat))
        {
            session.Tick((onset.Key - previousBeat) * 60 / score.Tempo);
            foreach (var note in onset) session.Press(note.Pitch);
            foreach (var note in onset) session.Release(note.Pitch);
            previousBeat = onset.Key;
        }
        session.Tick((score.Length - previousBeat) * 60 / score.Tempo + 1);
        Check(session.Finished && session.Correct == session.Notes.Count && session.Wrong == 0 && session.Missed == 0, lesson.Title);

        var written = score.Notation!;
        foreach (var measure in written.Measures)
        {
            var end = measure.Beat + measure.Duration;
            var notes = written.Notes.Where(w => w.Note.Staff == measure.Staff && w.Note.Beat >= measure.Beat && w.Note.Beat < end)
                .Select(w => (w.Note.Beat, w.Note.Duration));
            var rests = written.Rests.Where(r => r.Staff == measure.Staff && r.Beat >= measure.Beat && r.Beat < end)
                .Select(r => (r.Beat, r.Duration));
            var cursor = measure.Beat;
            foreach (var segment in notes.Concat(rests).Distinct().OrderBy(item => item.Beat))
            {
                Check(segment.Beat == cursor, $"Complete beat coverage in {lesson.Title}");
                cursor += segment.Duration;
            }
            Check(cursor == end, $"No cross-bar overlaps in {lesson.Title}");
        }
    }
});
Test("Repertoire teaches the same arrangement one hand at a time, then together", () =>
{
    var preparation = PianoLessons.All.Where(l => l.Group == PianoLessons.PreparationGroup).ToArray();
    Check(preparation.Length == 4 && preparation.Any(l => l.Mode == PracticeMode.Rhythm), "Preparatory studies");
    var pieces = PianoLessons.All.Where(l => l.Piece is { MeasureCount: 0 }).GroupBy(l => l.Piece!.Id).ToArray();
    Check(pieces.Length == 7, "Seven different pieces");
    foreach (var piece in pieces)
    {
        var stages = piece.ToArray();
        Check(stages.Select(l => l.SuggestedHand).SequenceEqual([Hand.Right, Hand.Left, Hand.Both]), piece.Key);
        Check(stages.All(l => l.PreferredDisplay == NoteDisplay.Staff && l.Group == PianoLessons.RepertoireGroup
            && l.Piece == stages[0].Piece && new Uri(l.Piece!.SheetUrl).Scheme == "https"), "Source and notation");
        var performance = stages[2].CreateScore();
        Check(stages[2].IsPerformance && performance.LibraryId == stages[2].Source, "Stable library identity");
        for (var i = 0; i < 2; i++)
        {
            var step = stages[i];
            Check(PianoLessons.Next(step.Source) == stages[i+1] && step.Tempo < performance.Tempo, "Step progression");
            var solo = step.CreateScore();
            var session = new PracticeSession(solo, step.SuggestedHand, step.Mode, step.Tempo);
            Check(session.Notes.SequenceEqual(performance.Notes.Where(n => n.Hand == step.SuggestedHand)), step.Title);
            Check(solo.LibraryId == step.Source && solo.LibraryId != performance.LibraryId, "Independent solo bookmarks");
        }
        foreach (var stage in stages)
            Check(Enum.GetValues<Hand>().Where(stage.AcceptsHand).SequenceEqual([stage.SuggestedHand]), "Distinct hand goals");
        foreach (var onset in performance.Notes.GroupBy(n => n.Beat))
            Check(onset.Select(n => n.Pitch).Distinct().Count() == onset.Count(), "No double assignment to the same key");
    }
    Check(Enum.GetValues<Hand>().All(PianoLessons.All[0].AcceptsHand), "Original lessons still allow any hand");
});
Test("Repertoire retains the melodies, key signatures, and pickup when looping", () =>
{
    Score Piece(string id) => PianoLessons.Find($"lesson:repertoire:{id}:play")!.CreateScore();
    void Opening(string id, int bars, params int[] pitches)
    {
        var score = Piece(id);
        Check(PracticeSection.Divide(score, 1).Count == bars, $"{id} measure count");
        Check(score.Notes.Where(n => n.Hand == Hand.Right).Take(pitches.Length).Select(n => n.Pitch).SequenceEqual(pitches), id);
    }
    Opening("frere-jacques", 8, 60, 62, 64, 60, 60, 62, 64, 60);
    Opening("twinkle", 12, 60, 60, 67, 67, 69, 69, 67);
    Opening("ode", 16, 64, 64, 65, 67, 67, 65, 64, 62);
    Opening("jingle", 16, 64, 64, 64, 64, 64, 64, 64, 67, 60, 62, 64);
    Opening("minuet", 16, 74, 67, 69, 71, 72, 74);
    Opening("elise", 9, 76, 75, 76, 75, 76, 71, 74, 72, 69);
    Opening("bach-c", 11, 67, 72, 76, 67, 72, 76);
    Check(Piece("minuet").Notation!.Measures.All(m => m.Beats == 3 && m.BeatType == 4 && m.Fifths == 1), "G major");
    var elise = Piece("elise");
    Check(elise.Notes[0].Beat == 1 && elise.Notation!.Measures.All(m => m.Beats == 3 && m.BeatType == 8
        && m.Duration == 1.5), "Two sixteenth pickup notes in a padded 3/8 bar");
    var loop = PracticeSection.FromMeasures(elise, 2, 3).Extract(elise);
    Check(loop.Length == 3 && loop.MeasureStarts!.SequenceEqual([0d, 1.5])
        && loop.Notes.First(n => n.Hand == Hand.Left).Beat == 1.5, "Loop rebased to the first full bar");
    var bach = Piece("bach-c");
    Check(bach.Notes.Count == 11 * 16 && bach.Notes.Select((n,i) => n.Beat == i * .25
        && n.Hand == (i % 8 < 2 ? Hand.Left : Hand.Right)).All(value => value), "Unbroken sixteenths");
});
Test("Beams keep the Für Elise pickup separate from the first six sixteenth notes", () =>
{
    var score = PianoLessons.Find("lesson:repertoire:elise:play")!.CreateScore();
    var groups = StaffNotation.BeamGroups(score.Notes, score.Notation!.Measures);
    Check(groups[0].SequenceEqual([0, 1]) && groups[1].SequenceEqual([2, 3, 4, 5, 6, 7]), "Two-note pickup");
    foreach (var group in groups)
        Check(group.Select(i => Math.Floor(score.Notes[i].Beat / 1.5)).Distinct().Count() == 1, "No cross-bar beams");
});
Test("Built-in repertoire avoids duplicates and honors removal without losing lessons", () =>
{
    var library = BuiltInScores.MissingRepertoire([], _ => false).ToList();
    Check(library.Count == 20 && library.All(s => PianoLessons.Find(s.Source)?.IsPerformance == true), "Only performances");
    var removed = library[0];
    var removalKey = BuiltInScores.RemovalPreference(removed.Source);
    Check(removalKey != null && library.Select(s => BuiltInScores.RemovalPreference(s.Source)).Distinct().Count() == library.Count,
        "Independent removal preferences");
    var edited = library[1] with { Tempo = 92 };
    var imported = edited with { Source = "user-file", LibraryId = "import" };
    var saved = new List<Score> { edited, imported };
    saved.AddRange(BuiltInScores.MissingRepertoire(saved, key => key == removalKey));
    Check(saved.Count == library.Count && saved.Count(s => s.Title == edited.Title) == 2 && saved[0].Tempo == 92, "Preserve edits and imports");
    Check(saved.All(s => s.LibraryId != removed.LibraryId) && PianoLessons.Find(removed.Source) != null, "Still teachable");
    Check(!BuiltInScores.MissingRepertoire(saved, key => key == removalKey).Any(), "Idempotent reload");
    Check(LibraryCatalog.Select(library, "BEETHOVEN", LibraryFilter.All, _ => false, _ => 0).Length == 4, "Composer search");
    Check(LibraryCatalog.Select(library, "bach", LibraryFilter.Favorites, song => song == removed, _ => 0).Length == 0,
        "Composer search respects filters");
});
Test("Reading studies use bass clef, triple meter and flat key signatures", () =>
{
    PianoLesson Lesson(string id) => PianoLessons.Find("lesson:course:" + id)!;
    Check(Lesson("read-bass-clef").SuggestedHand == Hand.Left, "Bass clef starts in the left hand");
    var triple = Lesson("read-three").CreateScore();
    Check(triple.MeasureStarts!.SequenceEqual([0d, 3d, 6d, 9d])
        && triple.Notation!.Measures.All(measure => measure.Beats == 3 && measure.BeatType == 4), "Three beats in every measure");
    var flats = Lesson("read-f-major").CreateScore().Notation!;
    var marks = ScoreNotation.Accidentals(flats.Notes, flats.Measures);
    var bNotes = flats.Notes.Select((note, i) => (Note: note, Mark: marks[i]))
        .Where(item => item.Note.Note.Hand == Hand.Right && item.Note.Note.Pitch is 70 or 71).ToArray();
    Check(bNotes.All(item => item.Note.DiatonicPitch % 7 == 6), "B flat is spelled as B, not A sharp");
    Check(bNotes.Select(item => item.Mark).SequenceEqual([null, null, 0, null, null]), "Natural sign only where needed");
    var final = Lesson("read-sight-rhythm");
    Check(final.Mode == PracticeMode.Rhythm && final.SuggestedHand == Hand.Both && final.HidePitchHints,
        "Final reading study uses both staves, rhythm and no pitch hints");
});
Test("Chord studies distinguish seventh qualities and give the bass its own part", () =>
{
    var sevenths = PianoLessons.Find("lesson:course:chord-seventh-quality")!.CreateScore().Notes
        .Where(note => note.Hand == Hand.Right).ToLookup(note => note.ChordName, note => note.Pitch);
    Check(sevenths["C7"].Distinct().SequenceEqual([60, 64, 67, 70]), "Dominant seventh");
    Check(sevenths["Cmaj7"].Distinct().SequenceEqual([60, 64, 67, 71]), "Major seventh");
    Check(sevenths["Cm7"].Distinct().SequenceEqual([60, 63, 67, 70]), "Minor seventh");
    var cadence = PianoLessons.Find("lesson:course:chord-jazz-cadences")!.CreateScore();
    Check(cadence.Notes.Where(note => note.Beat == 8).Select(note => note.Pitch).Order().SequenceEqual([47, 62, 65, 69]),
        "Half-diminished chord uses the left-hand root");
});
Test("Practice popup switches between side and top tabs without exceeding the screen", () =>
{
    var landscape = PopupLayout.ForScreen(800, 360, 1, 764);
    Check(landscape.SideTabs && landscape.Width == 764, "Side navigation on a landscape phone");
    var portrait = PopupLayout.ForScreen(360, 800, 1, 764);
    Check(!portrait.SideTabs && portrait.Width < 360, "Top navigation with margins in portrait");
    Check(!PopupLayout.ForScreen(600, 340, 1.35f, 764).SideTabs, "Make space for larger fonts");
    foreach (var (w, h) in new[] { (320, 568), (568, 320), (720, 340), (840, 412), (1200, 800), (640, 156) })
    foreach (var size in new[] { 1f, 1.3f, 1.6f, 2f })
    {
        var plan = PopupLayout.ForScreen(w, h, size, 764);
        Check(plan.Width > 0 && plan.Width <= Math.Min(764, w - 8), "Dialog fits available width");
        Check(plan.MinContentHeight >= 0 && plan.MinContentHeight <= Math.Max(0, h - 176), "Leave room for header and buttons");
    }
});
Test("Popup fields retain space with large fonts and a landscape keyboard", () =>
{
    Check(!PopupLayout.StackChoices(404, 4, 1), "Four hand choices fit in a row");
    Check(PopupLayout.StackChoices(240, 4, 1) && PopupLayout.StackChoices(360, 4, 1.6f), "Stack cramped choices");
    Check(!PopupLayout.ScrollActions(312, 60, 72, 1), "Keep actions pinned with enough space");
    Check(PopupLayout.ScrollActions(148, 60, 72, 1), "Move actions into scroll region for a short IME viewport");
    Check(PopupLayout.ScrollActions(260, 74, 84, 1.5f), "Account for large text");
});
Test("All supported locales translate lessons and UI without changing saved song identities", () =>
{
    var demo = Score.Demo();
    var imported = new Score("Pierwsze kroki", [new(60, 0, 1, Hand.Right)], "user-file");
    var part = new Note(60, 0, 1, Hand.Right, "Lekcja", 1, "1");
    var originalGroup = HandAssignment.Group(part);
    try
    {
        foreach (var (locale, play, noteName) in new[]
        {
            ("en-US", "Play", "B4"), ("es-MX", "Tocar", "B4"), ("fr-FR", "Jouer", "B4"),
            ("de-DE", "Spielen", "H4"), ("ja-JP", "演奏", "B4")
        })
        {
            Localizer.SetLanguage(locale);
            Check(Localizer.Text("Graj") == play && Localizer.NoteName(71) == noteName, locale);
            foreach (var key in new[] { "Gra", "Pętla", "Widok", "Pianino MIDI, nuty i tryby gry", "Utwory, zakładki i ulubione",
                "Trafione", "Błędne", "Pominięte", "Zapis nutowy" })
                Check(!string.IsNullOrWhiteSpace(Localizer.Text(key)) && Localizer.Text(key) != key, $"{locale} {key}");
            foreach (var key in new[] { "Do przećwiczenia", "Import i kopia zapasowa", "Opcje lekcji", "Szukaj w ostatnio granych",
                "Szukaj w ulubionych", "Tylko ulubione", "W trakcie", "Zaliczone", "Zamknij wyszukiwanie" })
                Check(!string.IsNullOrWhiteSpace(Localizer.Text(key)) && Localizer.Text(key) != key, $"{locale} {key}");
            var matches = LibraryCatalog.Select([demo, imported], Localizer.PieceTitle(demo), LibraryFilter.All, _ => false, _ => 0);
            Check(matches.SequenceEqual([demo]), $"{locale} finds the translated title");
            foreach (var label in new[] { "Lekcje", "Ustawienia", "Na dobry początek", "Twoje lekcje", "Włącz tryb nocny", "Włącz jasne tło",
                "Utwory", "Nuty źródłowe", "Lekcje do utworu {0}", "Szukaj po tytule lub kompozytorze", "Melodia tradycyjna",
                "Takty {0}–{1}", "Cały fragment", "Cały utwór", "Start za {0} s", "lub naciśnij klawisz",
                "Odliczanie przed grą", "0 s · od razu", "0–10 s dla wszystkich utworów i lekcji.",
                "Pierwszy błąd w takcie {0}", "Graj dalej", "Powtórz od taktu {0}",
                "Powtórka po pomyłkach", "Błędne nuty z rzędu", "0 · wyłączone", "Takty do powtórki",
                "Głośność efektu", "Przesuń suwak, aby odsłuchać efekt. 0% wycisza tylko dźwięk.",
                "Każda nuta liczy się raz. Takty liczymy wstecz od pierwszego błędu. 0 wyłącza okno.",
                "Aby zaliczyć ten etap, wybierz „{0}”.", PianoLessons.PreparationGroup, PianoLessons.RepertoireGroup })
                Check(!string.IsNullOrWhiteSpace(Localizer.Text(label)) && Localizer.Text(label) != label, $"{locale} {label}");
            Check(Localizer.PieceTitle(demo) != demo.Title && Localizer.PieceTitle(imported) == imported.Title,
                "Only built-in titles are translated");
            Check(HandAssignment.Group(part) == originalGroup && HandAssignment.DisplayGroup(part) != originalGroup,
                "Hand-assignment keys remain stable");
            foreach (var lesson in PianoLessons.All)
            {
                if (lesson.IsPerformance)
                {
                    var song = lesson.CreateScore();
                    var sameName = lesson.Piece!.Id is "amazing" or "birthday" or "greensleeves" or "sto-lat";
                    Check((sameName || Localizer.PieceTitle(song) != song.Title) && Localizer.PieceTitle(song) == Localizer.Text(lesson.Piece.Title),
                        $"{locale} library song title");
                }
                Check(!string.IsNullOrWhiteSpace(Localizer.LessonTitle(lesson)), $"{locale} {lesson.Source} title");
                Check(lesson.Title.Contains(" → ") || Localizer.LessonTitle(lesson) != lesson.Title,
                    $"{locale} {lesson.Source} translated title");
                Check(!string.IsNullOrWhiteSpace(Localizer.LessonInstructions(lesson))
                    && Localizer.LessonInstructions(lesson) != lesson.Instructions, $"{locale} {lesson.Source} instructions");
            }
            Check(Localizer.Format("Pętla obejmuje takty {0}–{1}", 9, 12).Contains("12"), "Translated format");
            Check(Localizer.Format("Liczba taktów: {0}", 23).Contains("23") && Localizer.Text("Liczba taktów: {0}") != "Liczba taktów: {0}", "Translated total measures");
            Check(Localizer.Format("{0} z {1} lekcji", 4, 8).Contains("8") && !Localizer.Format("{0} z {1} lekcji", 4, 8).Contains("lekcji"), "Course counts");
        }
        Localizer.SetLanguage("it-IT");
        Check(Localizer.Text("Graj") == "Play", "English fallback for unsupported system languages");
        var notice = VirtualPianoImporter.Parse("t ? y", "Imported").Notice;
        var translatedNotice = Localizer.Notice(notice);
        Check(translatedNotice.Contains("Skipped ? characters: 1") && !translatedNotice.Contains("Pominięte"), "Previously stored import notices");
    }
    finally { Localizer.SetLanguage("pl-PL"); }
    Check(Localizer.Text("Graj") == "Graj" && Localizer.NoteName(71) == "H4", "Polish locale");
});
Test("Visible note index matches full scan during playback and backward seeking", () =>
{
    var notes = Enumerable.Range(0,20000).Select(i => new Note(48+i%36,i*.25,
        i%113==0 ? 32 : .2,Hand.Right)).ToArray();
    var window = new NoteWindow(notes);
    foreach (var now in new[] { 0d,1000,2500,4999,5001,12,0,-4 })
    {
        var expected = Enumerable.Range(0,notes.Length).Where(i => notes[i].Beat+notes[i].Duration >= now && notes[i].Beat <= now+6);
        var actual = Enumerable.Range(window.First(now),Math.Max(0,window.End(now+6)-window.First(now)))
            .Where(i => notes[i].Beat+notes[i].Duration >= now && notes[i].Beat <= now+6);
        Check(expected.SequenceEqual(actual),"Visible notes including sustained tails and both boundaries");
    }
    var candidates = window.End(2506)-window.First(2500);
    Check(candidates < 160,"Dense score renders only a bounded window");
    Console.WriteLine($"  Viewport: {candidates} candidates instead of {notes.Length} notes");
    var empty = new NoteWindow(Array.Empty<Note>());
    Check(empty.First(0)==0 && empty.End(6)==0,"Empty score");
});
Test("Indexed targets and missed notes preserve flow timing after long frame gaps", () =>
{
    var score = new Score("Dense",Enumerable.Range(0,2000).Select(i=>new Note(60+i%12,i*.1,.1,Hand.Right)).ToList());
    var session = new PracticeSession(score,Hand.Both,PracticeMode.Flow,60,countIn:false);
    foreach (var seconds in new[]{0d,.08,.1,1,40,.25})
    {
        session.Tick(seconds);
        Check(session.Targets.SequenceEqual(session.Notes.Where(n=>Math.Abs(n.Beat-session.Beat)*60000/session.Tempo<=180)),"Target timing unchanged");
        Check(session.Missed==session.Notes.Count(n=>session.Beat>n.Beat+.18),"Misses counted once across frame gaps");
    }
});
foreach (var path in args)
    Test("Import file: " + Path.GetFileName(path), () =>
    {
        var result = ScoreImporter.Parse(File.ReadAllBytes(path), path);
        Check(result.Notes.Count > 0 && result.Notes.All(n => n.Duration > 0 && n.Beat >= 0), "Valid note timings");
        Console.WriteLine($"  {result.Title}: {result.Notes.Count} notes, L={result.Notes.Count(n => n.Hand == Hand.Left)}, R={result.Notes.Count(n => n.Hand == Hand.Right)}, {result.MeasureStarts?.Count} measures, {result.Length} beats");
    });
Console.WriteLine($"\n{passed} tests passed.");
