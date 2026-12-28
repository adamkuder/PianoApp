# PianoApp

**Nauka gry na pianinie z klawiaturą MIDI i telefonem z Androidem.** Podłącz instrument, wybierz fragment utworu i zagraj jedną ręką. Telefon zagra drugą partię, pokaże, które klawisze nacisnąć i jak długo je trzymać. Gdy opanujesz fragment, możesz połączyć ręce i sprawdzić rytm z metronomem.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/partytura-ciemna.gif">
  <img src="docs/images/partytura-jasna.gif" alt="Dwie pięciolinie z wyróżnionym taktem i linią pozycji. Zielone nuty należą do prawej ręki, niebieskie do lewej." width="100%">
</picture>

*Podgląd zapisu nutowego z wersji 1.1.47 w [jasnym](docs/images/partytura-jasna.gif) i [ciemnym](docs/images/partytura-ciemna.gif) motywie.*

**Android 7.0+** · **C# i .NET 10** · **221 lekcji i etapów** · **20 opracowań** · **6 języków**

[Jak zacząć](#pierwsze-ćwiczenie) · [Repertuar](REPERTOIRE.md) · [Import](#import-własnych-nut) · [Budowanie](#uruchomienie-ze-źródeł) · [Architektura i testy](docs/ARCHITEKTURA.md)

## Pierwsze ćwiczenie

1. Podłącz pianino USB MIDI do telefonu, w razie potrzeby przez adapter OTG. Na ekranie głównym sprawdź nazwę wykrytego instrumentu. Bez pianina możesz wypróbować ćwiczenie na klawiaturze ekranowej.
2. Otwórz **Biblioteka → Pierwsze kroki**. W **Opcjach ćwiczenia** wybierz **Gra → Prawa → Czekaj** i ustaw 60 BPM. Zatwierdź przyciskiem **Zastosuj**.
3. Zagraj wskazane nuty. Naciśnięcie klawisza podczas odliczania pozwala zacząć od razu. Przy akordzie przytrzymaj wszystkie wymagane klawisze jednocześnie.
4. Wybierz **Pętla → Pętla taktów** i ustaw zakres, np. takty 1–2. Po kilku powtórzeniach zmień rękę na **Obie** i przełącz tryb na **Rytm**.
5. Zatrzymaj grę i wróć na ekran główny. Karta **Kontynuuj** pozwoli wrócić do tej samej pozycji z wybraną ręką, tempem, trybem, pętlą i widokiem.

> **Skąd słychać dźwięk?** Własną partię słyszysz z instrumentu. Telefon odtwarza akompaniament drugiej ręki z nagranych próbek fortepianu. Wybranie obu rąk wyłącza akompaniament. Klawiatura ekranowa rejestruje dotyk bez generowania dźwięku granych klawiszy.

## Jak przebiega nauka

| Tryb | Co dzieje się podczas gry | Kiedy go wybrać |
| --- | --- | --- |
| **Czekaj** | Zapis zatrzymuje się przy kolejnej nucie lub akordzie. Powtarzany dźwięk wymaga puszczenia i ponownego naciśnięcia klawisza. | Poznajesz układ palców lub nową partię. |
| **Płynnie** | Utwór biegnie w wybranym tempie. Aplikacja zlicza trafienia, błędy i pominięcia. | Chcesz utrzymać ciągłość mimo pomyłek. |
| **Rytm** | Metronom wyznacza puls. Po trafieniu widzisz, o ile milisekund naciśnięcie wyprzedziło puls lub się spóźniło. | Pracujesz nad precyzją wejść. |

W trybach **Płynnie** i **Rytm** okno trafienia wynosi ±180 ms. Czas przytrzymania każdego klawisza pokazuje osobny pasek. Zbyt wczesne zwolnienie daje wskazówkę i nie obniża wyniku. Aplikacja nie ocenia siły uderzenia, pedału ani użytego palca.

### Praca nad trudnym fragmentem

- **Tempo i start.** Zakres tempa wynosi 30–240 BPM. Skróty zmieniają je co 5 BPM. Odliczanie można ustawić od 0 do 10 sekund, domyślnie trwa 7 sekund.
- **Pętla.** Oba wskazane takty należą do zakresu. Druga ręka powtarza ten sam fragment. Jeśli plik nie zawiera granic taktów, aplikacja dzieli zapis na odcinki po cztery ćwierćnuty.
- **Powtórka po pomyłkach.** Domyślnie po trzech kolejnych błędnych nutach tej samej ręki aplikacja proponuje powrót do taktu pierwszej pomyłki. Kilka prób przy tej samej nucie liczy się jako jeden błąd. Możesz cofnąć się o dodatkowe takty lub wybrać **Graj dalej**.
- **Sygnał błędu.** Próg 0 wyłącza propozycje powtórek. Głośność 0% wycisza sam sygnał, zachowując wskazówkę wizualną i okno powtórki.

### Dwa sposoby czytania nut

**Pięciolinia** pokazuje obie partie, pozycję gry i bieżący takt. Przy imporcie partytury aplikacja zachowuje m.in. metrum, tonację, pauzy i ligatury. Rozmiar nut, rozstaw linii i odstępy w poziomie można zmieniać niezależnie. Ustawienia są zapisywane osobno dla każdego utworu w pionie i poziomie.

**Opadające nuty** trafiają nad odpowiadające im klawisze. Długość paska określa czas trzymania. Niebieski oznacza lewą rękę, a miętowy prawą. Klawiatura dopasowuje zakres do całego utworu, więc zmiana ręki nie przesuwa klawiszy.

## Lekcje i postęp

Katalog w wersji **1.1.48** obejmuje **221 lekcji i etapów**. Każdy etap ma własną instrukcję i wynik.

| Zakres nauki | Liczba | Przykładowe zadania |
| --- | ---: | --- |
| Czytanie nut i rytm | 15 | Klucze, linie dodane, metrum, synkopy |
| Akordy, przewroty i zastosowania | 29 | Budowa akordów, kadencje, przejścia między pozycjami |
| Gamy i współpraca rąk | 5 | C-dur, G-dur, a-moll, długi bas pod melodią |
| Przygotowanie do utworów | 4 | Krótkie ćwiczenia przed rozpoczęciem repertuaru |
| Etapy w utworach | 168 | Gra wybraną ręką, praca nad fragmentami i wykonania całości |

[Repertuar](REPERTOIRE.md) zawiera 20 opracowań. Siedem ma oddzielne etapy na prawą, lewą i obie ręce. Pozostałe trzynaście obejmuje łącznie 134 krótkie fragmenty oraz wykonania całych utworów. W bibliotece można otworzyć cały utwór od razu.

Do zaliczenia potrzeba **co najmniej 90%** w pełnym przebiegu lekcji od początku, bez przewijania i pętli. Uwzględnij rękę wymaganą na danym etapie. Lekcje rytmu wymagają trybu **Rytm**. Aplikacja przechowuje najlepszy wynik, tempo i liczbę pełnych prób osobno dla każdej kombinacji lekcji, ręki i trybu.

## Import własnych nut

Wybierz **Biblioteka → + → Wczytaj plik z nutami**. Możesz od razu wypróbować [przykład na dwie ręce](samples/dwie-rece.musicxml) lub [przykład tekstowy](samples/pierwsze-kroki.txt). Limit wejścia wynosi 8 MiB i obowiązuje także dla partytury XML po rozpakowaniu.

| Format | Obsługa | Na co zwrócić uwagę |
| --- | --- | --- |
| MusicXML i MXL | `.musicxml`, `.xml`, `.mxl` w układzie `score-partwise` | Dobry wybór, gdy zależy Ci na zapisie z pauzami, metrum i podziałem pięciolinii. |
| MuseScore | `.mscz`, `.mscx` w formatach 1.14, 2.06, 3.x i 4.x | Importer wybiera rozpoznane partie fortepianu. Przy nieobsługiwanej wersji wyeksportuj MusicXML. |
| MIDI | `.mid`, `.midi` typu 0 lub 1 z czasem PPQ | Importer odczytuje pierwsze tempo i pomija perkusję. Pomocne są nazwy ścieżek LH i RH. |
| Virtual Piano | `.txt` lub **Wklej zapis nutowy** | Wielkość liter ma znaczenie. Rytm i podział rąk są przybliżone. |

Jeżeli partie się krzyżują, otwórz **Gra → Popraw przypisanie nut do rąk**. Możesz ograniczyć korektę do partii, przedziału czasu i zakresu klawiszy MIDI. Zmiana zapisuje się w bibliotece. Plik źródłowy pozostaje bez zmian.

PDF i zdjęcia wymagają wcześniejszego rozpoznania nut i konwersji do MusicXML. Aplikacja nie rozwija automatycznie wszystkich powtórzeń i ozdobników ani nie odtwarza pełnego układu wydawniczego partytury.

## Biblioteka i dane

Biblioteka, ćwiczenia i akompaniament działają offline, bez zakładania konta. Wyszukiwarka obsługuje tytuły i nazwiska kompozytorów z repertuaru. Dostępne są filtry **Tylko ulubione** oraz **Ostatnio grane**. Pozycja gry jest zapisywana co pięć sekund aktywnej sesji, przy pauzie i po wyjściu z ćwiczenia.

**Biblioteka → + → Eksportuj kopię zapasową** zapisuje utwory, zakładki utworów i ulubione w pliku JSON. Eksport nie obejmuje pełnej historii lekcji. W wersji 1.1.48 aplikacja nie ma funkcji przywracania tej kopii.

Interfejs obsługuje polski, angielski, niemiecki, hiszpański, francuski i japoński.

## Uruchomienie ze źródeł

Do uruchomienia testów wystarczy stabilny **.NET SDK 10** zgodny z [global.json](global.json). Do budowy aplikacji potrzebujesz też pakietu roboczego `android`, Android SDK z platformą i Build Tools 36 oraz JDK 21.

```powershell
git clone https://github.com/adamkuder/PianoApp.git
Set-Location PianoApp
dotnet run --project tests/PianoApp.Tests
dotnet workload install android
dotnet build src/PianoApp.Android -c Debug
```

W Visual Studio otwórz [PianoApp.slnx](PianoApp.slnx), wybierz **PianoApp.Android** jako projekt startowy, a następnie urządzenie lub emulator z Androidem 7.0 lub nowszym. Identyfikator pakietu to `pl.pianoapp.learn`.

Podpisany pakiet Debug znajdziesz w `src/PianoApp.Android/bin/Debug/net10.0-android/pl.pianoapp.learn-Signed.apk`. Skrypt [build.ps1](build.ps1) dodatkowo kopiuje go do `artifacts/PianoApp.apk`. [Instrukcja budowania i testów](docs/ARCHITEKTURA.md#budowanie-na-windows) wyjaśnia, jak wskazać katalogi SDK i JDK.

## Struktura projektu

| Katalog | Odpowiedzialność |
| --- | --- |
| [PianoApp.Core](src/PianoApp.Core) | Import partytur, model nut, lekcje, ocena wykonania, pętle i zakładki. |
| [PianoApp.Android](src/PianoApp.Android) | Natywny interfejs Androida, rysowanie nut, wejście MIDI, audio i zapis danych. |
| [PianoApp.Tests](tests/PianoApp.Tests) | Testy konsolowe uruchamiane przez `dotnet run`, także dla plików przekazanych jako argumenty. |
| [samples](samples) i [tools](tools) | Pliki do prób importu i narzędzia pomocnicze do przygotowania zasobów. |

[Opis architektury](docs/ARCHITEKTURA.md) prowadzi od importu pliku przez ocenę naciśnięcia klawisza po zapis postępu i wskazuje odpowiadające im klasy.

## Źródła i materiały

- **Fortepian** — Salamander Grand Piano, nagrania Yamaha C5 autorstwa Alexandra Holma, CC BY 3.0. [Źródło i opis adaptacji](src/PianoApp.Android/Assets/piano/ATTRIBUTION.txt).
- **Notacja** — krój Bravura firmy Steinberg, [SIL Open Font License 1.1](src/PianoApp.Android/Assets/fonts/Bravura-LICENSE.txt).
- **Partytury** — [wykaz opracowań i źródeł](REPERTOIRE.md) oraz osobne opisy konwersji [Piano Man](src/PianoApp.Core/Scores/README.md) i [Can't Help Falling in Love](src/PianoApp.Core/Scores/Cant-Help-Falling-in-Love.md) z dostarczonych plików PDF.

Dwie ostatnie partytury są osadzone w aplikacji. Przed publicznym udostępnieniem repozytorium lub APK trzeba sprawdzić uprawnienia do rozpowszechniania dołączonych materiałów.
