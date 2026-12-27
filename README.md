# filesorter

Konzolový nástroj v C# (.NET 8) pro třídění souborů a složek pomocí tagů. Originály zůstávají na místě, tagy jsou v SQLite databázi. Složky podle tagů jsou jen vygenerovaný „pohled“.

## Požadavky (Windows 11)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`winget install Microsoft.DotNet.SDK.8`)

## Sestavení a spuštění
```powershell
git clone <repo> ; cd filesorter
dotnet build src\Cli -c Release
dotnet run --project src\Cli -- help      # příkazová řádka
dotnet run --project src\Gui              # okno (GUI)
```
Samostatné `filesorter-gui.exe` (jeden soubor, nepotřebuje .NET, jde přesouvat kam chceš) vytvoří `.\build-exe.ps1` – výsledek je v `publish\`.

## GUI
Vlevo seznam tagů (filtr, víc tagů přes Ctrl, přepínač AND/OR), vpravo přehled souborů s tagy. Nahoře: políčko **Tag**, přidání souborů/složky s tímto tagem (jde i přetáhnout soubory do okna), přidat/odebrat tag vybraným řádkům, **Otevřít** (i dvojklik), **Otevřít umístění** (Průzkumník) a vytvoření složek podle tagů. Chybějící originály jsou šedě. GUI i příkazová řádka sdílí stejnou databázi.

## Příkazy
```powershell
filesorter add "práce" C:\Dokumenty\smlouva.pdf C:\Dokumenty\Projekt   # soubor i složka
filesorter add "důležité" C:\Dokumenty\smlouva.pdf
filesorter remove "důležité" C:\Dokumenty\smlouva.pdf
filesorter tags                      # všechny tagy + počet položek
filesorter tags C:\Dokumenty\smlouva.pdf     # tagy jedné položky
filesorter list práce "důležité"         # AND: má oba tagy
filesorter list práce "důležité" --any   # OR: má aspoň jeden
filesorter build D:\Pohled                   # složka na tag (výchozí hardlinky)
filesorter build D:\Pohled --mode copy       # nebo: hardlink | copy | symlink
```

## Poznámky
- **Databáze:** `%LOCALAPPDATA%\filesorter\tags.db`, nebo cesta v proměnné `FILESORTER_DB`.
- **Režimy `build`:** `hardlink` nezabírá místo, ale funguje jen na stejném disku (jinak se kopíruje). `symlink` na Windows vyžaduje Vývojářský režim nebo admin práva. `copy` je nejjednodušší. U složek se v hardlink režimu zrcadlí struktura a soubory jsou hardlinky.
- Při stejném názvu souborů v jednom tagu se přidá ` (2)`.
- Pohled se při každém `build` jen doplňuje; starou složku smaž sám, pokud chceš čistý stav.
- Když originál přesuneš, tag zůstane u staré cesty (zatím není příkaz na přesun).

## Struktura kódu
- `src/Core/TagDb.cs` – SQLite (soubory, tagy, vazby)
- `src/Core/ViewBuilder.cs` – tvorba pohledu (hardlink/copy/symlink)
- `src/Cli/Program.cs` – příkazy a parsování argumentů
- `src/Gui/MainForm.cs` – okno (WinForms)
