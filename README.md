# PoE2 Temple Overlay

Nakładka na Temple Console w Path of Exile 2 (wersja 1.0). Pokazuje, którą kartę gdzie położyć, na czym użyć medalionów oraz jakie drzewko i mastera wziąć.

Program tylko czyta ekran. Niczego nie klika, nie wysyła do gry i nie łączy się z internetem. Nie używa AI.

![Rady w trybie raw currency](docs/tryb-raw.jpg)

## Instalacja

1. Kliknij **Code**, potem **Download ZIP**, i rozpakuj cały folder.
2. W opcjach gry ustaw okno bez ramek (Windowed Fullscreen).
3. Kliknij dwa razy `start.bat`. Plik buduje program kompilatorem wbudowanym w Windows i od razu go uruchamia. Nie trzeba nic instalować.
4. Ikona programu pojawi się przy zegarze. Prawym przyciskiem otworzysz menu i zamkniesz program.

Windows może ostrzec przed plikiem pobranym z internetu. Cały kod jest w folderze `src`, więc możesz go najpierw przejrzeć.

Aby zaktualizować program, zamknij go, pobierz nowy ZIP i uruchom `start.bat` z nowego folderu.

## Skróty

| Skrót | Co robi |
| --- | --- |
| Alt+F | pokazuje lub ukrywa rady na konsoli |
| Alt+G | pokazuje lub ukrywa drzewko 36/36 i mastera |
| Alt+T | zmienia tryb: 1. Atziri rush, 2. raw currency |

## Jak korzystać

1. Otwórz Temple Console i naciśnij **Alt+F**.
2. Sprawdź tryb w ramce na górze. Zmienisz go przez **Alt+T**.
3. Znajdź kartę z numerem 1 i połóż ją na polu z numerem 1. Potem numer 2 i kolejne. Przy ścieżkach na polu widać kształt kafelka.
4. Karty z napisem „pomiń” zostaw.
5. Zabierz mysz z planszy. Po każdej położonej karcie rada odświeża się sama (Windows 10 2004 lub nowszy). Na starszym systemie naciśnij Alt+F dwa razy.
6. Gdy nie ma już numerów, kliknij Run Temple.

Gra wymaga położenia co najmniej jednej karty. Jeśli żadna nie pomaga, nakładka wskaże tę, która szkodzi najmniej.

Po zabiciu Architekta dostajesz karty pokoi specjalnych, które można kłaść tylko na polach wybranych przez grę. Kliknij wskazaną kartę, a nakładka zaznaczy najlepsze zielone pole.

## Tryby

### 1. Atziri rush

Szuka najkrótszej drogi do Architekta, a po nim do Royal Access i Atziri. Kładzie jak najmniej pokoi, bo każdy zabiera czas.

![Rady w trybie Atziri rush](docs/tryb-atziri.jpg)

### 2. Raw currency (po nerfie)

Zbiera bonusy do lootu. Czwarty taki sam pokój daje połowę bonusu, piąty ćwierć, więc celem jest ok. 25 pokoi i najwyżej 3 jednego typu. Pętle są karane, bo według graczy przyspieszają destabilizację.

## Drzewko i master

**Alt+G** pokazuje kolejność wszystkich 36 punktów dla wybranego trybu. Zielone bierz najpierw, pomarańczowe na końcu. W Atziri's Assets wybierz Temple Currency.

![Drzewko w trybie Atziri rush](docs/drzewko-atziri.jpg)

![Drzewko w trybie raw currency](docs/drzewko-raw.jpg)

## Medaliony

Program czyta medaliony z panelu po prawej. Podpis mówi, co zrobić, a litera A, B lub C wskazuje pokój, na którym użyć medalionu.

![Rady dla medalionów](docs/medaliony.jpg)

| Medalion | Działanie w grze | Rada |
| --- | --- | --- |
| Uromoti | dodaje pokój z obrazka | dostaje numer jak karta, gdy wyraźnie pomaga |
| Juatalotli | chroni pokój przed następną destabilizacją | tryb 1: Royal Access, tryb 2: Spymaster, potem Commander lub Legion |
| Quipolatl | +1 tier pokoju, nie sumuje się | tryb 2: pokój z największym zyskiem |
| Puhuarte | losuje karty na nowo, bez kart specjalnych | gdy żadna karta nie pomaga |
| Hayoxi | losuje na nowo pokój specjalny | tryb 2: Tablet Vault lub Jiquani's Vault |
| Estazunti | dodatkowa karta specjalna po Architekcie | zaraz po zabiciu Architekta |
| Zantipi | +1 losowy mod waystone'a na temple | tylko tryb 2 |
| Xopec | +6 do limitu kryształów, do 60 | gdy limit jest niższy niż 60 |
| Azcapa | +1 do limitu medalionów, do 6 | gdy limit jest niższy niż 6 |

## Ograniczenia

- Nie zasłaniaj planszy myszą ani dymkiem. Zasłonięte pola są dla programu puste.
- Rzymskie cyfry tierów nie są czytane, tiery są liczone z połączeń pokoi.
- Limitu kryształów i medalionów program nie czyta, sprawdź go sam przed użyciem Xopec i Azcapa.
- Wagi bonusów w trybie 2 to założenie, a nie dane GGG. Zasady łączenia pokoi pochodzą z plannera sulozor.
- Ekran w HDR lub na wyłączność może dać czarny obraz i brak odczytu.
- Obrazki pokoi i drzewka należą do Grinding Gear Games.

## Gdy coś nie działa

| Objaw | Co zrobić |
| --- | --- |
| „Nie widzę konsoli temple” | Otwórz konsolę, ustaw okno bez ramek i wyłącz HDR. |
| Skrót nie reaguje | Inny program mógł go zająć. Użyj menu ikony przy zegarze. |
| Zła karta lub pole | Zabierz mysz z planszy, a jeśli to nie pomoże, zrób screena całego ekranu. |
| `start.bat` pisze, że nie udało się zbudować | Zamknij działającą nakładkę i spróbuj ponownie. |

## Test odczytu na zrzucie

```
mcs -langversion:5 -r:System.Drawing.dll -out:test.exe src/Vision.cs src/Rules.cs src/Planner.cs test/Test.cs
mono test.exe icons zrzut.png
```
