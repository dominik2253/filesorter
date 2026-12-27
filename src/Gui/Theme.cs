using System.Runtime.InteropServices;

namespace FileSorter.Gui;

// Světlý / tmavý režim. Volba se pamatuje v souboru vedle databáze.
static class Theme
{
    public static bool Dark { get; private set; } = true;

    private static readonly Color DarkBack = Color.FromArgb(32, 32, 32);
    private static readonly Color DarkPanel = Color.FromArgb(43, 43, 43);
    private static readonly Color DarkButton = Color.FromArgb(62, 62, 62);
    private static readonly Color DarkText = Color.FromArgb(230, 230, 230);

    private static string SettingsFile =>
        Path.Combine(Path.GetDirectoryName(Paths.DefaultDb) ?? ".", "theme.txt");

    public static void Load()
    {
        try { if (File.Exists(SettingsFile)) Dark = File.ReadAllText(SettingsFile).Trim() != "light"; }
        catch { /* výchozí je tmavý */ }
    }

    public static void Toggle(Form form)
    {
        Dark = !Dark;
        try { File.WriteAllText(SettingsFile, Dark ? "dark" : "light"); } catch { }
        Apply(form);
    }

    // Použije aktuální režim na okno a všechny jeho ovládací prvky.
    public static void Apply(Form form)
    {
        form.SuspendLayout();
        Style(form, form);
        form.ResumeLayout(true);
        // tmavý záhlaví okna (Windows 10 20H1+ / 11)
        int on = Dark ? 1 : 0;
        DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int));
        form.Refresh();
    }

    private static void Style(Control c, Form form)
    {
        Color back = Dark ? DarkBack : SystemColors.Window;
        Color panel = Dark ? DarkPanel : SystemColors.Control;
        Color text = Dark ? DarkText : SystemColors.ControlText;

        switch (c)
        {
            case Button b:
                b.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
                b.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 90);
                b.UseVisualStyleBackColor = !Dark;
                b.BackColor = Dark ? DarkButton : SystemColors.Control;
                b.ForeColor = text;
                break;
            case ListView or ListBox or TextBoxBase:
                c.BackColor = back; c.ForeColor = text;
                if (c is ListBox lb) lb.BorderStyle = BorderStyle.FixedSingle;
                break;
            case ComboBox cb:
                cb.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
                cb.BackColor = Dark ? DarkButton : SystemColors.Window; cb.ForeColor = text;
                break;
            default:
                c.BackColor = c == form ? back : panel; c.ForeColor = text;
                break;
        }
        // ListView: tmavé záhlaví sloupců a mřížka přes systémové téma
        if (c is ListView lv)
        {
            SetWindowTheme(lv.Handle, Dark ? "DarkMode_Explorer" : "Explorer", null);
            lv.GridLines = !Dark;
        }
        foreach (Control child in c.Controls) Style(child, form);
        // popisky a přepínače bez vlastního pozadí splynou s panelem
        if (c is Label or RadioButton) c.BackColor = Color.Transparent;
    }

    // Ošetřené položky v poznámce: šedá barva chybějících souborů zůstává čitelná.
    public static Color MissingColor => Dark ? Color.FromArgb(130, 130, 130) : Color.Gray;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? appName, string? idList);
}
