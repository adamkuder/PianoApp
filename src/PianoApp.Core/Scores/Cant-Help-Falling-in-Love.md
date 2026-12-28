# Can't Help Falling in Love — partia fortepianowa

Źródło: przekazany przez użytkownika 11 listopada 2026 plik
`Presley-Cant-Help-Falling-In-Love-With-You3.pdf` (3 strony, oznaczenie
SheetMusic-Free.com, wykonawca Elvis Presley). Konwersja wyłącznie na podstawie
tego pliku; nie pobierano partytury z internetu.

Oryginał ma trzy pięciolinie w systemie. Górna jest osobną partią wokalną,
środkowa prawą ręką fortepianu, dolna lewą. Zaimportowano dwie pięciolinie
fortepianowe, bez partii wokalnej, tekstu i diagramów gitarowych.
Nie łączono melodii wokalnej z arpeggiami prawej ręki.

23 takty 12/8 w tonacji D-dur, 138 ćwierćnut; 295 nut RH i 84 LH.
Prawa ręka zawiera również dźwięki poniżej C4. Zachowano krzyżyki tonacji
oraz lokalne G♯, E♯ i D♯. Piano w tym opracowaniu nie ma wiązań przez takt;
łuki partii wokalnej nie należą do fortepianu.

Skrypt `tools/convert_presley.py` odczytuje symbole Opus i ich pozycje z wektorowego
PDF. Sprawdza 12 pozycji ósemkowych każdego taktu prawej ręki, pionowe wyrównanie
nut basowych i kropki przy długich nutach. Wszystkie trzy strony obejrzano
i porównano z odczytanym zapisem. Jest to konwerter tego konkretnego dokumentu,
nie ogólny importer PDF.

Brak oznaczenia metronomicznego w PDF: domyślne tempo ćwiczeniowe wynosi
ćwierćnuta = 90 BPM, czyli ćwierćnuta z kropką = 60/min. Odtwarzane są wszystkie
zapisane takty po kolei, raz; układ tekstu nie powoduje dodatkowego powtarzania
zwrotek. Sekcje aplikacji mają rzeczywiste granice taktów 12/8.

Identyfikator biblioteki: `builtin:falling-in-love-user-pdf-v1`.
Usunięcie zapisuje niezależną preferencję `fallingInLoveRemoved`.
