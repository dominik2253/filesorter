using System.Runtime.InteropServices;

namespace FileSorter.Gui;

// Získá miniaturu souboru/složky od Windows (Shell API: IShellItemImageFactory).
// Windows si miniatury sám cachuje, takže další načtení je rychlé.
static class ThumbnailProvider
{
    // Vrátí obrázek o max. velikosti size x size, nebo null, když se nepovede.
    public static Bitmap? Get(string path, int size)
    {
        if (!File.Exists(path) && !Directory.Exists(path)) return null;

        Guid iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var factory) != 0) return null;
        try
        {
            // 0 = zmenšit na velikost; když náhled neexistuje, vrátí ikonu
            if (factory.GetImage(new SIZE { cx = size, cy = size }, 0, out var hBitmap) != 0) return null;
            try { return Image.FromHbitmap(hBitmap); }
            finally { DeleteObject(hBitmap); }
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx; public int cy; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(
        string path, IntPtr pbc, ref Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}