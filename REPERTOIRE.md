# Utwory do nauki w PianoApp

## Pełne wersje w 1.1.40

Wybierz **Lekcje → Utwory**, rozwiń tytuł i dotknij zakresu taktów. Przed rozpoczęciem fragmentu wybierz rękę. Kolejny fragment otworzy się z tym samym wyborem. W bibliotece ikona lekcji przy utworze prowadzi do jego listy ćwiczeń. Dotknięcie okładki lub tytułu otwiera pełną wersję.

Każdy z poniższych utworów ma od 4 do 30 fragmentów po 2–8 taktów i dodatkową lekcję **Cały utwór**. Wszystkie fragmenty działają offline. Startują o 10 BPM wolniej od tempa z tabeli. Możesz dostosować tempo i zapętlić dowolne takty wewnątrz fragmentu. Numery widoczne na pięciolinii i suwakach odpowiadają pełnej wersji w aplikacji.

Aby zaliczyć fragment, zagraj go od początku do końca wybraną ręką lub obiema, bez przewijania i zapętlania. Wymagany wynik to 90%. Finał zaliczasz obiema rękami. Każdy fragment ma oddzielną zakładkę i wyniki, a finał współdzieli zakładkę z utworem w bibliotece.

### Melodie z prostym akompaniamentem

Każde z pięciu opracowań obejmuje jeden przebieg całej melodii z akompaniamentem przygotowanym dla PianoApp. Przy pieśniach zwrotkowych nie powtarzamy tej samej melodii dla kolejnych zwrotek.

| Utwór | Takty | Fragmenty | BPM | Bezpłatne nuty do porównania |
| --- | ---: | ---: | ---: | --- |
| Sto lat | 8 | 4 | 84 | [Cantorion, melodia tradycyjna](https://cantorion.org/music/4704/Sto-Lat) |
| Happy Birthday to You | 9 | 4 | 72 | [M. J. Hill, IMSLP](https://imslp.org/wiki/Happy_Birthday_to_You_%28Hill%2C_Mildred%29) |
| Amazing Grace | 17 | 4 | 68 | [New Britain, Hymnary](https://hymnary.org/tune/new_britain) |
| Cicha noc | 12 | 5 | 56 | [F. X. Gruber, Stille Nacht, Mutopia](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=81) |
| Greensleeves | 17 | 4 | 60 | [Greensleaves, Mutopia](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=109) |

### Partytury fortepianowe

Źródłem plików MusicXML jest [publiczna biblioteka MuseTrainer](https://github.com/musetrainer/library). Odnośniki w tabeli i przycisk **Nuty źródłowe** w aplikacji prowadzą do oryginalnych plików MXL. Można je otworzyć m.in. w MuseScore. Liczby taktów dotyczą kolejności gry w PianoApp, z uwzględnieniem przedtaktów i rozpisanych powtórzeń.

| Utwór | Takty | Fragmenty | BPM | Oryginalny plik |
| --- | ---: | ---: | ---: | --- |
| C. Petzold, Menuet G-dur | 64 | 16 | 72 | [BWV Anh. 114](https://musetrainer.github.io/library/scores/Bach_Minuet_in_G_Major_BWV_Anh._114.mxl) |
| E. Satie, Gymnopédie nr 1 | 78 | 16 | 60 | [Gymnopédie nr 1](https://musetrainer.github.io/library/scores/Gymnopdie_No._1__Satie.mxl) |
| J. S. Bach, Preludium C-dur | 35 | 9 | 48 | [BWV 846](https://musetrainer.github.io/library/scores/Prelude_I_in_C_major_BWV_846_-_Well_Tempered_Clavier_First_Book.mxl) |
| F. Chopin, Preludium e-moll | 26 | 6 | 54 | [Op. 28 nr 4](https://musetrainer.github.io/library/scores/Prlude_No._4_in_E_Minor_Op._28_-_Frdric_Chopin.mxl) |
| L. van Beethoven, Dla Elizy | 127 | 30 | 52 | [WoO 59](https://musetrainer.github.io/library/scores/Fur_Elise.mxl) |
| L. van Beethoven, Sonata księżycowa, cała I część | 69 | 15 | 58 | [Op. 27 nr 2, I](https://musetrainer.github.io/library/scores/Sonate_No._14_Moonlight_1st_Movement.mxl) |
| F. Chopin, Nokturn Es-dur | 38 | 10 | 54 | [Op. 9 nr 2](https://musetrainer.github.io/library/scores/Chopin_-_Nocturne_Op_9_No_2_E_Flat_Major.mxl) |
| J. S. Bach, Preludium c-moll | 38 | 11 | 56 | [BWV 847](https://musetrainer.github.io/library/scores/Prelude_No._2_BWV_847_in_C_Minor.mxl) |

**Różnice względem plików źródłowych**

- W Menuetcie obie części gramy z powtórzeniem. W „Dla Elizy” rozpisano repetycje z pierwszym i drugim zakończeniem. Wersje skrócone obu utworów nadal mają osobne wpisy.
- W Preludium C-dur przywrócono brakujący takt 26 na podstawie [wydania Mutopii](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=5). W Preludium c-moll pominięto ukryte głosy pomocnicze dublujące akord w takcie 34.
- Wspólny klawisz dwóch głosów wymaga jednego naciśnięcia. Przy zmianach pięciolinii przypisanie rąk opiera się na numerach głosów. Partie ćwiczy się w stałym tempie. Importer pomija przednutki i nie wymaga realizacji ozdobników ani pedału. Przy podziale frazy nuta przetrzymana z poprzedniego fragmentu zaczyna się ponownie na początku ćwiczenia.
- [Skrypt przygotowujący partytury](tools/Prepare-Repertoire.ps1) przyjmuje katalog oryginalnych plików MXL nazwanych identyfikatorami utworów z [katalogu lekcji](src/PianoApp.Core/PianoLessons.CompletePieces.cs). Gotowe pliki w katalogu Scores/Repertoire są wbudowane w aplikację.

## Pierwsze siedem opracowań z wersji 1.1.39

Wybierz **Lekcje → Utwory** i dotknij karty, żeby przeczytać wskazówkę. Każdy utwór ma trzy etapy. Najpierw poznajesz partię prawej ręki, potem lewej, a na końcu łączysz obie. Wersję na obie ręce możesz też od razu otworzyć w bibliotece.

Nuty do gry są częścią aplikacji. Lekcje działają bez internetu. Przycisk **Nuty źródłowe** otwiera w przeglądarce bezpłatny zapis, z którego można skorzystać do porównania. Utwory mają własny podział na etapy i tempa ćwiczebne. W tabeli podano BPM dla partii jednej ręki i dla obu rąk.

| Utwór | Zakres i tempo | Co ćwiczysz | Nuty źródłowe |
| --- | --- | --- | --- |
| Panie Janie | 8 taktów · 64 / 72 BPM | Powtórzenia krótkich fraz, ósemki i wspólne zakończenie w oktawach | [Frère Jacques, Wikimedia Commons, CC0](https://commons.wikimedia.org/wiki/File:Fr%C3%A8re_Jacques.svg) |
| Mrugaj, gwiazdko | 12 taktów · 68 / 76 BPM | Skok o kwintę, zmiana basu co dwa uderzenia i powrót pierwszej melodii | [Ah vous dirai-je, maman, KV 265, Mutopia, Jeffrey Olson](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=2236) |
| Oda do radości | 16 taktów · 72 / 80 BPM | Rytm z kropką, dwa zakończenia frazy i półnuty w basie | [L. van Beethoven, Mutopia, Peter Chubb](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=528) |
| Jingle Bells | Refren, 16 taktów · 80 / 88 BPM | Powtórzenia dźwięku E i rozłożone kwinty | [J. Pierpont, The One Horse Open Sleigh, wydanie z 1857 r., Biblioteka Kongresu](https://www.loc.gov/item/2023812429/) |
| Menuet G-dur | Pierwsza część, 16 taktów · 64 / 72 BPM | Metrum 3/4, F♯ przy kluczu i ośmiotaktowe frazy | [BWV Anh. 114, Mutopia, Allen Garvin](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=75) |
| Dla Elizy | Temat, 9 taktów łącznie z przedtaktem · 44 / 52 BPM | Zmianę E–D♯ i przekazywanie szesnastek między rękami w metrum 3/8 | [L. van Beethoven, WoO 59, Mutopia, Stelios Samelis](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=931) |
| Preludium C-dur | Takty 1–11 · 40 / 48 BPM | Arpeggia złożone z dwóch dźwięków lewej ręki i sześciu prawej | [J. S. Bach, BWV 846, Mutopia, Tobias Erbsland](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=5) |

## O opracowaniach

Wymienione wydania Mutopia Project oznaczono jako *Public Domain*. Aplikacja zawiera zapis nut i rytmu przygotowany do ćwiczeń. Pliki PDF i skany pozostają w archiwach źródłowych.

- Do dwóch melodii tradycyjnych i „Ody do radości” dodano proste partie basowe w C-dur. „Mrugaj, gwiazdko” wykorzystuje francuską melodię znaną także z wariacji Mozarta.
- „Jingle Bells” wykorzystuje popularną wersję melodii refrenu z własnym akompaniamentem. Historyczny druk nosi tytuł „The One Horse Open Sleigh”. Związek obu tytułów opisuje [Biblioteka Kongresu](https://blogs.loc.gov/music/2010/12/jingle-bells/).
- W Menuetcie pominięto ozdobniki i powtórzenie pierwszej części, a bas uproszczono. Wydanie Mutopia figuruje pod nazwiskiem Bacha. W aplikacji podano [Christiana Petzolda jako autora BWV Anh. 114](https://musicbrainz.org/work/4bd80e7d-588e-370c-bba2-23e754d186c0).
- W „Dla Elizy” przedtakt uzupełniono pauzą, więc główny motyw można zapętlić od drugiego taktu. Temat ma krótkie zakończenie bez repetycji.
- W Preludium zachowano kolejność wejść. Uproszczono długości dźwięków lewej ręki, aby ułatwić odczytanie dwóch głosów.

Cztery autorskie ćwiczenia przygotowawcze obejmują rytm z kropką, bas z dwudźwiękami na trzy, naprzemienną grę rąk i łańcuch szesnastek. Można je otwierać w dowolnej kolejności.
