using System.Data;
using System.Diagnostics;
using System.Text.Json;

namespace StudTrack;

public partial class Form1 : Form
{
    internal readonly record struct Theme(string Name, Color Bg, Color Fg, Color Dim, Color Sel, Color Border, Color Overdue, Color DueSoon, Color DueYellow);

    private static readonly Theme T_DARK = new("Dark", Color.FromArgb(30, 30, 30), Color.White, Color.FromArgb(100, 100, 100), Color.FromArgb(50, 50, 50), Color.FromArgb(70, 70, 70), Color.FromArgb(60, 0, 0), Color.FromArgb(60, 40, 0), Color.FromArgb(55, 50, 0));
    private static readonly Theme T_LIGHT = new("Light", Color.FromArgb(245, 245, 245), Color.FromArgb(30, 30, 30), Color.FromArgb(140, 140, 140), Color.FromArgb(200, 220, 240), Color.FromArgb(100, 100, 100), Color.FromArgb(255, 200, 200), Color.FromArgb(255, 230, 180), Color.FromArgb(255, 255, 180));
    private static readonly Theme T_BLUE = new("Blue Ocean", Color.FromArgb(10, 15, 30), Color.FromArgb(80, 180, 255), Color.FromArgb(40, 100, 160), Color.FromArgb(20, 50, 80), Color.FromArgb(60, 130, 200), Color.FromArgb(60, 10, 10), Color.FromArgb(60, 30, 0), Color.FromArgb(40, 50, 60));
    private static readonly Theme T_ROBCO = new("RobCo", Color.FromArgb(10, 20, 10), Color.FromArgb(100, 200, 100), Color.FromArgb(50, 120, 50), Color.FromArgb(30, 70, 30), Color.FromArgb(80, 180, 80), Color.FromArgb(60, 0, 0), Color.FromArgb(60, 40, 0), Color.FromArgb(50, 60, 0));
    private static readonly Theme T_PURPLE = new("Purple Haze", Color.FromArgb(20, 10, 30), Color.FromArgb(180, 120, 255), Color.FromArgb(100, 60, 160), Color.FromArgb(50, 30, 80), Color.FromArgb(140, 90, 220), Color.FromArgb(60, 0, 0), Color.FromArgb(60, 20, 30), Color.FromArgb(50, 30, 50));

    private static readonly Font TERM_FONT = new("Consolas", 11);
    private static readonly Font TERM_FONT_SM = new("Consolas", 9);

    private Theme _theme = T_DARK;
    private readonly string _dataFile;
    private AppData _data = new();
    private readonly TabControl _tabControl = new();
    private readonly DataGridView _dgvAssignments;
    private readonly DataGridView _dgvExams;
    private readonly DataGridView _dgvAll;
    private readonly TextBox _txtFilterAssign = new();
    private readonly TextBox _txtFilterExam = new();
    private readonly TextBox _txtFilterAll = new();
    private readonly ComboBox _cmbStatusAssign = new();
    private readonly ComboBox _cmbStatusExam = new();
    private readonly ComboBox _cmbStatusAll = new();
    private readonly Label _lblSummaryAssign = new();
    private readonly Label _lblSummaryExam = new();
    private readonly Label _lblSummaryAll = new();
    private readonly Button _btnMenu = new();
    private readonly FlowLayoutPanel _topPanel = new();

    public Form1()
    {
        _dataFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StudTrack", "data.json");
        _dgvAssignments = CreateGrid("assignment");
        _dgvExams = CreateGrid("exam");
        _dgvAll = CreateGrid("all");

        InitializeComponent();
        SetupUI();

        LoadData();
        _theme = LoadTheme();
        DoubleBuffered = true;
        ApplyTheme();
        RefreshAll();
        UpdateTitleCount();
    }

    private void UpdateTitleCount()
    {
        var today = DateTime.Today;
        var all = new List<MemoItem>();
        all.AddRange(_data.Assignments);
        all.AddRange(_data.Exams);

        int overdue = 0, dueSoon = 0;
        foreach (var item in all)
        {
            if (item.Status == "Done") continue;
            if (ParseDate(item.Date) is not { } date) continue;
            var diff = (date - today).Days;
            if (diff < 0) overdue++;
            else if (diff <= 7) dueSoon++;
        }

        var parts = new List<string>();
        if (overdue > 0) parts.Add($"{overdue} overdue");
        if (dueSoon > 0) parts.Add($"{dueSoon} due this week");

        Text = parts.Count > 0
            ? $"StudTrack — {string.Join(" | ", parts)}"
            : "StudTrack";
    }

    private void SetupUI()
    {
        Text = "StudTrack";
        Size = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = _theme.Bg;
        ForeColor = _theme.Fg;
        Font = TERM_FONT;

        _topPanel.Dock = DockStyle.Top;
        _topPanel.Height = 36;
        _topPanel.FlowDirection = FlowDirection.RightToLeft;
        _topPanel.Padding = new Padding(8, 6, 8, 0);
        _topPanel.BackColor = _theme.Bg;

        _btnMenu.Text = "...";
        _btnMenu.Width = 40;
        _btnMenu.Height = 28;
        _btnMenu.FlatStyle = FlatStyle.Flat;
        _btnMenu.FlatAppearance.BorderSize = 0;
        _btnMenu.BackColor = Color.Transparent;
        _btnMenu.ForeColor = _theme.Fg;
        _btnMenu.Font = new Font(TERM_FONT.FontFamily, TERM_FONT.Size, FontStyle.Bold);
        _btnMenu.Cursor = Cursors.Hand;
        _btnMenu.Click += (_, _) => ShowMenu();

        _topPanel.Controls.Add(_btnMenu);

        _tabControl.Dock = DockStyle.Fill;
        _tabControl.BackColor = _theme.Bg;
        _tabControl.ForeColor = _theme.Fg;
        _tabControl.SelectedIndexChanged += (_, _) => _tabControl.Invalidate();

        _tabControl.TabPages.Add(CreateTabPage("[ ASSIGNMENTS ]", _dgvAssignments, "assignment"));
        _tabControl.TabPages.Add(CreateTabPage("[ EXAMS ]", _dgvExams, "exam"));
        _tabControl.TabPages.Add(CreateTabPage("[ ALL ITEMS ]", _dgvAll, "all"));

        Controls.Add(_tabControl);
        Controls.Add(_topPanel);

        SetupComboBoxes();
        StyleControls();
    }

    private void SetupComboBoxes()
    {
        foreach (var cmb in new[] { _cmbStatusAssign, _cmbStatusExam, _cmbStatusAll })
        {
            cmb.Items.AddRange(new[] { "All", "Not Assigned", "New", "Pending", "Done" });
            cmb.SelectedIndex = 0;
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
        }
    }

    private void StyleControls()
    {
        foreach (var c in new Control[] { _txtFilterAssign, _txtFilterExam, _txtFilterAll })
            StyleControl(c);

        foreach (var cmb in new[] { _cmbStatusAssign, _cmbStatusExam, _cmbStatusAll })
            StyleControl(cmb);

        foreach (var lbl in new[] { _lblSummaryAssign, _lblSummaryExam, _lblSummaryAll })
            StyleLabel(lbl);
    }

    private void StyleControl(Control c)
    {
        if (c is Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = _theme.Bg;
            btn.ForeColor = _theme.Fg;
            btn.FlatAppearance.BorderColor = _theme.Border;
            btn.FlatAppearance.MouseOverBackColor = _theme.Sel;
            btn.FlatAppearance.MouseDownBackColor = _theme.Dim;
            btn.TextAlign = ContentAlignment.MiddleCenter;
        }

        if (c is TextBox tb)
        {
            tb.BackColor = _theme.Bg;
            tb.ForeColor = _theme.Fg;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }

        if (c is ComboBox cmb)
        {
            cmb.BackColor = _theme.Bg;
            cmb.ForeColor = _theme.Fg;
            cmb.FlatStyle = FlatStyle.Flat;
            cmb.DrawMode = DrawMode.OwnerDrawFixed;
            cmb.DrawItem += (_, e) =>
            {
                e.DrawBackground();
                if (e.Index < 0) return;
                using var fore = new SolidBrush(cmb.ForeColor);
                e.Graphics.DrawString(cmb.Items[e.Index].ToString(), cmb.Font, fore, e.Bounds);
            };
        }
    }

    private void ApplyTheme()
    {
        BackColor = _theme.Bg;
        ForeColor = _theme.Fg;

        _tabControl.BackColor = _theme.Bg;
        _tabControl.ForeColor = _theme.Fg;
        _tabControl.DrawMode = TabDrawMode.Normal;
        foreach (TabPage page in _tabControl.TabPages)
            page.BackColor = _theme.Bg;

        _topPanel.BackColor = _theme.Bg;
        _btnMenu.ForeColor = _theme.Fg;
        _btnMenu.BackColor = Color.Transparent;

        foreach (TabPage page in _tabControl.TabPages)
        {
            foreach (Control c in page.Controls)
            {
                if (c is DataGridView dgv)
                {
                    dgv.BackgroundColor = _theme.Bg;
                    dgv.GridColor = _theme.Dim;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = _theme.Bg;
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = _theme.Fg;
                    dgv.DefaultCellStyle.BackColor = _theme.Bg;
                    dgv.DefaultCellStyle.ForeColor = _theme.Fg;
                    dgv.DefaultCellStyle.SelectionBackColor = _theme.Sel;
                    dgv.DefaultCellStyle.SelectionForeColor = _theme.Fg;
                }
                if (c is FlowLayoutPanel flp)
                {
                    flp.BackColor = _theme.Bg;
                    flp.ForeColor = _theme.Fg;
                    foreach (Control fc in flp.Controls)
                    {
                        fc.BackColor = _theme.Bg;
                        fc.ForeColor = _theme.Fg;
                    }
                }
                if (c is Label lbl)
                {
                    lbl.BackColor = _theme.Bg;
                    lbl.ForeColor = _theme.Dim;
                }
            }
        }

        foreach (var txt in new[] { _txtFilterAssign, _txtFilterExam, _txtFilterAll })
        {
            txt.BackColor = _theme.Bg;
            txt.ForeColor = _theme.Fg;
        }

        foreach (var cmb in new[] { _cmbStatusAssign, _cmbStatusExam, _cmbStatusAll })
        {
            cmb.BackColor = _theme.Bg;
            cmb.ForeColor = _theme.Fg;
        }

        foreach (var lbl in new[] { _lblSummaryAssign, _lblSummaryExam, _lblSummaryAll })
        {
            lbl.BackColor = _theme.Bg;
            lbl.ForeColor = _theme.Dim;
        }

        _tabControl.Invalidate();
        RefreshAll();
    }

    private string ThemeFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StudTrack", "theme.json");

    private Theme LoadTheme()
    {
        try
        {
            if (File.Exists(ThemeFile))
            {
                var json = File.ReadAllText(ThemeFile);
                var name = JsonSerializer.Deserialize<string>(json);
                return name switch
                {
                    "Light" => T_LIGHT,
                    "Blue Ocean" => T_BLUE,
                    "RobCo" => T_ROBCO,
                    "Purple Haze" => T_PURPLE,
                    _ => T_DARK
                };
            }
        }
        catch { }
        return T_DARK;
    }

    private void SaveTheme()
    {
        var dir = Path.GetDirectoryName(ThemeFile);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(_theme.Name);
        File.WriteAllText(ThemeFile, json);
    }

private void ShowMenu()
    {
        var menu = new ContextMenuStrip();
        menu.BackColor = _theme.Bg;
        menu.ForeColor = _theme.Fg;
        menu.Renderer = new ThemeMenuRenderer(_theme);
        menu.Font = TERM_FONT;

        var themes = new[] { T_DARK, T_LIGHT, T_BLUE, T_ROBCO, T_PURPLE };

        var themeMenu = new ToolStripMenuItem("Theme");
        foreach (var t in themes)
        {
            var item = new ToolStripMenuItem(t.Name);
            if (t.Name == _theme.Name)
                item.Font = new Font(item.Font, FontStyle.Bold);
            item.Click += (_, _) =>
            {
                _theme = t;
                SaveTheme();
                ApplyTheme();
                menu.Close();
            };
            themeMenu.DropDownItems.Add(item);
        }

        var fileMenu = new ToolStripMenuItem("File");
        var openDataItem = new ToolStripMenuItem("Open Data Folder");
        openDataItem.Click += (_, _) =>
        {
            var dir = Path.GetDirectoryName(_dataFile);
            if (!string.IsNullOrEmpty(dir))
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
            }
            menu.Close();
        };
        var openFileItem = new ToolStripMenuItem("Open data.json");
        openFileItem.Click += (_, _) =>
        {
            if (File.Exists(_dataFile))
                Process.Start(new ProcessStartInfo(_dataFile) { UseShellExecute = true });
            else
                MessageBox.Show("No data file found yet.", "StudTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
            menu.Close();
        };
        fileMenu.DropDownItems.Add(openDataItem);
        fileMenu.DropDownItems.Add(openFileItem);

        menu.Items.Add(themeMenu);
        menu.Items.Add(fileMenu);

        menu.Show(_btnMenu, new Point(0, _btnMenu.Height));
    }

    private static DateTime? ParseDate(string? date)
    {
        if (string.IsNullOrEmpty(date)) return null;
        if (DateTime.TryParse(date, out var dt)) return dt;
        return null;
    }

    private void StyleLabel(Label lbl)
    {
        lbl.BackColor = _theme.Bg;
        lbl.ForeColor = _theme.Dim;
        lbl.Font = TERM_FONT_SM;
    }

    private DataGridView CreateGrid(string kind)
    {
        var dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeColumns = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = TERM_FONT,
            BackgroundColor = _theme.Bg,
            GridColor = _theme.Dim,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 30
        };

        dgv.RowTemplate.Height = 28;

        dgv.ColumnHeadersDefaultCellStyle.BackColor = _theme.Bg;
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = _theme.Fg;
        dgv.ColumnHeadersDefaultCellStyle.Font = TERM_FONT;

        dgv.DefaultCellStyle.BackColor = _theme.Bg;
        dgv.DefaultCellStyle.ForeColor = _theme.Fg;
        dgv.DefaultCellStyle.Font = TERM_FONT;
        dgv.DefaultCellStyle.SelectionBackColor = _theme.Sel;
        dgv.DefaultCellStyle.SelectionForeColor = _theme.Fg;

        dgv.CellFormatting += Dgv_CellFormatting;
        dgv.DataBindingComplete += (_, _) =>
        {
            dgv.ClearSelection();
            dgv.CurrentCell = null;
        };
        dgv.MouseClick += (_, e) =>
        {
            var hit = dgv.HitTest(e.X, e.Y);
            if (hit.Type == DataGridViewHitTestType.None)
            {
                dgv.ClearSelection();
                dgv.CurrentCell = null;
            }
        };

        dgv.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            ShowDetailModal(dgv, e.RowIndex);
        };

        return dgv;
    }

    private TabPage CreateTabPage(string title, DataGridView dgv, string kind)
    {
        var page = new TabPage(title)
        {
            BackColor = _theme.Bg,
            UseVisualStyleBackColor = false
        };

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 35,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(5, 3, 5, 0),
            AutoSize = true,
            BackColor = _theme.Bg
        };

        var searchIcon = new Label { Text = ">>", TextAlign = ContentAlignment.MiddleLeft, AutoSize = true };
        StyleLabel(searchIcon);

        var txtFilter = GetFilterBox(kind);
        txtFilter.PlaceholderText = "Search subject...";
        txtFilter.Width = 180;
        txtFilter.TextChanged += (_, _) => ApplyFilter(kind);
        StyleControl(txtFilter);

        var statusLabel = new Label { Text = "Status:", TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0), AutoSize = true };
        StyleLabel(statusLabel);
        statusLabel.ForeColor = _theme.Fg;

        var cmbFilter = GetStatusCombo(kind);
        cmbFilter.Width = 130;
        cmbFilter.SelectedIndexChanged += (_, _) => ApplyFilter(kind);
        StyleControl(cmbFilter);

        filterPanel.Controls.Add(searchIcon);
        filterPanel.Controls.Add(txtFilter);
        filterPanel.Controls.Add(statusLabel);
        filterPanel.Controls.Add(cmbFilter);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 35,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(5),
            AutoSize = true,
            BackColor = _theme.Bg
        };

        var btnAdd = new Button { Text = "Add", Width = 90, Height = 28 };
        StyleControl(btnAdd);
        btnAdd.Click += (_, _) => ShowAddDialog(kind);

        btnPanel.Controls.Add(btnAdd);

        var summary = GetSummaryLabel(kind);
        summary.Dock = DockStyle.Bottom;
        summary.Height = 24;
        summary.TextAlign = ContentAlignment.MiddleLeft;
        summary.Padding = new Padding(8, 0, 0, 0);
        StyleLabel(summary);

        page.Controls.Add(dgv);
        page.Controls.Add(filterPanel);
        page.Controls.Add(btnPanel);
        page.Controls.Add(summary);

        return page;
    }

    private TextBox GetFilterBox(string kind) => kind switch
    {
        "assignment" => _txtFilterAssign,
        "exam" => _txtFilterExam,
        _ => _txtFilterAll
    };

    private ComboBox GetStatusCombo(string kind) => kind switch
    {
        "assignment" => _cmbStatusAssign,
        "exam" => _cmbStatusExam,
        _ => _cmbStatusAll
    };

    private Label GetSummaryLabel(string kind) => kind switch
    {
        "assignment" => _lblSummaryAssign,
        "exam" => _lblSummaryExam,
        _ => _lblSummaryAll
    };

    private DataGridView GetGrid(string kind) => kind switch
    {
        "assignment" => _dgvAssignments,
        "exam" => _dgvExams,
        _ => _dgvAll
    };

    private void ApplyFilter(string kind)
    {
        var dgv = GetGrid(kind);
        if (dgv.DataSource is not DataTable dt) return;

        var search = GetFilterBox(kind).Text.Trim();
        var status = GetStatusCombo(kind).SelectedItem?.ToString();

        var filters = new List<string>();

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.Replace("'", "''");
            filters.Add($"(Subject LIKE '%{s}%' OR Title LIKE '%{s}%' OR Description LIKE '%{s}%')");
        }

        if (!string.IsNullOrEmpty(status) && status != "All")
            filters.Add($"Status = '{status.Replace("'", "''")}'");

        dt.DefaultView.RowFilter = filters.Count > 0 ? string.Join(" AND ", filters) : null;

        UpdateSummary(kind);
    }

    private void UpdateSummary(string kind)
    {
        var dgv = GetGrid(kind);
        var lbl = GetSummaryLabel(kind);

        if (dgv.DataSource is not DataTable dt)
        {
            lbl.Text = "";
            return;
        }

        int total = dt.Rows.Count;
        int visible = dt.DefaultView.Count;

        int na = 0, nw = 0, pd = 0, dn = 0;
        foreach (DataRowView rv in dt.DefaultView)
        {
            var s = rv["Status"]?.ToString();
            if (s == "Not Assigned") na++;
            else if (s == "New") nw++;
            else if (s == "Pending") pd++;
            else if (s == "Done") dn++;
        }

        var parts = new List<string>();
        if (na > 0) parts.Add($"● Not Assigned: {na}");
        if (nw > 0) parts.Add($"● New: {nw}");
        if (pd > 0) parts.Add($"● Pending: {pd}");
        if (dn > 0) parts.Add($"● Done: {dn}");
        parts.Add($"Total: {visible}");

        lbl.Text = string.Join("  |  ", parts);
        lbl.ForeColor = visible == total ? _theme.Dim : _theme.Fg;
    }

    private void RefreshGrid(DataGridView dgv, List<MemoItem> items)
    {
        var dt = new DataTable();
        dt.Columns.Add("Subject");
        dt.Columns.Add("Title");
        dt.Columns.Add("Description");
        dt.Columns.Add("Date", typeof(DateTime));
        dt.Columns.Add("Status");

        foreach (var item in items)
        {
            var row = dt.NewRow();
            row["Subject"] = item.Subject;
            row["Title"] = item.Title;
            row["Description"] = item.Description;
            row["Date"] = ParseDate(item.Date) is { } d ? d : DBNull.Value;
            row["Status"] = item.Status;
            dt.Rows.Add(row);
        }

        dgv.DataSource = dt;
        dgv.PerformLayout();

        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

        if (dgv.Columns["Subject"] is { } subjCol) subjCol.Width = 90;
        if (dgv.Columns["Title"] is { } titleCol) titleCol.Width = 180;
        if (dgv.Columns["Date"] is { } dateCol)
        {
            dateCol.Width = 120;
            dateCol.DefaultCellStyle.Format = "dd MMM yyyy";
        }
        if (dgv.Columns["Status"] is { } statusCol) statusCol.Width = 120;
        if (dgv.Columns["Description"] is { } descCol) descCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    private void RefreshAll()
    {
        _dgvAssignments.DataSource = null;
        _dgvExams.DataSource = null;
        _dgvAll.DataSource = null;

        var sortedAssignments = _data.Assignments
            .OrderBy(x => ParseDate(x.Date) ?? DateTime.MaxValue)
            .ToList();
        var sortedExams = _data.Exams
            .OrderBy(x => ParseDate(x.Date) ?? DateTime.MaxValue)
            .ToList();

        var all = new List<MemoItem>();
        all.AddRange(sortedAssignments);
        all.AddRange(sortedExams);
        all = all.OrderBy(x => ParseDate(x.Date) ?? DateTime.MaxValue).ToList();

        RefreshGrid(_dgvAssignments, sortedAssignments);
        RefreshGrid(_dgvExams, sortedExams);
        RefreshGrid(_dgvAll, all);
    }

    private void LoadData()
    {
        try
        {
            if (File.Exists(_dataFile))
            {
                var json = File.ReadAllText(_dataFile);
                _data = JsonSerializer.Deserialize<AppData>(json) ?? new AppData();
            }
        }
        catch
        {
            _data = new AppData();
        }
    }

    private void SaveData()
    {
        var dir = Path.GetDirectoryName(_dataFile);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_dataFile, json);
    }

    private static Color GetStatusColor(string status) => status switch
    {
        "Not Assigned" => Color.Red,
        "New" => Color.Green,
        "Pending" => Color.Goldenrod,
        "Done" => Color.Gray,
        _ => Color.Black
    };

    private void Dgv_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView dgv) return;
        if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;

        var row = dgv.Rows[e.RowIndex];
        if (row.Cells["Date"].Value is DateTime dateVal && row.Cells["Status"].Value?.ToString() != "Done")
        {
            var today = DateTime.Today;
            var diff = (dateVal - today).Days;

            Color rowColor;
            if (diff < 0)
                rowColor = _theme.Overdue;
            else if (diff <= 3)
                rowColor = _theme.DueSoon;
            else if (diff <= 7)
                rowColor = _theme.DueYellow;
            else
                rowColor = _theme.Bg;

            row.DefaultCellStyle.BackColor = rowColor;
            row.DefaultCellStyle.SelectionBackColor = rowColor;
        }

        if (e.ColumnIndex < 0 || e.ColumnIndex >= dgv.Columns.Count) return;
        if (dgv.Columns[e.ColumnIndex].HeaderText != "Status") return;
        if (e.Value is not string status) return;
        if (e.CellStyle == null) return;

        e.CellStyle.ForeColor = GetStatusColor(status);
        e.CellStyle.SelectionForeColor = GetStatusColor(status);
        e.CellStyle.Font = new Font(dgv.Font, FontStyle.Bold);
        e.Value = $"● {status}";
        e.FormattingApplied = true;
    }

    private void ShowAddDialog(string kind)
    {
        ShowDialog(kind, null);
    }

    private void ShowDialog(string kind, MemoItem? existing)
    {
        bool isEdit = existing != null;
        bool isAssignment = kind == "assignment" || (kind == "all" && existing?.Type == "assignment");

        var form = new Form
        {
            Text = isEdit ? "[ EDIT ITEM ]" : "[ ADD ITEM ]",
            Size = new Size(520, 360),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = _theme.Bg,
            ForeColor = _theme.Fg,
            Font = TERM_FONT,
            Padding = new Padding(0)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(16, 12, 16, 4),
            BackColor = _theme.Bg
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, i == 2 ? 40 : 15));

        string[] labels = { "Subject:", "Title:", "Description:", "Date:", "Status:" };
        var txtSubject = new TextBox { Text = existing?.Subject ?? "", BackColor = _theme.Bg, ForeColor = _theme.Fg, Font = TERM_FONT, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
        var txtTitle = new TextBox { Text = existing?.Title ?? "", BackColor = _theme.Bg, ForeColor = _theme.Fg, Font = TERM_FONT, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
        var txtDescription = new TextBox { Text = existing?.Description ?? "", BackColor = _theme.Bg, ForeColor = _theme.Fg, Font = TERM_FONT, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill, Multiline = true };
        var dtpDate = new DateTimePicker { Value = ParseDate(existing?.Date) ?? DateTime.Today, Format = DateTimePickerFormat.Short, BackColor = _theme.Bg, ForeColor = _theme.Fg, Font = TERM_FONT, Dock = DockStyle.Fill };
        var cmbStatus = new ComboBox
        {
            BackColor = _theme.Bg,
            ForeColor = _theme.Fg,
            Font = TERM_FONT,
            FlatStyle = FlatStyle.Flat,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill
        };
        cmbStatus.Items.AddRange(new[] { "Not Assigned", "New", "Pending", "Done" });
        cmbStatus.SelectedItem = existing?.Status ?? "Not Assigned";
        StyleControl(cmbStatus);

        var fields = new Control[] { txtSubject, txtTitle, txtDescription, dtpDate, cmbStatus };

        for (int i = 0; i < 5; i++)
        {
            var lbl = new Label
            {
                Text = labels[i],
                TextAlign = ContentAlignment.TopLeft,
                Dock = DockStyle.Fill,
                Font = new Font(TERM_FONT.FontFamily, TERM_FONT.Size + 1f, FontStyle.Bold),
                ForeColor = _theme.Fg,
                BackColor = _theme.Bg,
                Padding = new Padding(0, 6, 0, 0)
            };
            layout.Controls.Add(lbl, 0, i);
            layout.Controls.Add(fields[i], 1, i);
        }

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 44,
            Padding = new Padding(0, 0, 16, 10),
            BackColor = _theme.Bg
        };

        var btnCancel = new Button { Text = "Cancel", Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
        StyleControl(btnCancel);
        var btnOk = new Button { Text = "OK", Width = 90, Height = 30, DialogResult = DialogResult.OK };
        StyleControl(btnOk);
        btnOk.BackColor = Color.FromArgb(0, 100, 0);
        btnOk.ForeColor = Color.FromArgb(0, 255, 0);
        btnOk.FlatAppearance.BorderColor = Color.FromArgb(0, 200, 0);
        btnOk.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 130, 0);
        btnOk.FlatAppearance.MouseDownBackColor = Color.FromArgb(0, 80, 0);

        btnPanel.Controls.Add(btnCancel);
        btnPanel.Controls.Add(btnOk);

        form.Controls.Add(layout);
        form.Controls.Add(btnPanel);
        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;

        if (form.ShowDialog(this) == DialogResult.OK)
        {
            if (string.IsNullOrWhiteSpace(txtSubject.Text))
            {
                MessageBox.Show("Subject is required.", "StudTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var item = new MemoItem
            {
                Type = isAssignment ? "assignment" : "exam",
                Subject = txtSubject.Text.Trim(),
                Title = txtTitle.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                Date = dtpDate.Value.ToString("yyyy-MM-dd"),
                Status = cmbStatus.SelectedItem?.ToString() ?? "Not Assigned"
            };

            if (isEdit && existing != null)
            {
                var list = isAssignment ? _data.Assignments : _data.Exams;
                int idx = list.FindIndex(e =>
                    e.Subject == existing.Subject &&
                    e.Title == existing.Title &&
                    e.Description == existing.Description &&
                    e.Date == existing.Date);
                if (idx >= 0)
                    list[idx] = item;
                else
                    list.Add(item);
            }
            else
            {
                var list = isAssignment ? _data.Assignments : _data.Exams;
                list.Add(item);
            }

            SaveData();
            RefreshAll();
            UpdateTitleCount();
            foreach (var k in new[] { "assignment", "exam", "all" })
                ApplyFilter(k);
        }
    }

    private void ShowDetailModal(DataGridView dgv, int rowIndex)
    {
        string kind = dgv == _dgvAssignments ? "assignment" : dgv == _dgvExams ? "exam" : "all";

        var row = dgv.Rows[rowIndex];
        var subject = row.Cells["Subject"].Value?.ToString() ?? "";
        var title = row.Cells["Title"].Value?.ToString() ?? "";
        var description = row.Cells["Description"].Value?.ToString() ?? "";
        var dateVal = row.Cells["Date"].Value;
        var date = dateVal is DateTime dt ? dt.ToString("dd MMM yyyy") : dateVal?.ToString() ?? "";
        var status = row.Cells["Status"].Value?.ToString()?.TrimStart('●', ' ') ?? "";
        var type = dgv.Columns.Contains("Type") ? row.Cells["Type"].Value?.ToString() ?? "" : "";

        var form = new Form
        {
            Text = "[ ITEM DETAILS ]",
            Size = new Size(520, 380),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = _theme.Bg,
            ForeColor = _theme.Fg,
            Font = TERM_FONT
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(16, 12, 16, 4),
            BackColor = _theme.Bg
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 15));

        string[] labels = { "Subject:", "Title:", "Description:", "Date:", "Status:" };
        string[] values = { subject, title, description, date, $"● {status}" };
        Color[] statusColors =
        {
            _theme.Fg, _theme.Fg, _theme.Fg, _theme.Fg,
            status switch { "Not Assigned" => Color.Red, "New" => Color.Green, "Pending" => Color.Goldenrod, "Done" => Color.Gray, _ => _theme.Fg }
        };

        for (int i = 0; i < 5; i++)
        {
            var lbl = new Label
            {
                Text = labels[i],
                TextAlign = ContentAlignment.TopLeft,
                Dock = DockStyle.Fill,
                Font = new Font(TERM_FONT.FontFamily, TERM_FONT.Size + 1f, FontStyle.Bold),
                ForeColor = _theme.Fg,
                BackColor = _theme.Bg,
                Padding = new Padding(0, 6, 0, 0)
            };
            layout.Controls.Add(lbl, 0, i);

            var val = new Label
            {
                Text = values[i],
                TextAlign = ContentAlignment.TopLeft,
                Dock = DockStyle.Fill,
                Font = TERM_FONT,
                ForeColor = statusColors[i],
                BackColor = _theme.Bg,
                Padding = new Padding(0, 6, 0, 0),
                AutoSize = false
            };
            layout.Controls.Add(val, 1, i);
        }

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(0, 0, 16, 10),
            BackColor = _theme.Bg
        };

        var btnClose = new Button { Text = "Close", Width = 90, Height = 32, DialogResult = DialogResult.Cancel };
        StyleControl(btnClose);

        var btnDelete = new Button { Text = "Delete", Width = 90, Height = 32 };
        StyleControl(btnDelete);
        btnDelete.BackColor = Color.FromArgb(80, 0, 0);
        btnDelete.ForeColor = Color.FromArgb(255, 80, 80);
        btnDelete.FlatAppearance.BorderColor = Color.FromArgb(200, 50, 50);
        btnDelete.FlatAppearance.MouseOverBackColor = Color.FromArgb(120, 0, 0);
        btnDelete.FlatAppearance.MouseDownBackColor = Color.FromArgb(60, 0, 0);
        btnDelete.Text = "Delete";
        btnDelete.Click += (_, _) =>
        {
            if (MessageBox.Show($"Delete \"{title}\"?", "StudTrack", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                string itemKind = kind;
                if (kind == "all" && !string.IsNullOrEmpty(type))
                    itemKind = type == "Exam" ? "exam" : "assignment";

                var list = itemKind == "exam" ? _data.Exams : _data.Assignments;
                int idx = list.FindIndex(e => e.Subject == subject && e.Title == title);
                if (idx >= 0)
                    list.RemoveAt(idx);

                SaveData();
                RefreshAll();
                UpdateTitleCount();
                foreach (var k in new[] { "assignment", "exam", "all" })
                    ApplyFilter(k);
                form.Close();
            }
        };

        var btnEdit = new Button { Text = "Edit", Width = 90, Height = 32 };
        StyleControl(btnEdit);
        btnEdit.BackColor = Color.FromArgb(0, 80, 0);
        btnEdit.ForeColor = Color.FromArgb(0, 255, 0);
        btnEdit.FlatAppearance.BorderColor = Color.FromArgb(0, 200, 0);
        btnEdit.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 130, 0);
        btnEdit.FlatAppearance.MouseDownBackColor = Color.FromArgb(0, 60, 0);
        btnEdit.Text = "Edit";
        btnEdit.Click += (_, _) =>
        {
            form.Close();
            var existing = new MemoItem
            {
                Subject = subject,
                Title = title,
                Description = description,
                Date = dateVal is DateTime d ? d.ToString("yyyy-MM-dd") : dateVal?.ToString() ?? "",
                Status = status
            };
            if (kind == "all" && !string.IsNullOrEmpty(type))
                existing.Type = type == "Exam" ? "exam" : "assignment";
            else
                existing.Type = kind;
            ShowDialog(kind, existing);
        };

        btnPanel.Controls.Add(btnClose);
        btnPanel.Controls.Add(btnDelete);
        btnPanel.Controls.Add(btnEdit);

        form.Controls.Add(layout);
        form.Controls.Add(btnPanel);
        form.CancelButton = btnClose;
        form.ShowDialog(this);
    }
}

public class MemoItem
{
    public string Type { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Date { get; set; } = "";
    public string Status { get; set; } = "";
}

public class AppData
{
    public List<MemoItem> Assignments { get; set; } = new();
    public List<MemoItem> Exams { get; set; } = new();
}

internal class ThemeMenuRenderer : ToolStripProfessionalRenderer
{
    private readonly Form1.Theme _theme;

    internal ThemeMenuRenderer(Form1.Theme theme) : base(new ThemeColorTable(theme))
    {
        _theme = theme;
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        using var brush = new SolidBrush(e.Item.Selected ? _theme.Sel : _theme.Bg);
        e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? _theme.Fg : _theme.Dim;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(_theme.Bg);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(_theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(_theme.Dim);
        var y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 0, y, e.Item.Width, y);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = _theme.Fg;
        base.OnRenderArrow(e);
    }
}

internal class ThemeColorTable : ProfessionalColorTable
{
    private readonly Form1.Theme _theme;

    internal ThemeColorTable(Form1.Theme theme)
    {
        _theme = theme;
    }

    public override Color ToolStripDropDownBackground => _theme.Bg;
    public override Color MenuBorder => _theme.Border;
    public override Color MenuItemBorder => _theme.Sel;
    public override Color MenuItemSelected => _theme.Sel;
    public override Color MenuStripGradientBegin => _theme.Bg;
    public override Color MenuStripGradientEnd => _theme.Bg;
    public override Color MenuItemSelectedGradientBegin => _theme.Sel;
    public override Color MenuItemSelectedGradientEnd => _theme.Sel;
    public override Color MenuItemPressedGradientBegin => _theme.Bg;
    public override Color MenuItemPressedGradientEnd => _theme.Bg;
    public override Color SeparatorDark => _theme.Dim;
    public override Color SeparatorLight => _theme.Dim;
    public override Color ImageMarginGradientBegin => _theme.Bg;
    public override Color ImageMarginGradientMiddle => _theme.Bg;
    public override Color ImageMarginGradientEnd => _theme.Bg;
}
