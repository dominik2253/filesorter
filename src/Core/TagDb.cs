using Microsoft.Data.Sqlite;

namespace FileSorter;

// Výchozí umístění databáze, sdílené příkazovou řádkou i GUI.
public static class Paths
{
    public static string DefaultDb =>
        Environment.GetEnvironmentVariable("FILESORTER_DB") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "filesorter", "tags.db");
}


// Vrstva nad SQLite: ukládá soubory/složky, tagy a jejich vazby.
public class TagDb : IDisposable
{
    private readonly SqliteConnection _conn;

    public TagDb(string dbPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
        _conn = new SqliteConnection($"Data Source={dbPath}");
        _conn.Open();
        // Vytvoří tabulky, pokud ještě neexistují.
        Exec("""
            CREATE TABLE IF NOT EXISTS files (
                id   INTEGER PRIMARY KEY,
                path TEXT NOT NULL UNIQUE COLLATE NOCASE   -- Windows nerozlišuje velikost písmen
            );
            CREATE TABLE IF NOT EXISTS tags (
                id   INTEGER PRIMARY KEY,
                name TEXT NOT NULL UNIQUE COLLATE NOCASE
            );
            CREATE TABLE IF NOT EXISTS file_tags (
                file_id INTEGER NOT NULL REFERENCES files(id) ON DELETE CASCADE,
                tag_id  INTEGER NOT NULL REFERENCES tags(id)  ON DELETE CASCADE,
                PRIMARY KEY (file_id, tag_id)
            );
            PRAGMA foreign_keys = ON;
            """);
    }

    // Přidá tag k cestě (vytvoří záznamy, když chybí). Vrací true, pokud šlo o novou vazbu.
    public bool AddTag(string path, string tag)
    {
        Exec("PRAGMA foreign_keys = ON;");
        Exec("INSERT OR IGNORE INTO files(path) VALUES ($p)", ("$p", path));
        Exec("INSERT OR IGNORE INTO tags(name) VALUES ($t)", ("$t", tag));
        int changed = Exec("""
            INSERT OR IGNORE INTO file_tags(file_id, tag_id)
            SELECT f.id, t.id FROM files f, tags t WHERE f.path = $p AND t.name = $t
            """, ("$p", path), ("$t", tag));
        return changed > 0;
    }

    // Odebere tag z cesty a uklidí soubory bez tagů. Vrací true, pokud vazba existovala.
    public bool RemoveTag(string path, string tag)
    {
        int changed = Exec("""
            DELETE FROM file_tags
            WHERE file_id = (SELECT id FROM files WHERE path = $p)
              AND tag_id  = (SELECT id FROM tags  WHERE name = $t)
            """, ("$p", path), ("$t", tag));
        Exec("DELETE FROM files WHERE id NOT IN (SELECT file_id FROM file_tags)");
        return changed > 0;
    }

    // Všechny tagy a počet souborů u každého.
    public List<(string Tag, long Count)> AllTags()
    {
        var result = new List<(string, long)>();
        foreach (var row in Query("""
            SELECT t.name, COUNT(ft.file_id) FROM tags t
            LEFT JOIN file_tags ft ON ft.tag_id = t.id
            GROUP BY t.id ORDER BY t.name
            """))
            result.Add(((string)row[0], (long)row[1]));
        return result;
    }

    // Tagy jedné cesty.
    public List<string> TagsOf(string path) =>
        Query("""
            SELECT t.name FROM tags t
            JOIN file_tags ft ON ft.tag_id = t.id
            JOIN files f ON f.id = ft.file_id
            WHERE f.path = $p ORDER BY t.name
            """, ("$p", path)).Select(r => (string)r[0]).ToList();

    // Cesty, které mají všechny (matchAll = AND) nebo alespoň jeden (OR) z daných tagů.
    public List<string> FilesByTags(IReadOnlyList<string> tags, bool matchAll)
    {
        // Parametry $t0, $t1, ... pro každý tag (bezpečné proti SQL injection).
        var names = string.Join(",", tags.Select((_, i) => $"$t{i}"));
        var args = tags.Select((t, i) => ($"$t{i}", (object)t)).ToList();
        string having = matchAll ? $"HAVING COUNT(DISTINCT t.id) = {tags.Distinct(StringComparer.OrdinalIgnoreCase).Count()}" : "";
        var sql = $"""
            SELECT f.path FROM files f
            JOIN file_tags ft ON ft.file_id = f.id
            JOIN tags t ON t.id = ft.tag_id
            WHERE t.name IN ({names})
            GROUP BY f.id {having}
            ORDER BY f.path
            """;
        return Query(sql, args.ToArray()).Select(r => (string)r[0]).ToList();
    }

    // Všechny označené cesty i s jejich tagy (pro přehled v GUI).
    public List<(string Path, List<string> Tags)> AllFilesWithTags()
    {
        var result = new List<(string Path, List<string> Tags)>();
        foreach (var row in Query("""
            SELECT f.path, t.name FROM files f
            JOIN file_tags ft ON ft.file_id = f.id
            JOIN tags t ON t.id = ft.tag_id
            ORDER BY f.path, t.name
            """))
        {
            var path = (string)row[0];
            // řádky jsou seřazené podle cesty, takže stačí porovnat s posledním záznamem
            if (result.Count == 0 || result[^1].Path != path)
                result.Add((path, new List<string>()));
            result[^1].Tags.Add((string)row[1]);
        }
        return result;
    }

    // --- pomocné metody ---

    private int Exec(string sql, params (string Name, object Value)[] args)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        return cmd.ExecuteNonQuery();
    }

    private List<object[]> Query(string sql, params (string Name, object Value)[] args)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        using var reader = cmd.ExecuteReader();
        var rows = new List<object[]>();
        while (reader.Read())
        {
            var row = new object[reader.FieldCount];
            reader.GetValues(row);
            rows.Add(row);
        }
        return rows;
    }

    public void Dispose() => _conn.Dispose();
}
