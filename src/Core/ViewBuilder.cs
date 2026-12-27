using System.Runtime.InteropServices;

namespace FileSorter;

public enum LinkMode { Hardlink, Copy, Symlink }

// Vygeneruje "pohled": pro každý tag složku s odkazy/kopiemi originálů.
public static class ViewBuilder
{
    // log = kam psát průběh (CLI: Console.WriteLine, GUI: textové pole)
    public static void Build(TagDb db, string outDir, LinkMode mode, Action<string> log)
    {
        Directory.CreateDirectory(outDir);
        foreach (var (tag, _) in db.AllTags())
        {
            var tagDir = Path.Combine(outDir, SafeName(tag));
            Directory.CreateDirectory(tagDir);
            foreach (var src in db.FilesByTags(new[] { tag }, matchAll: false))
            {
                if (!File.Exists(src) && !Directory.Exists(src))
                {
                    log($"  ! přeskakuji (neexistuje): {src}");
                    continue;
                }
                var dest = UniquePath(tagDir, Path.GetFileName(src));
                Place(src, dest, mode, log);
            }
            log($"  {tag}");
        }
    }

    // Vloží jednu položku (soubor nebo složku) do pohledu zvoleným způsobem.
    private static void Place(string src, string dest, LinkMode mode, Action<string> log)
    {
        bool isDir = Directory.Exists(src);
        try
        {
            switch (mode)
            {
                case LinkMode.Symlink:
                    if (isDir) Directory.CreateSymbolicLink(dest, src);
                    else File.CreateSymbolicLink(dest, src);
                    break;
                case LinkMode.Copy:
                    if (isDir) CopyDir(src, dest, hardlink: false);
                    else File.Copy(src, dest);
                    break;
                default: // Hardlink
                    if (isDir) CopyDir(src, dest, hardlink: true); // složku nelze hardlinkovat -> zrcadlo se hardlinky
                    else HardLinkOrCopy(src, dest);
                    break;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"  ! nepovedlo se '{src}': {ex.Message}");
        }
    }

    private static void CopyDir(string src, string dest, bool hardlink)
    {
        Directory.CreateDirectory(dest);
        foreach (var dir in Directory.GetDirectories(src, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(dest, Path.GetRelativePath(src, dir)));
        foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(dest, Path.GetRelativePath(src, file));
            if (hardlink) HardLinkOrCopy(file, target);
            else File.Copy(file, target);
        }
    }

    // Hardlink funguje jen na stejném disku; jinak spadneme na kopii.
    private static void HardLinkOrCopy(string src, string dest)
    {
        if (!CreateHardLink(src, dest))
            File.Copy(src, dest);
    }

    private static bool CreateHardLink(string src, string dest)
    {
        try
        {
            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? WinCreateHardLink(dest, src, IntPtr.Zero)
                : LinuxLink(src, dest) == 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WinCreateHardLink(string newFile, string existingFile, IntPtr reserved);

    [DllImport("libc", EntryPoint = "link", SetLastError = true)]
    private static extern int LinuxLink(string existing, string newPath);

    // Když se v jednom tagu sejdou dva soubory stejného jména, přidá " (2)" atd.
    private static string UniquePath(string dir, string name)
    {
        var path = Path.Combine(dir, name);
        for (int i = 2; File.Exists(path) || Directory.Exists(path); i++)
            path = Path.Combine(dir, $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}");
        return path;
    }

    // Odstraní znaky, které nejsou povolené v názvu složky.
    private static string SafeName(string name) =>
        string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
}
