using FileSorter;

Console.OutputEncoding = System.Text.Encoding.UTF8; // správná čeština v konzoli Windows

// Cesta k databázi: proměnná FILESORTER_DB, jinak %LOCALAPPDATA%\filesorter\tags.db (stejná jako v GUI).
var dbPath = Paths.DefaultDb;

if (args.Length == 0 || args[0] is "help" or "-h" or "--help")
{
    PrintHelp();
    return 0;
}

using var db = new TagDb(dbPath);
var cmd = args[0].ToLowerInvariant();
var rest = args.Skip(1).ToList();

switch (cmd)
{
    case "add":
    case "remove":
        // filesorter add <tag> <cesta>...
        if (rest.Count < 2) return Fail($"Použití: {cmd} <tag> <cesta>...");
        var tag = rest[0];
        foreach (var raw in rest.Skip(1))
        {
            var path = Path.GetFullPath(raw);
            if (cmd == "add" && !File.Exists(path) && !Directory.Exists(path))
            {
                Console.WriteLine($"! neexistuje: {path}");
                continue;
            }
            bool changed = cmd == "add" ? db.AddTag(path, tag) : db.RemoveTag(path, tag);
            Console.WriteLine($"{(changed ? "OK" : "beze změny")}: {path}");
        }
        break;

    case "tags":
        // bez argumentu všechny tagy, s cestou tagy dané položky
        if (rest.Count == 0)
            foreach (var (t, count) in db.AllTags()) Console.WriteLine($"{t} ({count})");
        else
            foreach (var t in db.TagsOf(Path.GetFullPath(rest[0]))) Console.WriteLine(t);
        break;

    case "list":
        // filesorter list <tag>... [--any]   (výchozí je AND, --any = OR)
        bool any = rest.Remove("--any");
        if (rest.Count == 0) return Fail("Použití: list <tag>... [--any]");
        foreach (var f in db.FilesByTags(rest, matchAll: !any)) Console.WriteLine(f);
        break;

    case "build":
        // filesorter build <vystupni-slozka> [--mode hardlink|copy|symlink]
        var mode = LinkMode.Hardlink;
        int mi = rest.IndexOf("--mode");
        if (mi >= 0)
        {
            if (mi + 1 >= rest.Count || !Enum.TryParse(rest[mi + 1], ignoreCase: true, out mode))
                return Fail("--mode musí být hardlink, copy nebo symlink");
            rest.RemoveRange(mi, 2);
        }
        if (rest.Count != 1) return Fail("Použití: build <výstupní-složka> [--mode hardlink|copy|symlink]");
        ViewBuilder.Build(db, Path.GetFullPath(rest[0]), mode, Console.WriteLine);
        Console.WriteLine("Hotovo.");
        break;

    default:
        return Fail($"Neznámý příkaz: {cmd}");
}
return 0;

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

static void PrintHelp() => Console.WriteLine("""
    filesorter - třídění souborů pomocí tagů (originály zůstávají na místě)

    Příkazy:
      add <tag> <cesta>...                  přidá tag souborům/složkám
      remove <tag> <cesta>...               odebere tag
      tags [cesta]                          všechny tagy, nebo tagy dané cesty
      list <tag>... [--any]                 soubory se všemi tagy (AND); --any = aspoň jeden (OR)
      build <složka> [--mode M]             vytvoří složku na tag; M = hardlink (výchozí) | copy | symlink

    Databáze: proměnná FILESORTER_DB, jinak %LOCALAPPDATA%\filesorter\tags.db.
    """);
