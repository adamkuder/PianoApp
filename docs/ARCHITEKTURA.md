# Jak działa PianoApp

[Wróć do README](../README.md) · [Budowanie na Windows](#budowanie-na-windows) · [Testy](#testy) · [Próba z instrumentem](#próba-z-instrumentem)

Rozwiązanie [PianoApp.slnx](../PianoApp.slnx) składa się z trzech projektów. **PianoApp.Core** przechowuje reguły muzyczne i stan ćwiczenia. **PianoApp.Android** łączy je z ekranem, zegarem, portem MIDI i odtwarzaczem próbek. **PianoApp.Tests** uruchamia silnik bez emulatora i sprawdza też kilka klas interfejsu niezależnych od Androida.

## Od pliku do wykonania

```mermaid
flowchart TD
    file["Plik z nutami"] --> importer["ScoreImporter"]
    importer --> score["Score"]
    lesson["PianoLessons"] --> score
    score --> section["Cały utwór lub PracticeSection"]
    section --> session["PracticeSession"]
    midi["MidiConnection i MidiDecoder"] --> input["MainActivity.NoteChanged"]
    touch["Klawiatura ekranowa"] --> input
    input --> session
    input --> hold["HoldGuide"]
    session --> view["PracticeView"]
    hold --> view
    score --> notation["ScoreNotation"]
    notation --> view
    session --> audio["PianoAccompaniment"]
    session --> result["Wynik i zakładka"]
```

### 1. Dwie reprezentacje nut

[ScoreImporter](../src/PianoApp.Core/ScoreImporter.cs) rozpoznaje nagłówek MIDI, archiwum ZIP, dokument XML lub plik tekstowy. Dla archiwum odczytuje ścieżkę z `META-INF/container.xml`. Gdy tego pliku brakuje, szuka jednej głównej partytury MSCX poza katalogiem `excerpts`. Po wybraniu pliku kontroluje jego rozmiar przed rozpakowaniem treści.

| Wejście | Gdzie szukać logiki |
| --- | --- |
| MusicXML i MXL | [ScoreImporter.cs](../src/PianoApp.Core/ScoreImporter.cs) przelicza czas według `divisions`, przesunięć `backup` i `forward`, akordów i wiązań. |
| MuseScore | [MuseScoreImporter.cs](../src/PianoApp.Core/MuseScoreImporter.cs) odczytuje partie, głosy i grupy rytmiczne. [LegacyMuseScore.cs](../src/PianoApp.Core/LegacyMuseScore.cs) przekształca starszy zapis 1.14 i 2.06. |
| MIDI | [MidiFileImporter.cs](../src/PianoApp.Core/MidiFileImporter.cs) łączy włączenia i wyłączenia dźwięków, zachowując ścieżki i kanały. |
| Virtual Piano | [VirtualPianoImporter.cs](../src/PianoApp.Core/VirtualPianoImporter.cs) interpretuje pojedyncze znaki, akordy w nawiasach kwadratowych, szybkie sekwencje w klamrach i pauzy. |

[Score.Notes](../src/PianoApp.Core/Score.cs) opisuje naciśnięcia klawiszy, a opcjonalny [ScoreNotation](../src/PianoApp.Core/ScoreNotation.cs) przechowuje zapis do narysowania. Gdy dźwięk jest związany przez kreskę taktową, widok potrzebuje dwóch główek i ligatury. Silnik oczekuje jednego naciśnięcia z odpowiednio długim czasem trzymania.

[HandAssignment](../src/PianoApp.Core/HandAssignment.cs) i [edytor podziału rąk](../src/PianoApp.Android/MainActivity.Hands.cs) pozwalają skorygować przypisanie po imporcie. W przypadku krzyżowania się partii można wybrać tylko określoną ścieżkę i przedział czasu. Początek przedziału wchodzi do zakresu, koniec jest wyłączony.

### 2. Zegar i ocena gry

[MidiConnection](../src/PianoApp.Android/MidiConnection.cs) wybiera pierwsze urządzenie widoczne w systemie z portem wyjściowym i otwiera port 0. [MidiDecoder](../src/PianoApp.Core/MidiDecoder.cs) dekoduje komunikaty, a zdarzenia trafiają na główny wątek Androida. Dotyk klawiatury i MIDI korzystają ze wspólnej metody [MainActivity.NoteChanged](../src/PianoApp.Android/MainActivity.cs).

- [PlaybackStart](../src/PianoApp.Core/PlaybackStart.cs) obsługuje start, odliczanie i pauzę. Pierwsze naciśnięcie może zakończyć odliczanie. Przy początkowej pauzie służy wyłącznie do rozpoczęcia gry.
- [PracticeSession](../src/PianoApp.Core/Score.cs) filtruje nuty według ćwiczonej ręki. W trybie oczekiwania sprawdza zbiór trzymanych klawiszy. W trybach czasowych wybiera najbliższą niezaliczoną nutę o danej wysokości w oknie ±180 ms.
- [HoldGuide](../src/PianoApp.Core/HoldGuide.cs) wylicza czas w sekundach jako `długość w ćwierćnutach × 60 / BPM`. Dla długości 2 przy 80 BPM wskaźnik odmierzy 1,5 sekundy, niezależnie od innych głosów.
- [PracticeSection](../src/PianoApp.Core/PracticeSection.cs) wycina zakres, przycina nuty na jego granicach i przesuwa początek fragmentu do zera. [PracticeBookmark](../src/PianoApp.Core/PracticeBookmark.cs) przechowuje pozycję względem całego utworu. Dzięki temu tę samą pętlę można odtworzyć po wznowieniu.

### 3. Powtórki i wynik

[PracticeSession.Retry](../src/PianoApp.Core/PracticeSession.Retry.cs) śledzi serię błędów dla każdej ręki osobno. Poprawienie błędnej nuty pozwala przejść dalej. Serię przerywa trafienie za pierwszym razem. Pominięcie nuty nie wywołuje propozycji powtórki.

Przykładowo, jeśli trzy kolejne pomyłki jednej ręki wypadają w taktach 4, 5 i 6, ustawienie **Takty do powtórki = 1** wskazuje takt 4. Przy wartości **2** ćwiczenie zacznie się od taktu 3, o ile pozwala na to początek pętli lub lekcji. Próg błędów mieści się w zakresie 0–10, zakres powtórki w granicach 1–8 taktów. [RetrySound](../src/PianoApp.Android/RetrySound.cs) obsługuje podgląd sygnału i głośność od 0 do 100%, domyślnie 5%.

[LessonAssessment](../src/PianoApp.Core/PianoLessons.cs) zaokrągla wynik w dół do pełnego procentu. Dla 20 oczekiwanych nut, 19 trafień i jednego błędu wynik wynosi `floor(100 × 19 / (20 + 1)) = 90%`. Pominięte nuty są już w liczbie oczekiwanych. [MainActivity.Lessons](../src/PianoApp.Android/MainActivity.Lessons.cs) sprawdza jeszcze kompletność przebiegu, wybór ręki i wymagany tryb. Przy równym wyniku zapisuje szybsze tempo.

### 4. Widok i dźwięk

[PracticeView](../src/PianoApp.Android/PracticeView.cs) rysuje klawiaturę i nuty na natywnym obiekcie `Canvas`. [NoteWindow](../src/PianoApp.Core/NoteWindow.cs) przechowuje czasy początków oraz najpóźniejszy koniec nuty do danego miejsca. Wyszukiwanie binarne ogranicza rysowanie do widocznego przedziału, zachowując długie nuty rozpoczęte przed lewą krawędzią ekranu.

[StaffNotation](../src/PianoApp.Core/StaffNotation.cs) rozdziela rozmiar symboli i rozstaw linii (po 60–250%) od skali poziomej (36–500%). Ustawienia zachowują się osobno dla obu orientacji. [PracticeView.Staff](../src/PianoApp.Android/PracticeView.Staff.cs) odpowiada za układ pięciolinii, a [FallingNotes](../src/PianoApp.Core/FallingNotes.cs) za położenie opadających nut.

[SampleAccompaniment](../src/PianoApp.Core/PianoSamples.cs) planuje wejścia drugiej ręki. [PianoAccompaniment](../src/PianoApp.Android/PianoAccompaniment.cs) i [PianoSampleBank](../src/PianoApp.Android/PianoSampleBank.cs) odtwarzają je przez Android `SoundPool`. Aplikacja dobiera najbliższą z 32 próbek i koryguje szybkość odtwarzania. W trybie **Czekaj** rozpoczęte nuty mogą wybrzmieć podczas oczekiwania na następne naciśnięcie. Akompaniament nie generuje trafień ucznia.

### 5. Dane lokalne

| Dane | Miejsce i sposób zapisu |
| --- | --- |
| Utwory | [MainActivity](../src/PianoApp.Android/MainActivity.cs) zapisuje `library.json` w prywatnym katalogu aplikacji. Najpierw tworzy plik tymczasowy, a potem zastępuje poprzednią wersję. |
| Zakładki | [MainActivity.Bookmarks](../src/PianoApp.Android/MainActivity.Bookmarks.cs) przechowuje stan ćwiczenia w `songPractice`. Kluczem jest identyfikator utworu, dzięki czemu dwa importy z tym samym tytułem mogą mieć różne ustawienia. |
| Wyniki | Preferencje `lessonProgress` zawierają liczbę prób, najlepszy wynik, tempo i zaliczenie dla wybranej lekcji, ręki i trybu. |
| Eksport | [MainActivity.Library](../src/PianoApp.Android/MainActivity.Library.cs) tworzy `LibraryBackup` w formacie 1. Miejsce docelowe wybiera użytkownik w systemowym oknie Androida. |
| Język | [Localizer](../src/PianoApp.Core/Localizer.cs) korzysta z [katalogu tłumaczeń](../src/PianoApp.Core/Localization/messages.json). Zmiana języka nie zmienia identyfikatorów utworów. |

## Budowanie na Windows

Uruchom polecenia z katalogu głównego projektu. [global.json](../global.json) wybiera stabilne SDK z linii .NET 10. W `dotnet workload list` powinien być widoczny pakiet `android`.

```powershell
dotnet --version
dotnet workload list
dotnet build src/PianoApp.Android -c Debug
```

Jeśli automatyczne wykrywanie SDK zawiedzie, wskaż oba katalogi. Poniżej są ścieżki użyte podczas weryfikacji wersji 1.1.48. Numer katalogu JDK zależy od instalacji.

```powershell
$androidSdk = 'C:\Program Files (x86)\Android\android-sdk'
$javaSdk = 'C:\Program Files\Android\openjdk\jdk-21.0.13.1'
.\build.ps1 -AndroidSdk $androidSdk -JavaSdk $javaSdk
```

[Skrypt](../build.ps1) wykonuje testy, następnie buduje Debug i kopiuje podpisany APK do `artifacts/PianoApp.apk`. Parametr `-JavaSdk` nadpisuje starszą ścieżkę domyślną w skrypcie. Przy samym `dotnet build` te same ścieżki można przekazać przez `"-p:AndroidSdkDirectory=$androidSdk"` i `"-p:JavaSdkDirectory=$javaSdk"`.

Do instalacji na wybranym urządzeniu testowym z włączonym debugowaniem USB można użyć ADB z Android SDK.

```powershell
& "$androidSdk\platform-tools\adb.exe" devices
& "$androidSdk\platform-tools\adb.exe" install -r .\artifacts\PianoApp.apk
```

## Testy

[PianoApp.Tests](../tests/PianoApp.Tests/PianoApp.Tests.csproj) jest programem konsolowym. Przy niepowodzeniu kończy działanie z kodem błędu. Argumenty po `--` dodają osobny test importu każdego podanego pliku.

```powershell
dotnet run --project tests/PianoApp.Tests
dotnet run --project tests/PianoApp.Tests -- samples/dwie-rece.musicxml samples/pierwsze-kroki.txt
```

Dla wersji 1.1.48 pierwszy przebieg obejmuje 130 testów, a drugi 132. Przykład MusicXML daje 6 nut, w tym 2 dla lewej ręki. Przykład tekstowy daje 12 nut, w tym 4 dla lewej ręki.

| Obszar | Zestaw testów |
| --- | --- |
| Import, silnik gry, MIDI, biblioteka i widoczność nut | [Program.cs](../tests/PianoApp.Tests/Program.cs) |
| Starsze i nowsze wersje MuseScore | [MuseScoreTests.cs](../tests/PianoApp.Tests/MuseScoreTests.cs) |
| Pisownia nut, pauzy i ligatury | [NotationTests.cs](../tests/PianoApp.Tests/NotationTests.cs) |
| Fragmenty repertuaru i kompletność opracowań | [CompletePieceTests.cs](../tests/PianoApp.Tests/CompletePieceTests.cs) |
| Powtórki po błędach i odliczanie | [MeasureRetryTests.cs](../tests/PianoApp.Tests/MeasureRetryTests.cs), [PlaybackStartTests.cs](../tests/PianoApp.Tests/PlaybackStartTests.cs) |

Debug zbudowany z czystej kopii źródeł przy użyciu SDK .NET 10.0.405 wygenerował trzy ostrzeżenia CA1422. Dwa dotyczą obsługi urządzeń w [MidiConnection](../src/PianoApp.Android/MidiConnection.cs), a jedno wywołania `OnBackPressed` w [MainActivity.Screens](../src/PianoApp.Android/MainActivity.Screens.cs). Kompilator oznacza te wywołania jako przestarzałe od Androida 13.

## Próba z instrumentem

Testy konsolowe nie mierzą opóźnienia telefonu, brzmienia próbek ani zachowania fizycznego portu MIDI. Po zainstalowaniu aplikacji sprawdź następujące przypadki.

1. Włącz **Pierwsze kroki** w trybie **Czekaj**. Przy obu rękach naciśnij tylko jeden z wymaganych klawiszy. Dopiero dołożenie drugiego powinno przesunąć zapis.
2. Podłącz pianino przez USB OTG. Sprawdź nazwę urządzenia i reakcję na puszczenie klawisza. Odłączenie instrumentu podczas gry powinno zatrzymać ćwiczenie. Aplikacja nie ma własnego ekranu parowania Bluetooth.
3. Wybierz prawą rękę, ustaw pętlę dwóch taktów i sprawdź akompaniament. Zmień tempo. Przejdź do obu rąk i upewnij się, że podkład zniknął.
4. Ustaw próg powtórki na 1 i głośność na 0%. Pomyłka powinna nadal wywołać ostrzeżenie wizualne i propozycję powtórki.
5. Zmień widok i orientację, przerwij ćwiczenie w połowie pętli, otwórz aplikację ponownie i sprawdź **Kontynuuj**. Po eksporcie biblioteki sprawdź, czy JSON zawiera właściwe utwory, zakładki i ulubione.
