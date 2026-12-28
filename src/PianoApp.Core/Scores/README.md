# Piano Man

Źródło: dostarczony przez użytkownika `Piano Man.pdf`, 4 strony, opracowanie
SheetMusicGo „Difficulty: Beginner”, Billy Joel. Plik przekazany do konwersji
10 listopada 2026. Nie pobrano pełnej partytury z serwisu internetowego.

`Piano-Man.musicxml` powstał z wektorowych symboli PDF: 602 główki nut,
90 taktów 3/4, ćwierćnuta = 152. Skrypt `tools/convert_piano_man.py` odczytuje
pozycje główek, pięciolinie, klucze, znaki chromatyczne, laski, belki,
chorągiewki i kropki. Jest przeznaczony wyłącznie do tego konkretnego pliku.
Przypisanie ręki zależy od pięciolinii, również po zmianach klucza.

Wszystkie cztery strony sprawdzono wizualnie. Ręcznie oznaczono 24 wiązania
przez kreskę taktową oraz skorygowano poziome przesunięcia kolidujących głosów
w taktach 75 i 83. Skrypt sprawdza liczbę symboli, sumę trzech miar na każdej
pięciolinii i zgodność czasów pionowo wyrównanych nut obu rąk.

W aplikacji zdublowane E4 dwóch głosów w takcie 83 oznacza jedno naciśnięcie
z dłuższym czasem trzymania. Po scaleniu wiązań i tego dźwięku utwór ma 577
zdarzeń klawiszy. Zakres czasowy: 270 ćwierćnut. Utwór jest dodawany do
biblioteki, jeśli nie ma wpisu o identyfikatorze `builtin:piano-man-user-pdf-v1`.
Ręczne poprawki zapisane przez użytkownika nie są zastępowane przy restarcie.

Ograniczenia: stałe tempo; bez interpretacji pedału, dynamiki, łuków frazowych,
końcowego ritardanda i fermaty. Widok pięciolinii aplikacji nadal jest
uproszczonym zapisem generowanym z wysokości i czasu, nie kopią składu PDF.
Nie dodano ogólnego importera PDF/OMR działającego na telefonie.
