using System.Diagnostics;

namespace FileSorter.Gui;

// Hlavní okno: vlevo tagy (filtr), vpravo přehled souborů, nahoře tlačítka.
public class MainForm : Form
{
    private readonly TagDb _db = new(Paths.DefaultDb);

    // ovládací prvky
    private readonly ComboBox _tagBox = new() { Width = 160 };          // tag, který se přidává/odebírá
    private readonly ListBox _tagList = new() { Dock = DockStyle.Fill, SelectionMode = SelectionMode.MultiExtended };
    private readonly RadioButton _andBtn = new() { Text = "AND (všechny)", Checked = true, AutoSize = true };
    private readonly RadioButton _orBtn = new() { Text = "OR (aspoň jeden)", AutoSize = true };
    private readonly ListView _files = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = true, GridLines = true
    };
    private readonly ComboBox _modeBox = new() { Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
        // miniatury: seznam obrázků pro ListView + panel s velkým náhledem
    private readonly ImageList _thumbs = new() { ImageSize = new Size(128, 128), ColorDepth = ColorDepth.Depth32Bit };
    private readonly PictureBox _preview = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
    private readonly Label _previewLabel = new() { Dock = DockStyle.Bottom, Height = 48 };
    private int _loadVersion; // číslo posledního načítání miniatur (starší se přeruší)
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

    public MainForm()
    {
        Text = "FileSorter – třídění podle tagů";
        Width = 1100; Height = 650;
        AllowDrop = true; // soubory lze přetáhnout do okna

        BuildLayout();
        Theme.Load();
        Refresh_();
        _files.LargeImageList = _thumbs;
        _files.View = View.LargeIcon; // výchozí je mřížka

        // události
        _files.SelectedIndexChanged += (_, _) => ShowPreview();
        _andBtn.CheckedChanged += (_, _) => ShowFiles();
        _files.DoubleClick += (_, _) => OpenSelected();
        DragEnter += (_, e) => e.Effect = e.Data!.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (_, e) => AddPaths((string[])e.Data!.GetData(DataFormats.FileDrop)!);
        FormClosed += (_, _) => _db.Dispose();
        Shown += (_, _) => Theme.Apply(this);
    }

    // ---------- vzhled ----------

    private void BuildLayout()
    {
        // horní lišta s tlačítky
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        bar.Controls.Add(new Label { Text = "Tag:", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        bar.Controls.Add(_tagBox);
        bar.Controls.Add(MakeButton("Přidat soubory…", AddFiles));
        bar.Controls.Add(MakeButton("Přidat složku…", AddFolder));
        bar.Controls.Add(MakeButton("Přidat tag vybraným", () => TagSelected(add: true)));
        bar.Controls.Add(MakeButton("Odebrat tag vybraným", () => TagSelected(add: false)));
        bar.Controls.Add(MakeButton("Otevřít", OpenSelected));
        bar.Controls.Add(MakeButton("Otevřít umístění", OpenLocation));
        _modeBox.Items.AddRange(new object[] { "hardlink", "copy", "symlink" });
        _modeBox.SelectedIndex = 0;
        bar.Controls.Add(_modeBox);
        bar.Controls.Add(MakeButton("Vytvořit složky podle tagů…", BuildView));
        bar.Controls.Add(MakeButton("Tmavý/světlý režim", () => Theme.Toggle(this)));

        // levý panel: seznam tagů + přepínač AND/OR
        var left = new Panel { Dock = DockStyle.Left, Width = 230, Padding = new Padding(6) };
        var andOr = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.TopDown };
        andOr.Controls.Add(_andBtn);
        andOr.Controls.Add(_orBtn);
        left.Controls.Add(_tagList);
        left.Controls.Add(andOr);
        left.Controls.Add(new Label { Text = "Filtr (Ctrl = víc tagů, nic = vše)", Dock = DockStyle.Top, AutoSize = true });

        // sloupce přehledu
        _files.Columns.Add("Název", 220);
        _files.Columns.Add("Tagy", 220);
        _files.Columns.Add("Cesta", 500);

        var statusBar = new Panel { Dock = DockStyle.Bottom, Height = 24 };
        statusBar.Controls.Add(_status);

        // pravý panel s velkým náhledem
        var right = new Panel { Dock = DockStyle.Right, Width = 340, Padding = new Padding(6) };
        right.Controls.Add(_preview);
        right.Controls.Add(_previewLabel);

        // pořadí přidání je důležité kvůli Dock: Fill nakonec
        Controls.Add(_files);
        Controls.Add(right);
        Controls.Add(left);
        Controls.Add(bar);
        Controls.Add(statusBar);
    }

    private static Button MakeButton(string text, Action onClick)
    {
        var b = new Button { Text = text, AutoSize = true };
        b.Click += (_, _) => onClick();
        return b;
    }

    // ---------- načítání dat ----------

    // Znovu načte seznam tagů i souborů z databáze.
    private void Refresh_()
    {
        var selected = _tagList.SelectedItems.Cast<string>().Select(TagName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var tags = _db.AllTags();

        _tagList.BeginUpdate();
        _tagList.Items.Clear();
        foreach (var (tag, count) in tags)
        {
            int i = _tagList.Items.Add($"{tag} ({count})");
            if (selected.Contains(tag)) _tagList.SelectedIndices.Add(i);
        }
        _tagList.EndUpdate();

        var text = _tagBox.Text;
        _tagBox.Items.Clear();
        _tagBox.Items.AddRange(tags.Select(t => (object)t.Tag).ToArray());
        _tagBox.Text = text;

        ShowFiles();
    }

    // Z položky seznamu "dovolená (3)" vrátí jen "dovolená".
    private static string TagName(string item) => item[..item.LastIndexOf(" (", StringComparison.Ordinal)];

    // Naplní přehled souborů podle vybraných tagů.
    private void ShowFiles()
    {
        var wanted = _tagList.SelectedItems.Cast<string>().Select(TagName).ToList();
        var all = _db.AllFilesWithTags();
        var rows = all.AsEnumerable();
        if (wanted.Count > 0)
        {
            var paths = _db.FilesByTags(wanted, matchAll: _andBtn.Checked).ToHashSet(StringComparer.OrdinalIgnoreCase);
            rows = all.Where(f => paths.Contains(f.Path));
        }

        _files.BeginUpdate();
        _files.Items.Clear();
        foreach (var (path, tags) in rows)
        {
            var item = new ListViewItem(new[] { Path.GetFileName(path), string.Join(", ", tags), path }) { Tag = path };
            if (!File.Exists(path) && !Directory.Exists(path)) item.ForeColor = Theme.MissingColor; // chybějící originál
            else if (Directory.Exists(path)) item.Text = "📁 " + item.Text;
            _files.Items.Add(item);
        }
        _files.EndUpdate();
        _ = LoadThumbsAsync(_files.Items.Cast<ListViewItem>().ToList());
        _status.Text = $"  Položek: {_files.Items.Count} · databáze: {Paths.DefaultDb}";
    }
        // ---------- miniatury a náhled ----------

    // Na pozadí načte miniatury a postupně je doplňuje do mřížky (okno se nezasekne).
    private async Task LoadThumbsAsync(List<ListViewItem> items)
    {
        int version = ++_loadVersion; // nové načítání zneplatní to předchozí
        foreach (var item in items)
        {
            if (version != _loadVersion || IsDisposed) return;
            var path = (string)item.Tag!;
            if (!_thumbs.Images.ContainsKey(path)) // ImageList slouží zároveň jako mezipaměť
            {
                using var bmp = await Task.Run(() => ToSquare(ThumbnailProvider.Get(path, 256), 128));
                if (bmp == null || version != _loadVersion) continue;
                _thumbs.Images.Add(path, bmp); // ImageList si obrázek zkopíruje
            }
            item.ImageKey = path;
        }
    }

    // Ořízne obrázek na čtverec (výřez ze středu) a zmenší na size x size, aby se nedeformoval.
    private static Bitmap? ToSquare(Bitmap? src, int size)
    {
        if (src == null) return null;
        using (src)
        {
            int side = Math.Min(src.Width, src.Height);
            var crop = new Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side);
            var result = new Bitmap(size, size);
            using var g = Graphics.FromImage(result);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, new Rectangle(0, 0, size, size), crop, GraphicsUnit.Pixel);
            return result;
        }
    }

    // Velký náhled vybrané položky vpravo.
    private async void ShowPreview()
    {
        _preview.Image?.Dispose();
        _preview.Image = null;
        var path = SelectedPaths().FirstOrDefault();
        _previewLabel.Text = path ?? "";
        if (path == null) return;

        var bmp = await Task.Run(() => ThumbnailProvider.Get(path, 512));
        // mezitím mohl uživatel vybrat něco jiného
        if (bmp == null || SelectedPaths().FirstOrDefault() != path) { bmp?.Dispose(); return; }
        _preview.Image?.Dispose();
        _preview.Image = bmp;
    }

    // Přepíná mezi mřížkou miniatur a tabulkou.
    private void ToggleView() =>
        _files.View = _files.View == View.Details ? View.LargeIcon : View.Details;
    // ---------- akce ----------

    private void AddFiles()
    {
        using var dlg = new OpenFileDialog { Multiselect = true, Title = "Vyber soubory" };
        if (dlg.ShowDialog() == DialogResult.OK) AddPaths(dlg.FileNames);
    }

    private void AddFolder()
    {
        using var dlg = new FolderBrowserDialog { Description = "Vyber složku, která dostane tag" };
        if (dlg.ShowDialog() == DialogResult.OK) AddPaths(new[] { dlg.SelectedPath });
    }

    // Přidá tag z textového pole zadaným cestám.
    private void AddPaths(string[] paths)
    {
        if (!RequireTag(out var tag)) return;
        foreach (var p in paths) _db.AddTag(Path.GetFullPath(p), tag);
        Refresh_();
    }

    // Přidá/odebere tag označeným řádkům v přehledu.
    private void TagSelected(bool add)
    {
        if (!RequireTag(out var tag)) return;
        foreach (var path in SelectedPaths())
        {
            if (add) _db.AddTag(path, tag); else _db.RemoveTag(path, tag);
        }
        Refresh_();
    }

    private bool RequireTag(out string tag)
    {
        tag = _tagBox.Text.Trim();
        if (tag.Length > 0) return true;
        MessageBox.Show("Nejdřív napiš nebo vyber tag v políčku „Tag“.", Text);
        return false;
    }

    private List<string> SelectedPaths() =>
        _files.SelectedItems.Cast<ListViewItem>().Select(i => (string)i.Tag!).ToList();

    // Otevře soubor/složku ve výchozí aplikaci Windows.
    private void OpenSelected()
    {
        foreach (var path in SelectedPaths())
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show($"Nejde otevřít:\n{path}\n\n{ex.Message}", Text); }
        }
    }

    // Ukáže soubor v Průzkumníku.
    private void OpenLocation()
    {
        var path = SelectedPaths().FirstOrDefault();
        if (path != null) Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    private void BuildView()
    {
        using var dlg = new FolderBrowserDialog { Description = "Kam vytvořit složky podle tagů?" };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        var mode = Enum.Parse<LinkMode>((string)_modeBox.SelectedItem!, ignoreCase: true);
        var log = new List<string>();
        ViewBuilder.Build(_db, dlg.SelectedPath, mode, log.Add);
        MessageBox.Show(string.Join(Environment.NewLine, log) + "\n\nHotovo.", Text);
    }
}
