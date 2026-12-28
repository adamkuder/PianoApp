namespace PianoApp.Core;

public sealed record PianoLesson(string Source, string Group, string Title, string Instructions,
    PracticeMode Mode, Hand SuggestedHand, Func<Score> CreateScore,
    NoteDisplay? PreferredDisplay = null, bool HidePitchHints = false, int Tempo = 60, RepertoirePiece? Piece = null,
    LessonFragment? Fragment = null)
{
    public bool IsPerformance => Piece != null && Fragment == null && SuggestedHand == Hand.Both;
    public bool AcceptsHand(Hand hand) => Piece == null || Fragment != null || hand == SuggestedHand;
}

public static partial class PianoLessons
{
    public const string ReadingGroup = "1. Czytanie nut";
    public const string ChordsGroup = "3. Akordy";
    public const string InversionsGroup = "4. Przewroty akordów";
    public const string ChordPracticeGroup = "5. Akordy w praktyce";

    public static readonly IReadOnlyList<PianoLesson> All = Build();
    private static readonly Dictionary<string, PianoLesson> BySource = All.ToDictionary(lesson => lesson.Source);
    public static PianoLesson? Find(string source) => BySource.GetValueOrDefault(source);
    // Positions in bookmarks and loops stay local. Printed and displayed numbers refer to the full score.
    public static int MeasureOffset(Score score) => (Find(score.Source)?.Fragment?.First ?? 1) - 1;
    public static PianoLesson? Next(string source)
    {
        var index = All.ToList().FindIndex(l => l.Source == source);
        return index < 0 ? null : All[(index+1)%All.Count];
    }

    private static IReadOnlyList<PianoLesson> Build()
    {
        var lessons = new List<PianoLesson>();
        void Add(string id,string group,string title,string instructions,int[] pitches,double[] lengths,
            int[]? rightFingers = null,int[]? leftFingers = null,PracticeMode mode = PracticeMode.Wait,bool together = false,int fifths = 0)
        {
            var source = "lesson:course:"+id;
            lessons.Add(new(source,group,title,instructions,mode,together ? Hand.Both : Hand.Right,() =>
            {
                var notes = new List<Note>(); double beat = 0;
                for (var i=0;i<pitches.Length;i++)
                {
                    var duration = lengths[i%lengths.Length];
                    if (pitches[i]>=0)
                    {
                        notes.Add(new(pitches[i],beat,duration,Hand.Right,"Lekcja",1,"1",Finger:rightFingers?[i%rightFingers.Length] ?? 0));
                        notes.Add(new(pitches[i]-12,beat,duration,Hand.Left,"Lekcja",2,"1",Finger:leftFingers?[i%leftFingers.Length] ?? 0));
                    }
                    beat += duration;
                }
                return Annotate(new(title,notes,source,instructions,60,
                    Enumerable.Range(0,(int)Math.Ceiling(beat/4)).Select(i=>i*4d).ToList(),beat),fifths);
            }));
        }
        Add("read-cde",ReadingGroup,"C, D, E — pierwsze dźwięki","Znajdź C, D i E na pięciolinii. 1 = kciuk, 2 = wskazujący, 3 = środkowy, 4 = serdeczny, 5 = mały. Cyfra przy nucie podpowiada palec.",
            [60,62,64,62,60,64,62,60],[1],[1,2,3,2,1,3,2,1],[5,4,3,4,5,3,4,5]);
        Add("read-five",ReadingGroup,"Pięć palców C–G","Ułóż pięć palców na C–D–E–F–G. Patrz na nuty przed naciśnięciem klawisza.",
            [60,62,64,65,67,65,64,62,60,64,67,60],[1],[1,2,3,4,5,4,3,2,1,3,5,1],[5,4,3,2,1,2,3,4,5,3,1,5]);
        Add("read-skips",ReadingGroup,"Skoki co drugi dźwięk","Czytaj C–E–G i powroty. Nie przesuwaj całej dłoni przy każdym dźwięku.",
            [60,64,67,64,60,67,64,60],[1],[1,3,5,3,1,5,3,1],[5,3,1,3,5,1,3,5]);
        AddReadingStudies(lessons);
        Add("rhythm-quarter","2. Rytm","Równe ćwierćnuty","Graj C na każde uderzenie metronomu. Zaczekaj na koniec odliczania lub zacznij od razu pierwszym C. Zaliczenie wymaga trybu Rytm.",
            Enumerable.Repeat(60,16).ToArray(),[1],mode:PracticeMode.Rhythm);
        Add("rhythm-eighth","2. Rytm","Dwa dźwięki na uderzenie","Licz: raz-i, dwa-i. Ósemki graj równomiernie między uderzeniami metronomu.",
            Enumerable.Range(0,24).Select(i=>i%2==0?60:62).ToArray(),[.5],mode:PracticeMode.Rhythm);
        Add("rhythm-rest","2. Rytm","Ćwierćnuty i pauzy","Podczas pauzy nie naciskaj klawiszy. Utrzymuj puls i wróć na kolejne uderzenie.",
            [60,-1,60,-1,60,60,-1,60,60,-1,-1,60],[1],mode:PracticeMode.Rhythm);
        Add("rhythm-mixed","2. Rytm","Półnuty, ćwierćnuty i ósemki","Licz pełne uderzenia i ich połówki. Półnutę trzymaj przez dwa uderzenia; długość ma wskazówkę, a wynik ocenia naciśnięcia.",
            [60,62,64,65,67,65,64,62,60,62,64,60],[2,1,.5,.5],mode:PracticeMode.Rhythm);
        foreach (var chord in ChordLessons.All)
        {
            var captured = chord;
            lessons.Add(new("lesson:chords:"+chord.Id,ChordsGroup,chord.Title,
                chord.Description+". Naciśnij wszystkie dźwięki akordu razem, przytrzymaj i zwolnij przed powtórzeniem.",
                PracticeMode.Wait,Hand.Right,()=>Annotate(captured.CreateScore(),0)));
        }
        foreach (var (name,root,third) in new[]{("C",60,4),("F",65,4),("Am",69,3)})
        {
            var source="lesson:course:inversions-"+name;
            var title=$"Przewroty {name}";
            var instruction="Zagraj pozycję zasadniczą, pierwszy i drugi przewrót, a następnie wróć. Te same trzy nazwy dźwięków, inny najniższy dźwięk. Dobierz wygodne palcowanie bez napinania dłoni.";
            lessons.Add(new(source,InversionsGroup,title,instruction,PracticeMode.Wait,Hand.Right,()=>
            {
                int[][] shapes=[[root,root+third,root+7],[root+third,root+7,root+12],[root+7,root+12,root+third+12]];
                var notes=Enumerable.Range(0,6).SelectMany(i=>new[]{Hand.Right,Hand.Left}.SelectMany(h=>shapes[i%3].Select(p=>
                    new Note(p-(h==Hand.Left?12:0),i*4,2,h,"Lekcja",h==Hand.Left?2:1,"1",ChordName:$"{name} • {(i%3==0?"pozycja zasadnicza":i%3==1?"I przewrót":"II przewrót")}")))).ToList();
                return Annotate(new(title,notes,source,instruction,60,Enumerable.Range(0,6).Select(i=>i*4d).ToList(),24),0);
            }));
        }
        AddChordStudies(lessons);
        int[] upDown=[60,62,64,65,67,69,71,72,71,69,67,65,64,62,60,60];
        int[] rf=[1,2,3,1,2,3,4,5,4,3,2,1,3,2,1,1], lf=[5,4,3,2,1,3,2,1,2,3,1,2,3,4,5,5];
        Add("scale-c","6. Gamy","Gama C-dur","Graj powoli w górę i w dół. Zwróć uwagę na zmianę pozycji kciuka. Palcowanie jest podpowiedzią; aplikacja nie rozpoznaje użytego palca.",upDown,[1],rf,lf);
        Add("scale-g","6. Gamy","Gama G-dur","W tej gamie F jest podwyższone do F♯. Ćwicz zmianę pozycji dłoni bez przyspieszania.",upDown.Select(p=>p+7).ToArray(),[1],rf,lf,fifths:1);
        Add("scale-am","6. Gamy","Gama a-moll naturalna","Gama a-moll naturalna korzysta z białych klawiszy. Graj spokojnie i równomiernie.",
            [69,71,72,74,76,77,79,81,79,77,76,74,72,71,69,69],[1],rf,lf);
        Add("hands-together","7. Współpraca rąk","Dwie ręce — wspólny puls","Obie ręce naciskają dźwięki jednocześnie, w odstępie oktawy. Najpierw zagraj wolno w trybie Czekaj.",
            [60,62,64,65,67,65,64,62,60,64,67,60],[1],together:true);
        var coordinationSource="lesson:course:bass-melody";
        lessons.Add(new(coordinationSource,"7. Współpraca rąk","Długi bas i melodia","Lewa ręka trzyma C przez cały takt, a prawa gra cztery ćwierćnuty. Nie puszczaj basu przy zmianie nuty prawej ręki.",PracticeMode.Wait,Hand.Both,()=>
        {
            var notes=Enumerable.Range(0,16).Select(i=>new Note(new[]{60,62,64,67}[i%4],i,1,Hand.Right,"Lekcja",1,"1")).ToList();
            notes.AddRange(Enumerable.Range(0,4).Select(i=>new Note(48,i*4,4,Hand.Left,"Lekcja",2,"1",Finger:5)));
            return Annotate(new("Długi bas i melodia",notes,coordinationSource,Tempo:60,MeasureStarts:[0,4,8,12],TotalBeats:16),0);
        }));
        AddPreparatoryStudies(lessons);
        AddRepertoire(lessons);
        AddCompletePieces(lessons);
        return lessons;
    }

    private static Score Annotate(Score score,int fifths, int beats = 4, int beatType = 4)
    {
        var written=score.Notes.Select(n=>{var p=ScoreNotation.FromMidi(n.Pitch, preferFlats: fifths < 0);return new WrittenNote(n,p.DiatonicPitch,p.Alter,DisplayDuration:n.Duration);}).ToList();
        var bars=new List<WrittenMeasure>(); var rests=new List<WrittenRest>();
        var length = score.Length;
        var measureLength = beats * 4d / beatType;
        foreach(var hand in new[]{Hand.Right,Hand.Left})
        {
            var notes=score.Notes.Where(n=>n.Hand==hand).OrderBy(n=>n.Beat).ToArray();
            if(notes.Length==0)continue;
            var part=notes[0].Part;var staff=notes[0].Staff;
            for(var b=0d;b<length;b+=measureLength)
            {
                var end = Math.Min(b + measureLength, length);
                bars.Add(new(b, end-b, (int)(b/measureLength)+1, beats, beatType, fifths, part, staff));
                var cursor=b;
                foreach(var note in notes.Where(n=>n.Beat<end && n.Beat+n.Duration>b))
                {
                    if (beats == 6 && beatType == 8 && cursor == b && note.Beat > b + 1.5)
                    {
                        rests.Add(new(b, 1.5, hand, part, staff, "1"));
                        cursor += 1.5;
                    }
                    if(note.Beat>cursor)rests.Add(new(cursor,note.Beat-cursor,hand,part,staff,"1"));
                    cursor=Math.Max(cursor,Math.Min(end,note.Beat+note.Duration));
                }
                if(cursor<end)rests.Add(new(cursor,end-cursor,hand,part,staff,"1",cursor==b));
            }
        }
        return score with{Notation=new(written,rests,bars)};
    }
}

public static class LessonAssessment
{
    public static int Accuracy(int total,int correct,int wrong) => total <= 0 ? 0
        : (int)Math.Floor(100d*Math.Clamp(correct,0,total)/(total+Math.Max(0,wrong)));
    public static bool Passed(int percent,bool finished,bool wholeRun,PracticeMode mode,PracticeMode required)
        => finished && wholeRun && percent>=90 && (required!=PracticeMode.Rhythm || mode==PracticeMode.Rhythm);
}
