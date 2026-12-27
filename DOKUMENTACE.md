# FileSorter – dokumentace souborů

Program se skládá ze tří částí: **Core** (společná logika), **Cli** (příkazová řádka) a **Gui** (okno). CLI i GUI používají stejný Core a stejnou databázi.

```
filesorter/
├── README.md            sestavení a spuštění
├── OBSLUHA.md           stručná uživatelská příručka
├── DOKUMENTACE.md       tento soubor
├── .gitignore           co git ignoruje (bin/, obj/ apod.)
└── src/
    ├── Core/            společná knihovna
    │   ├── FileSorter.Core.csproj
    │   ├── TagDb.cs
    │   └── ViewBuilder.cs
    ├── Cli/             příkazová řádka (filesorter.exe)
    │   ├── FileSorter.Cli.csproj
    │   └── Program.cs
    └── Gui/             okno (filesorter-gui.exe)
        ├── FileSorter.Gui.csproj
        ├── Program.cs
        └── MainForm.cs
```

## Core – společná logika

**`src/Core/FileSorter.Core.csproj`**: projekt knihovny (.NET 8). Obsahuje závislost na `Microsoft.Data.Sqlite`, takže ji dostane i CLI a GUI.

**`src/Core/TagDb.cs`**: práce s databází SQLite. Obsahuje:
- třídu `Paths` s výchozí cestou k databázi (`%LOCALAPPDATA%\filesorter\tags.db`, nebo proměnná `FILESORTER_DB`),
- třídu `TagDb`, která při startu vytvoří tabulky `files` (cesty), `tags` (názvy) a `file_tags` (vazba N:M, tedy kolik tagů chceš u jedné položky),
- metody `AddTag`, `RemoveTag` (přidání a odebrání tagu, soubory bez tagů se uklidí), `AllTags` (tagy s počty), `TagsOf` (tagy jedné cesty), `FilesByTags` (hledání, AND nebo OR) a `AllFilesWithTags` (přehled pro GUI).

Tagy i cesty se porovnávají bez ohledu na velikost písmen. Dotazy používají parametry, ne skládání textu, takže nehrozí SQL injection.

**`src/Core/ViewBuilder.cs`**: vytváří „pohled“, tedy složku na každý tag s odkazy na originály. Režimy:
- `Hardlink`: pevný odkaz (Windows `CreateHardLinkW`, Linux `link`), při neúspěchu (jiný disk) se soubor zkopíruje,
- `Copy`: kopie,
- `Symlink`: symbolický odkaz.

Složky se v režimu hardlink zrcadlí (struktura se vytvoří, soubory se dají jako hardlinky). Stejná jména souborů dostanou příponu ` (2)`. Průběh se hlásí přes funkci `log`, takže CLI píše do konzole a GUI do okna.

## Cli – příkazová řádka

**`src/Cli/FileSorter.Cli.csproj`**: konzolový projekt, výstup `filesorter.exe`.

**`src/Cli/Program.cs`**: čte argumenty a volá Core. Příkazy: `add`, `remove`, `tags`, `list` (s `--any`), `build` (s `--mode`) a `help`. Při chybě vrací kód 1 a píše na chybový výstup.

## Gui – okno (WinForms)

**`src/Gui/FileSorter.Gui.csproj`**: projekt pro `net8.0-windows` s WinForms, výstup `filesorter-gui.exe`.

**`src/Gui/Program.cs`**: vstupní bod, spustí hlavní okno.

**`src/Gui/MainForm.cs`**: celé okno. Skládá rozvržení (lišta s tlačítky, vlevo seznam tagů, vpravo přehled souborů), načítá data z `TagDb` a obsluhuje akce: přidání souborů a složek (i přetažením), přidání a odebrání tagu vybraným řádkům, filtr AND/OR, otevření souboru, otevření umístění v Průzkumníku a vytvoření pohledu.

## Tok dat
Uživatel zadá tag → `TagDb` ho uloží do SQLite → přehled a filtr se čtou z `TagDb` → `ViewBuilder` z databáze vytvoří složky podle tagů. Originální soubory se nikdy neupravují ani nepřesouvají.

## Možná rozšíření
Přesun a přejmenování originálu (aktualizace cesty v databázi), náhledy fotek v GUI, čištění pohledu před novým sestavením.
