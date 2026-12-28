# Piano • nauka gry na Androidzie

Natywna aplikacja C# / .NET 10 Android, Android 7.0+ (API 24). Interfejs korzysta z języka systemu i obsługuje polski, angielski, hiszpański, francuski, niemiecki oraz japoński. Biblioteka działa lokalnie, bez konta i serwera.

## Funkcje

- Automatyczne wykrywanie MIDI udostępnionego przez Android, odbiór Note On/Off i pauza po odłączeniu. Docelowo telefon USB host/OTG → pianino USB MIDI.
- Czekanie na nutę lub cały akord; powtarzana nuta wymaga ponownego naciśnięcia.
- Gra bez czekania oraz nauka rytmu z metronomem i oceną czasu ±180 ms.
- W ustawieniach **„Powtórka po pomyłkach”** wybierasz, po ilu kolejnych błędnych nutach tej samej ręki gra zaproponuje powtórkę (1–10, domyślnie 3). Wartość **0** wyłącza okno i zachowuje liczenie błędów w wyniku. Kilka nietrafionych prób przy jednej nucie to jeden błąd. Ten sam dźwięk zapisany później liczy się osobno. Poprawienie nuty pozwala grać dalej, a serię danej ręki zeruje dopiero nuta zagrana poprawnie za pierwszym razem. Pominięte nuty nie wywołują okna. Przy akordach aplikacja przypisuje pomyłkę do najbliższego oczekiwanego dźwięku.
- Tuż przed oknem powtórki gra się zatrzymuje, a ostatnia błędna nuta podświetla się na czerwono. Pięciolinie lekko drżą przez 0,3 s i słychać krótki sygnał. Klawiatura pozostaje nieruchoma. Ustawienie progu błędów na **0** wyłącza też oba efekty.
- Suwak **„Głośność efektu”** w sekcji **„Powtórka po pomyłkach”** pozwala odsłuchać sygnał podczas przesuwania i ustawić poziom od 0 do 100% (domyślnie 5%). **0%** wycisza tylko sygnał. Ustawienia główne zapamiętują głośność po puszczeniu suwaka, a w opcjach ćwiczenia zatwierdzasz ją przyciskiem „Zastosuj”. Poziom jest wspólny dla utworów i lekcji.
- **„Takty do powtórki”** liczymy wstecz od taktu z pierwszym błędem w serii (1–8 taktów, domyślnie 1). Jeśli trzy kolejne błędne nuty wypadną w taktach 4, 5 i 6, przy domyślnym ustawieniu zobaczysz „Powtórz od taktu 4”. Przy ustawieniu 2 taktów zaczniesz od taktu 3. Powtórka sięga najwyżej do początku utworu, lekcji lub pętli. Po odliczaniu grasz dalej z tym samym tempem, wyborem rąk i pętlą. Wyniki wcześniejszych taktów i liczba błędnych nut zostają zachowane. Każde nowe przejście pozwala ponownie spróbować zagrać nuty bezbłędnie. **„Graj dalej”** lub zamknięcie okna wznawia grę od miejsca zatrzymania bez odliczania.
- Po otwarciu utworu z biblioteki, rozpoczęciu lekcji lub wybraniu „Kontynuuj” masz domyślnie 7 sekund na przygotowanie. Suwak **„Odliczanie przed grą”** w ustawieniach pozwala wybrać od 0 do 10 sekund. Przy 0 s gra rusza od razu. Naciśnięcie klawisza na ekranie lub pianinie MIDI kończy odliczanie i pozwala od razu zagrać pierwszą nutę lub akord. W trybach „Płynnie” i „Rytm” sygnały metronomu mieszczą się w wybranym czasie.
- Pauza podczas odliczania anuluje start. Wznowienie już rozpoczętej gry i kolejne powtórzenia pętli są natychmiastowe. Po imporcie nowego pliku odliczanie uruchamia przycisk odtwarzania.
- Lewa ręka, prawa albo obie. Tempo 30–240 BPM, pauza, restart, ćwiczenie wbudowane.
- Wizualizacja pianolowa z długościami nut. Klawiatura automatycznie obejmuje pełne oktawy od najniższej do najwyższej nuty utworu, również po imporcie i otwarciu biblioteki. Wszystkie klawisze mieszczą się na szerokości widoku; przy dużym zakresie są węższe. Zakres nie zmienia się przy wyborze ręki.
- Czas trzymania w sekundach obliczany z długości nuty i BPM. Odliczanie i płynnie przesuwający się pasek na każdym klawiszu, komunikat przy zbyt wczesnym puszczeniu. Osobne czasy dla nut akordu i zachodzących na siebie głosów. Pauza zatrzymuje odliczanie; restart i odłączenie MIDI je czyszczą.
- Import MuseScore (.mscz/.mscx, formaty 1.14, 2.06, 3.x i 4.x), MusicXML (.musicxml/.xml), MXL, MIDI typu 0/1 PPQ i Virtual Piano (.txt lub wklejenie). Limit 8 MB.
- Biblioteka w prywatnym katalogu aplikacji, dostępna offline.

## PlayPianoSheets

Na https://playpianosheets.com wybierz utwór i „Copy sheet”. W aplikacji: „Wklej nuty”, tytuł i sam zapis. `abc` = kolejne klawisze, `[abc]` = akord, `{abc}` = szybka sekwencja, `-` = pauza. Import nie pobiera automatycznie adresów stron.

To zapis Virtual Piano/Roblox, nie pełna partytura: standardowe mapowanie C2–C7, rytm przybliżony (znak = pół uderzenia, szybka sekwencja = ćwierć), podział rąk przy C4. Wielkość liter ma znaczenie. Do dokładniejszej nauki rytmu wybierz MusicXML.

## Ograniczenia

### Widok i przewijanie (1.0.3)

Nuty opadają z góry w dół bezpośrednio nad przypisanym klawiszem (również czarnym). Lewa ręka jest niebieska, prawa miętowa; przypisanie pochodzi z nuty, nie z jej wysokości. Długość paska pokazuje czas trzymania. Po naciśnięciu jego górny koniec płynnie opada w stronę klawiatury wraz z upływem pozostałego czasu. Klawiatura ma 70 dp wysokości zamiast 105 dp, czarne klawisze 42 zamiast 63 dp. W trybie oczekiwania widok płynnie dochodzi do kolejnej nuty i tam czeka.

Przeciągnij pięciolinię w bok lub użyj kółka myszy, by obejrzeć dalszy zapis. Linia pozycji jest złota na jasnym tle i lawendowa na nocnym. Przycisk „Wróć do gry” przywraca śledzenie bieżącej pozycji.

Dolny suwak pozycji przewija utwór w obie strony. W widoku opadających nut można też przeciągać zapis lub użyć kółka myszy. Podczas przewijania utworu zegar zatrzymuje się, a po zakończeniu gestu gra automatycznie wraca do poprzedniego stanu. Wybrany zostaje początek najbliższego wcześniejszego zdarzenia nutowego dla wybranej ręki. Wyniki fragmentu i odliczanie trzymania zaczynają się od nowa. Wyjście z aplikacji, odłączenie MIDI lub przejście na inną stronę anulują automatyczne wznowienie.

### Ekran główny i ćwiczenia (1.1.36)

„Kontynuuj” otwiera ostatnio grany utwór lub lekcję z zapisanym taktem, ręką, tempem, pętlą i widokiem. Po ukończeniu utworu pojawia się „Zagraj ponownie”. Karty „Czytanie nut”, „Akordy” i „Utwory” pokazują liczbę zaliczonych lekcji i otwierają odpowiednią listę. Dotknij wskaźnika MIDI, żeby sprawdzić połączenie. Orientacja, pomoc i informacje o brzmieniu są pod ikoną ustawień.

Nad nutami znajdziesz tytuł, tempo, rękę i tryb gry. Ikona suwaków rozwija wybór ręki i zmianę tempa co 5 BPM. W widoku pięciolinii ikona księżyca lub słońca zmienia tło dla bieżącego utworu. Delikatny kolor wyróżnia aktualny takt. W trybie „Czekaj” oczekiwana nuta pulsuje, gdy lekcja pozwala na podpowiedzi. Poprawnie wciśnięty klawisz i znacznik na pięciolinii mają kolor `#ADFF2F`.

Dolny pasek służy do odtwarzania, przewijania i ustawiania pętli. Dotknij ikony powtarzania, wybierz „Pętla taktów” i ustaw zakres suwakami „Od taktu” i „Do taktu”. Strzałka po prawej chowa górny pasek. Przycisk klawiatury przenosi się wtedy na dół, żeby można było niezależnie wysuwać klawisze.

### Biblioteka i lekcje (1.1.37)

W bibliotece dotknij okładki lub tytułu, aby otworzyć utwór. Gwiazdka obok tytułu dodaje utwór do ulubionych. Wybierz „Tylko ulubione” albo ikonę historii, żeby zobaczyć odpowiednią listę. Ponowne dotknięcie aktywnego filtra wyświetla wszystkie utwory. Lupa otwiera pole wyszukiwania. Możesz zmienić filtr bez ponownego wpisywania tytułu.

Pod przyciskiem „+” znajdziesz import pliku, wklejanie zapisu i eksport kopii zapasowej. Kosz obok utworu otwiera pytanie o potwierdzenie. Usunięcie wpisu z biblioteki pozostawia plik źródłowy na telefonie. Ćwiczenie „Pierwsze kroki” pozostaje dostępne.

W zakładce „Lekcje” wybierz „Czytanie nut”, „Akordy”, „Utwory” albo „Wszystkie”. Ostatni widok zawiera również rytm, gamy i współpracę rąk. Miętowy pasek wyróżnia ostatnio ćwiczoną, niedokończoną lekcję bez zaliczenia. Jeśli takiej nie ma, wskazuje pierwszą niezaliczoną lekcję. Znak ✓ oznacza zaliczenie.

Dotknij karty lekcji, aby przeczytać instrukcję, sprawdzić wynik i wybrać rozpoczęcie od początku lub wznowienie. Pod ikoną suwaków znajdziesz wybór ręki i zasady zaliczenia. Strzałka powrotu z ćwiczenia prowadzi do ekranu, z którego je otwarto.

### Utwory do nauki (1.1.40)

W „Lekcje → Utwory” znajdziesz cztery ćwiczenia przygotowawcze i [20 opracowań z odnośnikami do bezpłatnych nut](REPERTOIRE.md). Rozwiń kartę utworu, aby zobaczyć jego lekcje i postęp. Pierwsze siedem opracowań ma osobne etapy na prawą rękę, lewą i obie razem.

W 13 nowych wersjach możesz przećwiczyć po 2–8 taktów dowolną ręką, a na końcu zagrać całość obiema rękami. Każdy z 134 fragmentów ma osobny wynik i zakładkę. Do zaliczenia potrzeba co najmniej 90% w pełnym przebiegu lekcji. Przedtakt liczy się jako pierwszy takt. Wszystkie nuty do gry działają offline.

W bibliotece wyszukaj tytuł lub nazwisko kompozytora. Ikona lekcji przy utworze otwiera jego etapy. Tytuł i okładka prowadzą bezpośrednio do gry. Wersja z biblioteki i ostatni etap tego samego utworu mają wspólną zakładkę. Usunięcie utworu z biblioteki pozostawia lekcje i ich postęp.

### Ustawienia i opcje ćwiczeń (1.1.45)

Koło zębate na ekranie głównym otwiera ustawienia odliczania, powtórek i orientacji, pomoc oraz informacje o brzmieniu. Zmiany czasu odliczania i ustawień powtórek zapisują się tu automatycznie dla wszystkich utworów i lekcji. Podczas gry ta sama ikona otwiera opcje ćwiczeń. W szerokim oknie sekcje znajdują się po lewej stronie, w wąskim nad formularzem.

- **Gra** pozwala wybrać rękę, tryb gry i tempo. Tutaj też znajdziesz te same suwaki odliczania i powtórek oraz edytor podziału nut między ręce.
- **Pętla** pokazuje liczbę taktów utworu i pozwala ustawić powtarzany fragment. Z dolnego paska gry możesz otworzyć to ustawienie bezpośrednio.
- **Widok** pozwala wybrać sposób wyświetlania nut i niezależnie ustawić wielkość symboli, rozstaw linii i odstępy w poziomie.

Możesz przełączać sekcje przed zatwierdzeniem zmian. „Zastosuj” zapisuje ustawienia, a „×” zamyka okno bez ich zapisywania. „Od początku” uruchamia ćwiczenie od początku z dotychczasowymi ustawieniami. Korektę podziału rąk zapisujesz osobno w edytorze.

Po zakończeniu utworu aplikacja pokazuje osobno trafienia, błędne nuty i pominięte nuty. Formularze importu i edycji wyświetlają błędy przy wprowadzanych danych. Systemowy wybór pliku i miejsca zapisania kopii obsługuje Android.

Wybierz „Gra” i „Popraw przypisanie nut do rąk”, aby przypisać partię, ścieżkę lub głos do ręki. Możesz ograniczyć zmianę do wybranego czasu i zakresu klawiszy MIDI (60 = C4). Podaj czas w sekundach przy aktualnym tempie. Liczy się początek nuty. Korekta zachowuje rytm i wysokości oraz zapisuje się w bibliotece.

„Piano Man” Billy’ego Joela nie jest dołączony do APK. Znalezione wydania Piano Solo: https://www.halleonard.com/product/351298/piano-man i https://www.sheetmusicplus.com/en/product/piano-man-19448239.html. Nie zweryfikowano pełnego podziału rąk tego opracowania ani dostępnego pliku MusicXML/MIDI do redystrybucji. Do importu potrzebny jest plik dostarczony przez użytkownika.

Po zakończeniu utworu możesz zagrać „Od początku” albo wybrać „Następny utwór”. W lekcjach możesz też przejść do następnej lekcji, jeśli jest dostępna.


Oprawa: ciemne studio, granatowe karty, miętowe i niebieskie akcenty, własna grafika muzyczna rysowana natywnie. Inspiracja układem opadających nut: https://www.synthesia.app/About. Bez kopiowania grafik i znaków firmowych.

Importer obsługuje także pauzy zapisane znakami `–`, `—`, `‐`, `‑`, `‒` i `−`. Znaki `?` są pomijane z informacją o ich liczbie; nie mają przypisanej wysokości dźwięku w obsługiwanym mapowaniu. Pozostałe nuty akordów pozostają bez zmian. Cały zgłoszony zapis jest objęty testem regresji w `tests/PianoApp.Tests/Fixtures/user-sheet.txt`.

- PDF/zdjęcia wymagają wcześniejszej konwersji OMR do MusicXML i sprawdzenia nut. Nie ma wbudowanego OMR.
- Biblioteka zawiera „Piano Man — Billy Joel (PDF)” z dostarczonego czterostronicowego opracowania. Podział rąk pochodzi z pięciolinii, nie z progu C4. Szczegóły konwersji i ograniczenia: `src/PianoApp.Core/Scores/README.md`.
- Biblioteka zawiera też „Can't Help Falling in Love — Elvis Presley (fortepian)” z dostarczonego PDF: 23 takty 12/8, właściwe partie RH/LH ze środkowej i dolnej pięciolinii, bez osobnej partii wokalnej. Tempo ćwiczeniowe 90 BPM (ćwierćnuta). Szczegóły: `src/PianoApp.Core/Scores/Cant-Help-Falling-in-Love.md`.
- W sekcji „Widok” wybierz opadające paski albo zapis na pięciolinii. Zmiana widoku zachowuje bieżącą pozycję gry, skalę klawiatury i podświetlenia.
- MusicXML: score-partwise, akordy, pauzy, backup/forward, divisions, wysokość i wiązania tie. W partii wielopięcioliniowej staff 1 = prawa, 2 = lewa. Dla pojedynczej pięciolinii: nazwa LH/RH, następnie początkowy klucz F/G, a przy braku danych przybliżony próg C4. Druga partia nie jest już automatycznie lewą ręką. Repetycje, ozdobniki i zmiany tempa nie są rozwijane. Nietypowe orkiestracje wymagają przygotowania partii fortepianowej.
- MIDI: nazwy ścieżek Left/Right i LH/RH wyznaczają ręce; bez oznaczeń stosowany jest przybliżony próg C4. Zachowane ścieżki i kanały umożliwiają ręczną korektę. Pierwsze tempo, perkusja pomijana.
- Punktacja nadal ocenia moment naciśnięcia. Długość trzymania ma osobną wskazówkę wizualną i komunikat przy skróceniu o ponad 80 ms; nie zmienia punktacji ani nie blokuje następnych głosów. Dynamika i pedał nie są oceniane. W Virtual Piano długość pozostaje umowna, zgodnie z importerem.
- Bluetooth bez własnego skanowania/parowania. Potrzebny test konkretnego telefonu, adaptera i pianina.
- Przy wyborze jednej ręki druga gra automatycznie z telefonu przez odtwarzacz nagranych próbek Salamander Grand Piano (Yamaha C5, Alexander Holm, CC BY 3.0). Działa offline, uwzględnia tempo, długości, akordy i przewijanie. Głośność reguluje się przyciskami multimediów telefonu. „Obie ręce” wyłącza akompaniament. W trybie Czekaj oczekiwanie blokuje tylko rozpoczęcie kolejnych fragmentów podkładu. Nuty już rozpoczęte grają przez cały zapisany czas, także gdy uczeń zatrzyma się przy następnym klawiszu. Fragmenty mogą wybrzmiewać równolegle; nuty trzymane przez kilka taktów nie są ponownie uruchamiane przy każdym kroku. Po zakończeniu nuty głośność łagodnie opada przez 650 ms. Naturalne wybrzmiewanie nagrania jest zachowane; próbki nie są zapętlane. Koniec ćwiczenia czeka również na zakończenie podkładu. Pauza, przewijanie, wyjście z ekranu, utrata MIDI i przejście aplikacji do tła zatrzymują dźwięk. Próbki są dołączone do APK i ładowane przez SoundPool. Zestaw zawiera jedną warstwę dynamiki, nagrania co trzy półtony oraz transponowane skrajne próbki dla pełnego zakresu MIDI. Format mono PCM 22050 Hz, maksymalnie 20 sekund na próbkę, mieści się w limicie pamięci SoundPool na jeden dźwięk. Opóźnienie zależy od telefonu; sterowanie pauzą sprawdzane jest w pętli ok. 16 ms. Źródła i licencja: Assets/piano/ATTRIBUTION.txt oraz przycisk informacji o brzmieniu w menu. Skrypt tools/prepare_piano_samples.py odtwarza konwersję z nagrań Tonejs/audio/salamander. Akompaniament nie jest wysyłany do pianina ani zaliczany jako naciśnięcia ucznia. Własne nuty ucznia słychać z instrumentu; dotykowa klawiatura testowa pozostaje bezgłośna.
- Zmiana utworu, tempa lub trybu rozpoczyna sesję od nowa. Biblioteka pozostaje po restarcie, aktywna sesja nie.
- W sekcji „Pętla” wybierz zakres od pierwszego do ostatniego taktu włącznie, np. 2–6. Pętla obejmuje też akompaniament drugiej ręki. Kolejne obiegi zerują ocenę i pomijają odliczanie. Długie nuty są przycinane na granicach fragmentu. Jeśli utwór nie ma zapisanych granic taktów, aplikacja dzieli go na grupy po cztery ćwierćnuty. Wybór „Cały utwór” przywraca zwykłe zakończenie z menu.

## Lekcje akordów

Menu główne → Lekcje • nauka akordów: C, F, G, Am, Em, Dm, D, A, E, Hm (ang. Bm), G7, C7, D7, A7 i E7.
Każdy akord ćwiczony jest czterokrotnie w pozycji zasadniczej. Dodatkowo dostępne są progresje C–G–Am–F, Am–F–C–G oraz C–F–G7–C, każda w dwóch obiegach.
Lekcja startuje w trybie Czekaj, przy 60 BPM, dla ręki wybranej na ekranie lekcji. Klawisze akordu należy trzymać razem, a przed kolejnym powtórzeniem zwolnić. Po ćwiczeniu dostępna jest następna lekcja; opcje gry pozwalają ćwiczyć pojedynczy akord w pętli jednej sekcji. Lekcje nie są zapisywane jako importowane utwory.

## Budowanie aplikacji

.NET SDK 10 z pakietem roboczym `android`, Android SDK platform 36 / build-tools 36 i JDK 21. Plik `global.json` wybiera najnowsze zainstalowane stabilne SDK z linii .NET 10.

```powershell
dotnet run --project tests/PianoApp.Tests
dotnet build src/PianoApp.Android -c Debug
```

Jeśli SDK nie zostanie wykryte, dodaj `-p:AndroidSdkDirectory="ścieżka" -p:JavaSdkDirectory="ścieżka"`. Debug APK zawiera biblioteki i podpis deweloperski. Publikacja sklepowa wymaga własnego klucza i wydania Release.

`PianoApp.Core`: importery i silnik. `PianoApp.Android`: interfejs, MIDI, biblioteka. `PianoApp.Tests`: wykonywalne testy bez dodatkowego frameworka, kod niezerowy przy błędzie.

## Test urządzenia

1. Zainstaluj podpisany APK. Włącz ćwiczenie i sprawdź dotykiem C3+C4, następnie C3+D4.
2. Podłącz pianino USB MIDI przez OTG. Sprawdź nazwę, naciśnięcia/zwolnienia, akordy, powtarzane nuty i odłączenie w trakcie ćwiczenia.
3. Sprawdź obie ręce osobno, metronom, zmianę tempa, pauzę i powrót z tła.
4. Importuj MusicXML/MXL/MIDI/TXT; uruchom aplikację ponownie i sprawdź bibliotekę.

Kompilacja i testy logiki nie zastępują testu fizycznego MIDI ani interfejsu na telefonie.

## Źródła

- https://developer.android.com/reference/android/media/midi/MidiManager
- https://www.w3.org/2021/06/musicxml40/musicxml-reference/elements/backup/
- https://playpianosheets.com/sheets/fur-elise (składnia Virtual Piano)


### Import MuseScore (od 1.1.15)

Biblioteka → Wczytaj plik z nutami przyjmuje MSCZ oraz nieskompresowany MSCX bez instalowania MuseScore na telefonie. Limit 8 MB dotyczy zarówno pliku, jak i XML po rozpakowaniu. Obsługiwane są formaty MuseScore 1.14, 2.06, 3.x i 4.x.

Importer odczytuje pięciolinie, głosy, akordy, pauzy, przedtakty, zmiany metrum, kropki, zagnieżdżone grupy rytmiczne i ligatury. Zachowuje rzeczywiste granice taktów do ćwiczenia sekcji. Dla rozpoznanych partii fortepianu pomija inne instrumenty, np. wokal. Górna pięciolinia partii oznacza prawą rękę, dolna lewą, także przy krzyżowaniu zakresów dźwięków. Zapis nut przeniesionych graficznie na drugą pięciolinię zachowuje rękę głosu źródłowego. Podział można zmienić w opcjach aplikacji.

Odtwarzane jest pierwsze tempo. Repetycje i ozdobniki nie są rozwijane; dynamika, pedał i artykulacja nie są odtwarzane. Skrótowe powtórzenia taktów oraz nieobsługiwany rytm/ligatury wywołują komunikat o potrzebie eksportu do MusicXML zamiast cichego pomijania nut.

Format sprawdzono względem oficjalnego kodu i przykładów MuseScore: https://github.com/musescore/MuseScore/tree/v4.4.4/src/engraving oraz https://musescore.org/en/handbook/4/file-formats. Dodatkowe lokalne pliki można sprawdzić poleceniem `dotnet run --project tests/PianoApp.Tests -- <plik.mscz>`; utwory testowe użytkownika nie są dołączane do pakietu aplikacji.

Od 1.1.16 widok pięciolinii dopasowuje wspólną skalę obu rąk do dostępnej wysokości zamiast dzielić ją na równe pola. Maksymalny odstęp między liniami wzrósł z 16 do 24 dp, a wolne miejsce między zakresami nut ograniczono do 10 dp. Trzonki wysokich nut biegną w dół. Rozstaw w poziomie wynosi 40–88 dp na ćwierćnutę (około sześciu lub więcej uderzeń na szerokim ekranie); widoczny zakres i przewijanie korzystają z tej samej skali.

Od 1.1.17, wyłącznie przy dwóch rękach w orientacji poziomej, rozmiar symboli nut jest liczony osobno dla każdej ręki tak jak w widoku jednej ręki. Główki, trzonki, chorągiewki, kropki i znaki chromatyczne są większe, natomiast pionowe pozycje wysokości dźwięków pozostają zwarte. Symbole mogą nakładać się między partiami i nie są obcinane na granicy pięciolinii. Widok pionowy oraz widok pojedynczej ręki zachowują dotychczasowe skalowanie.

Od 1.1.18 zapis nutowy używa kroju Bravura (Steinberg, SIL OFL 1.1), dołączonego offline wraz z licencją w Assets/fonts. Klucze, główki nut, chorągiewki, kropki i znaki chromatyczne są znakami SMuFL; trzonki korzystają z punktów mocowania kroju. Sąsiednie krótkie nuty tego samego głosu otrzymują wspólne belki w obrębie ćwierćnuty. Akordy, przerwy i różne głosy nie są łączone. To automatyczne uproszczone belkowanie, a nie odtworzenie oryginalnego składu partytury; model nadal nie przechowuje oryginalnych pauz, znaków przykluczowych i belek. Zachowano kolory rąk i większe symbole dla obu rąk w poziomie. Rozmiar oraz układ pionowy nie zostały zmienione.

### Partytura i powiększanie (1.1.19)

Import MusicXML/MXL i MuseScore 3/4 zachowuje teraz osobny model zapisu: pisownię dźwięków (np. B zamiast A♯), znaki tonacji, metrum, pauzy i nuty połączone ligaturą. Odtwarzanie i ocena nadal traktują związaną nutę jako jedno naciśnięcie. Wyświetlane są kreski i numery taktów; bieżące metrum i tonacja pozostają przy kluczu. Przypadkowe znaki są pamiętane w obrębie taktu. Sekcje zachowują oryginalne numery taktów i tonację.

W sekcji „Widok” osobno ustawisz rozmiar nut (60–250%), rozstaw linii pięciolinii (60–250%) i odstępy w poziomie (36–500%). Aplikacja zapamiętuje je dla każdego utworu osobno w pionie i poziomie. Gest dwoma palcami zmienia wielkość nut i pozwala przesunąć widok w pionie.

Starsze wpisy biblioteki MSCZ/MusicXML wymagają ponownego importu, ponieważ wcześniejsza wersja nie zapisywała danych graficznych. Dane obu wbudowanych utworów są uzupełniane automatycznie, z zachowaniem przypisania nut do rąk. Dla MIDI/TXT nie są zgadywane znaki tonacji, metrum ani pauzy. Nadal jest to przewijany zapis edukacyjny, nie dokładna kopia składu źródłowego: repetycje, zmiany klucza, niestandardowe tonacje i pełne formatowanie wydawnicze nie są odtwarzane.

Od 1.1.20 na ekranie gry przy prawej krawędzi znajdują się rozwijane przyciskiem „Skróty” przełączniki L / L+P / P, tempo −5 / +5 BPM (30–240 BPM) i Ukryj/Pokaż klawisze. Wybrana ręka jest podświetlona. Zmiana ręki/tempa rozpoczyna ocenę od najbliższego wcześniejszego zdarzenia nutowego bieżącego fragmentu, aktualizuje akompaniament i zachowuje stan gra/pauza. Pętla pozostaje wybrana. Brak nut wybranej ręki pozostawia ustawienia bez zmian i wyświetla komunikat. Schowanie klawiatury zwiększa obszar nut o 70 dp; wejście MIDI nadal działa. Widoczność klawiatury i rozwinięcie skrótów są zapamiętywane. Przyciski są osobnymi półprzezroczystymi nakładkami, bez wspólnego tła panelu.

### Starsze pliki MuseScore (1.1.22)

Importer MSCZ/MSCX obsługuje również format 1.14 z MuseScore 1.3: płaski zapis taktów, definicje triol, ligatury, starszy zapis metrum i tonacji oraz przypisanie rąk według pięciolinii. Sprawdzono import pliku Great Fairy Fountain Theme.mscz: 9 taktów, 36 ćwierćnut, 253 ataki (152 prawa / 101 lewa), 262 zapisane główki nut. Repetycje nadal nie są rozwijane; pozostałe ograniczenia zapisu edukacyjnego pozostają bez zmian.

### Lekcje i postęp (1.1.21)

Katalog obejmuje 33 lekcje: 3 ćwiczenia czytania nut, 4 rytmiczne, dotychczasowe 18 lekcji akordów, 3 lekcje przewrotów, gamy C-dur/G-dur/a-moll naturalna oraz 2 ćwiczenia współpracy rąk. Każda lekcja ma instrukcję, zalecaną rękę i tryb. Instrukcja jest też w opcjach gry. Wybrane ćwiczenia i gamy mają cyfry palcowania na pięciolinii (1 = kciuk, 5 = mały); aplikacja nie rozpoznaje użytego palca. Można ćwiczyć każdą lekcję dowolną ręką.

Postęp jest lokalny w SharedPreferences lessonProgress i przetrwa aktualizację aplikacji oraz jej ponowne uruchomienie. Dla kombinacji lekcja/ręka/tryb zapisuje najlepszy procentowy wynik, tempo tego wyniku, liczbę pełnych prób oraz zaliczenie. Wynik = trafione / (wszystkie oczekiwane nuty + błędne nuty). Zaliczenie wymaga co najmniej 90% w całym przebiegu od początku bez przewijania i pętli. Ćwiczenia rytmu wymagają trybu Rytm. Wynik nie ocenia długości, techniki ani palcowania. Licznik ukończonych lekcji oznacza zaliczenie w przynajmniej jednej kombinacji ręki i trybu. Szczegóły najlepszego wyniku widać na karcie. Starsze sesje sprzed tej wersji nie miały zapisu wyników i nie są zaliczane wstecz.

Aplikacja zapisuje pozycję przy pauzie, wyjściu z ekranu ćwiczeń i co 5 sekund aktywnej gry. Aby zaliczyć lekcję po wznowieniu w środku utworu, wybierz „Od początku” i zagraj całość. Dane pozostają na urządzeniu.

Podczas wysuwania lub chowania klawiatury ponowne dotknięcie przycisku odwraca kierunek animacji. Aplikacja zapamiętuje widoczność klawiatury i przycisków dla danego utworu, nawet jeśli wyjdziesz z ekranu przed końcem animacji.

### Płynność gry (1.1.24)

Rysowanie korzysta z indeksu widocznego przedziału nut (z zachowaniem długich nut przecinających ekran), pamięci podręcznej układu klawiatury, wysokości pięciolinii, taktów, pauz i glifów. Bufory belek i obiekty graficzne są używane ponownie. Dopasowanie zapisanych główek nut do odtwarzania nie przeszukuje już całego utworu dla każdej główki. Wykrywanie pominięć przesuwa się po nutach jednokrotnie, a cele są wybierane z krótkiego przedziału czasu. Animacja jest zgłaszana do następnej klatki ekranu, napisy podczas gry odświeżają się maksymalnie 10 razy na sekundę (naciśnięcia klawiszy aktualizują je natychmiast).

Weryfikacja: 75 testów, w tym zgodność indeksu z pełnym skanowaniem przy przewijaniu wstecz i długich nutach. Dla próbki 20 000 nut indeks wybrał 81 kandydatów w środkowym oknie zamiast 20 000. To pomiar zakresu pracy algorytmu, nie FPS; płynność na telefonie nie została zmierzona.
