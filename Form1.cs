using System.Data;
using System.Text.Json;

namespace StudTrack;

public partial class Form1 : Form
{
    private static readonly Color C_BG = Color.FromArgb(10, 10, 10);
    private static readonly Color C_FG = Color.FromArgb(0, 204, 68);
    private static readonly Color C_DIM = Color.FromArgb(0, 102, 34);
    private static readonly Color C_SEL = Color.FromArgb(0, 51, 17);
    private static readonly Font TERM_FONT = new("Consolas", 11);
    private static readonly Font TERM_FONT_SM = new("Consolas", 9);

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

    public Form1()
    {
        _dataFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StudTrack", "data.json");
        _dgvAssignments = CreateGrid("assignment");
        _dgvExams = CreateGrid("exam");
        _dgvAll = CreateAllGrid();

        InitializeComponent();
        SetupUI();

        LoadData();
        RefreshAll();
    }

    private void SetupUI()
    {
        Text = "StudTrack";
        Size = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = C_BG;
        ForeColor = C_FG;
        Font = TERM_FONT;

        _tabControl.Dock = DockStyle.Fill;
        _tabControl.BackColor = C_BG;
        _tabControl.ForeColor = C_FG;
        _tabControl.SelectedIndexChanged += (_, _) => _tabControl.Invalidate();

        _tabControl.TabPages.Add(CreateTabPage("[ ASSIGNMENTS ]", _dgvAssignments, "assignment"));
        _tabControl.TabPages.Add(CreateTabPage("[ EXAMS ]", _dgvExams, "exam"));
        _tabControl.TabPages.Add(CreateTabPage("[ ALL ITEMS ]", _dgvAll, "all"));

        Controls.Add(_tabControl);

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

    private static void StyleControl(Control c)
    {
        c.BackColor = C_BG;
        c.ForeColor = C_FG;
        c.Font = TERM_FONT;

        if (c is TextBox tb)
            tb.BorderStyle = BorderStyle.FixedSingle;

        if (c is Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = C_DIM;
            btn.FlatAppearance.MouseOverBackColor = C_SEL;
            btn.TextAlign = ContentAlignment.MiddleCenter;
        }

        if (c is ComboBox cmb)
        {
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

    private static DateTime? ParseDate(string? date)
    {
        if (string.IsNullOrEmpty(date)) return null;
        if (DateTime.TryParse(date, out var dt)) return dt;
        return null;
    }

    private static void StyleLabel(Label lbl)
    {
        lbl.BackColor = C_BG;
        lbl.ForeColor = C_DIM;
        lbl.Font = TERM_FONT_SM;
    }

    private DataGridView CreateGrid(string kind)
    {
        var dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = TERM_FONT,
            BackgroundColor = C_BG,
            GridColor = C_DIM,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersHeight = 30
        };

        dgv.RowTemplate.Height = 28;

        dgv.ColumnHeadersDefaultCellStyle.BackColor = C_BG;
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = C_FG;
        dgv.ColumnHeadersDefaultCellStyle.Font = TERM_FONT;

        dgv.DefaultCellStyle.BackColor = C_BG;
        dgv.DefaultCellStyle.ForeColor = C_FG;
        dgv.DefaultCellStyle.Font = TERM_FONT;
        dgv.DefaultCellStyle.SelectionBackColor = C_SEL;
        dgv.DefaultCellStyle.SelectionForeColor = C_FG;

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

        return dgv;
    }

    private DataGridView CreateAllGrid()
    {
        var dgv = CreateGrid("all");
        return dgv;
    }

    private TabPage CreateTabPage(string title, DataGridView dgv, string kind)
    {
        var page = new TabPage(title)
        {
            BackColor = C_BG,
            UseVisualStyleBackColor = false
        };

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 35,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(5, 3, 5, 0),
            AutoSize = true,
            BackColor = C_BG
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
        statusLabel.ForeColor = C_FG;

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
            BackColor = C_BG
        };

        var btnAdd = new Button { Text = "[ Add ]", Width = 80, Height = 28 };
        StyleControl(btnAdd);
        btnAdd.Click += (_, _) => ShowAddDialog(kind);

        var btnEdit = new Button { Text = "[ Edit ]", Width = 80, Height = 28 };
        StyleControl(btnEdit);
        btnEdit.Click += (_, _) => ShowEditDialog(kind);

        var btnDel = new Button { Text = "[ Del ]", Width = 80, Height = 28 };
        StyleControl(btnDel);
        btnDel.Click += (_, _) => DeleteItem(kind);

        btnPanel.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDel });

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
            filters.Add($"Subject LIKE '%{search.Replace("'", "''")}%'");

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
        lbl.ForeColor = visible == total ? C_DIM : C_FG;
    }

    private void RefreshGrid(DataGridView dgv, List<MemoItem> items, bool showType)
    {
        var dt = new DataTable();
        if (showType) dt.Columns.Add("Type");
        dt.Columns.Add("Subject");
        dt.Columns.Add("Title");
        dt.Columns.Add("Description");
        dt.Columns.Add("Date", typeof(DateTime));
        dt.Columns.Add("Status");

        foreach (var item in items)
        {
            var row = dt.NewRow();
            if (showType)
                row["Type"] = item.Type == "assignment" ? "Assignment" : "Exam";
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

        if (dgv.Columns["Type"] is { } typeCol) typeCol.Width = 70;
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

        var all = new List<MemoItem>();
        all.AddRange(_data.Assignments);
        all.AddRange(_data.Exams);

        RefreshGrid(_dgvAssignments, _data.Assignments, false);
        RefreshGrid(_dgvExams, _data.Exams, false);
        RefreshGrid(_dgvAll, all, false);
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

    private void ShowEditDialog(string kind)
    {
        var dgv = GetGrid(kind);
        if (dgv.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select an item first.", "StudTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgv.SelectedRows[0];
        var subject = row.Cells["Subject"].Value?.ToString() ?? "";
        var title = row.Cells["Title"].Value?.ToString() ?? "";
        var description = row.Cells["Description"].Value?.ToString() ?? "";
        var dateVal = row.Cells["Date"].Value;
        var date = dateVal is DateTime dt ? dt.ToString("yyyy-MM-dd") : dateVal?.ToString() ?? "";
        var status = row.Cells["Status"].Value?.ToString()?.TrimStart('●', ' ') ?? "";

        var existing = new MemoItem
        {
            Subject = subject,
            Title = title,
            Description = description,
            Date = date,
            Status = status
        };

        // Determine actual type for "all" tab
        if (kind == "all" && row.Cells["Type"].Value?.ToString() is string typeStr)
        {
            existing.Type = typeStr == "Exam" ? "exam" : "assignment";
        }
        else
        {
            existing.Type = kind;
        }

        ShowDialog(kind, existing);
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
            BackColor = C_BG,
            ForeColor = C_FG,
            Font = TERM_FONT,
            Padding = new Padding(0)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(16, 12, 16, 4),
            BackColor = C_BG
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, i == 2 ? 40 : 15));

        string[] labels = { "Subject:", "Title:", "Description:", "Date:", "Status:" };
        var txtSubject = new TextBox { Text = existing?.Subject ?? "", BackColor = C_BG, ForeColor = C_FG, Font = TERM_FONT, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
        var txtTitle = new TextBox { Text = existing?.Title ?? "", BackColor = C_BG, ForeColor = C_FG, Font = TERM_FONT, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
        var txtDescription = new TextBox { Text = existing?.Description ?? "", BackColor = C_BG, ForeColor = C_FG, Font = TERM_FONT, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill, Multiline = true };
        var dtpDate = new DateTimePicker { Value = ParseDate(existing?.Date) ?? DateTime.Today, Format = DateTimePickerFormat.Short, BackColor = C_BG, ForeColor = C_FG, Font = TERM_FONT, Dock = DockStyle.Fill };
        var cmbStatus = new ComboBox
        {
            BackColor = C_BG,
            ForeColor = C_FG,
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
                ForeColor = C_FG,
                BackColor = C_BG,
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
            BackColor = C_BG
        };

        var btnCancel = new Button { Text = "Cancel", Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
        StyleControl(btnCancel);
        var btnOk = new Button { Text = "OK", Width = 90, Height = 30, DialogResult = DialogResult.OK };
        btnOk.BackColor = Color.FromArgb(0, 100, 0);
        btnOk.ForeColor = Color.FromArgb(0, 255, 0);
        btnOk.FlatAppearance.BorderColor = Color.FromArgb(0, 200, 0);
        btnOk.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 130, 0);
        StyleControl(btnOk);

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
            foreach (var k in new[] { "assignment", "exam", "all" })
                ApplyFilter(k);
        }
    }

    private void DeleteItem(string kind)
    {
        var dgv = GetGrid(kind);
        if (dgv.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select an item first.", "StudTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgv.SelectedRows[0];
        var subject = row.Cells["Subject"].Value?.ToString() ?? "";
        var title = row.Cells["Title"].Value?.ToString() ?? "";

        if (MessageBox.Show($"Delete \"{title}\"?", "StudTrack", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        string itemKind = kind;
        if (kind == "all" && row.Cells["Type"].Value?.ToString() is string typeStr)
            itemKind = typeStr == "Exam" ? "exam" : "assignment";

        var list = itemKind == "exam" ? _data.Exams : _data.Assignments;
        int idx = list.FindIndex(e => e.Subject == subject && e.Title == title);
        if (idx >= 0)
            list.RemoveAt(idx);

        SaveData();
        RefreshAll();
        foreach (var k in new[] { "assignment", "exam", "all" })
            ApplyFilter(k);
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
