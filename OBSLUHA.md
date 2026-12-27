# FileSorter – stručná obsluha

## Základní myšlenka
Soubory se nikam nepřesouvají. Program si v databázi pamatuje, který soubor nebo složka má jaké tagy (např. „práce“, „důležité“). Jeden soubor může mít tagů kolik chceš.

## Okno programu (`filesorter-gui.exe`)
1. **Označ soubory tagem:** napiš tag do políčka **Tag** (nebo ho vyber ze seznamu) a klikni na **Přidat soubory…** nebo **Přidat složku…**. Soubory můžeš také přetáhnout myší do okna.
2. **Přidat tag dalším:** v přehledu vyber řádky (Ctrl/Shift pro víc), napiš tag a klikni na **Přidat tag vybraným**. **Odebrat tag vybraným** ho zase sundá.
3. **Hledání:** vlevo klikni na tag. Víc tagů vybereš přes Ctrl. **AND** ukáže soubory se všemi vybranými tagy, **OR** soubory s aspoň jedním. Bez výběru se ukáže vše.
4. **Otevření:** dvojklik na řádek otevře soubor nebo složku. **Otevřít umístění** ho ukáže v Průzkumníku.
5. **Složky podle tagů:** vyber režim (hardlink, copy, symlink), klikni na **Vytvořit složky podle tagů…** a zvol cílovou složku. Vznikne složka na každý tag s odkazy na originály.

Šedý řádek znamená, že originál už na disku není (přesunutý nebo smazaný).

## Režimy složek
- **hardlink** (výchozí): nezabírá místo, funguje jen na stejném disku, jinak se soubor zkopíruje.
- **copy**: skutečné kopie, zabírají místo.
- **symlink**: zástupci. Na Windows potřebují zapnutý Vývojářský režim.

## Příkazová řádka (`filesorter.exe`)
```
filesorter add "práce" C:\Dokumenty\smlouva.pdf C:\Dokumenty\Projekt
filesorter remove "práce" C:\Dokumenty\smlouva.pdf
filesorter tags                      # všechny tagy
filesorter tags C:\Dokumenty\smlouva.pdf        # tagy jednoho souboru
filesorter list práce "důležité"         # AND
filesorter list práce "důležité" --any   # OR
filesorter build D:\Pohled --mode copy
```

## Poznámky
- Databáze: `%LOCALAPPDATA%\filesorter\tags.db`. Zálohuj ji, jsou v ní všechny tagy.
- Když originál přesuneš nebo přejmenuješ, tag zůstane u staré cesty. Označ ho znovu.
- Složky v pohledu se jen doplňují. Chceš čistý stav, smaž je a vytvoř znovu.
