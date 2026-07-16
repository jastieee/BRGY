using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Views;

public class ResidentsView : UserControl
{
    private const int PageSize = 50;

    private readonly ResidentService _residents = new();

    private TextBox _search = null!;
    private ComboBox _statusFilter = null!;
    private DataGridView _grid = null!;
    private Label _summary = null!;
    private Button _prev = null!;
    private Button _next = null!;
    private Button _edit = null!;
    private Button _delete = null!;

    private int _page = 1;
    private int _totalPages = 1;

    /// <summary>Flat shape bound to the grid. Keeps display formatting out of the entity.</summary>
    private class Row
    {
        public int Id { get; init; }
        public string ResidentNumber { get; init; } = "";
        public string Name { get; init; } = "";
        public int Age { get; init; }
        public string Sex { get; init; } = "";
        public string CivilStatus { get; init; } = "";
        public string Household { get; init; } = "";
        public string Status { get; init; } = "";
    }

    public ResidentsView()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        BuildUi();
        LoadData();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Theme.Background };

        var title = Theme.Heading("Residents");
        title.Location = new Point(0, 0);

        var subtitle = Theme.Caption("Search, add, and maintain the barangay's resident records.");
        subtitle.Location = new Point(2, 32);

        _search = Theme.TextBoxControl(280);
        _search.Location = new Point(2, 60);
        _search.PlaceholderText = "Search by name or resident number...";
        // Re-query on every keystroke. The dataset is barangay-sized and indexed,
        // so debouncing would add complexity for no perceptible gain.
        _search.TextChanged += (_, _) => { _page = 1; LoadData(); };

        _statusFilter = Theme.ComboBoxControl(160);
        _statusFilter.Location = new Point(292, 60);
        _statusFilter.Items.Add("All statuses");
        foreach (var status in Enum.GetValues<ResidencyStatus>())
            _statusFilter.Items.Add(status.ToString());
        _statusFilter.SelectedIndex = 1; // default to Active
        _statusFilter.SelectedIndexChanged += (_, _) => { _page = 1; LoadData(); };

        var add = Theme.PrimaryButton("+ Add Resident");
        add.Width = 140;
        add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        add.Click += OnAdd;
        add.Visible = UserSession.Can(Permission.CreateResident);

        _edit = Theme.SecondaryButton("Edit");
        _edit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _edit.Click += OnEdit;
        _edit.Visible = UserSession.Can(Permission.EditResident);

        _delete = Theme.DangerButton("Remove");
        _delete.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _delete.Click += OnDelete;
        _delete.Visible = UserSession.Can(Permission.DeleteResident);

        header.Controls.AddRange(new Control[] { title, subtitle, _search, _statusFilter, add, _edit, _delete });

        void PositionButtons()
        {
            var right = header.ClientSize.Width;
            add.Location = new Point(right - add.Width, 58);
            _edit.Location = new Point(add.Left - _edit.Width - 8, 58);
            _delete.Location = new Point(_edit.Left - _delete.Width - 8, 58);
        }
        header.Resize += (_, _) => PositionButtons();
        header.HandleCreated += (_, _) => PositionButtons();

        // --- Grid --------------------------------------------------------
        _grid = Theme.Grid();
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OnEdit(this, EventArgs.Empty); };

        var gridHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Padding = new Padding(1),
            BorderStyle = BorderStyle.FixedSingle
        };
        gridHost.Controls.Add(_grid);

        // --- Footer / paging ---------------------------------------------
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Theme.Background };

        _summary = Theme.Caption("");
        _summary.Location = new Point(2, 18);

        _prev = Theme.SecondaryButton("Previous");
        _prev.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _prev.Click += (_, _) => { if (_page > 1) { _page--; LoadData(); } };

        _next = Theme.SecondaryButton("Next");
        _next.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _next.Click += (_, _) => { if (_page < _totalPages) { _page++; LoadData(); } };

        footer.Controls.AddRange(new Control[] { _summary, _prev, _next });

        void PositionPaging()
        {
            var right = footer.ClientSize.Width;
            _next.Location = new Point(right - _next.Width, 10);
            _prev.Location = new Point(_next.Left - _prev.Width - 8, 10);
        }
        footer.Resize += (_, _) => PositionPaging();
        footer.HandleCreated += (_, _) => PositionPaging();

        Controls.Add(gridHost);
        Controls.Add(footer);
        Controls.Add(header);
    }

    private void LoadData()
    {
        try
        {
            ResidencyStatus? status = _statusFilter.SelectedIndex <= 0
                ? null
                : (ResidencyStatus)Enum.Parse(typeof(ResidencyStatus), _statusFilter.SelectedItem!.ToString()!);

            var result = _residents.Search(_search.Text, status: status, page: _page, pageSize: PageSize);

            _totalPages = Math.Max(1, result.TotalPages);

            _grid.DataSource = result.Items.Select(r => new Row
            {
                Id = r.Id,
                ResidentNumber = r.ResidentNumber,
                Name = r.ListingName,
                Age = r.Age,
                Sex = r.Sex.ToString(),
                CivilStatus = r.CivilStatus.ToString(),
                Household = r.Household?.HouseholdNumber ?? "—",
                Status = r.ResidencyStatus.ToString()
            }).ToList();

            ConfigureColumns();

            var from = result.TotalCount == 0 ? 0 : (_page - 1) * PageSize + 1;
            var to = Math.Min(_page * PageSize, result.TotalCount);
            _summary.Text = result.TotalCount == 0
                ? "No residents found."
                : $"Showing {from}–{to} of {result.TotalCount:N0} residents  ·  Page {_page} of {_totalPages}";

            _prev.Enabled = _page > 1;
            _next.Enabled = _page < _totalPages;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load residents",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ConfigureColumns()
    {
        if (_grid.Columns.Count == 0) return;

        _grid.Columns[nameof(Row.Id)].Visible = false;
        _grid.Columns[nameof(Row.ResidentNumber)].HeaderText = "Resident No.";
        _grid.Columns[nameof(Row.Name)].HeaderText = "Name";
        _grid.Columns[nameof(Row.Age)].HeaderText = "Age";
        _grid.Columns[nameof(Row.Sex)].HeaderText = "Sex";
        _grid.Columns[nameof(Row.CivilStatus)].HeaderText = "Civil Status";
        _grid.Columns[nameof(Row.Household)].HeaderText = "Household";
        _grid.Columns[nameof(Row.Status)].HeaderText = "Status";

        _grid.Columns[nameof(Row.Name)].FillWeight = 190;
        _grid.Columns[nameof(Row.Age)].FillWeight = 50;
        _grid.Columns[nameof(Row.Sex)].FillWeight = 60;
    }

    /// <summary>Id of the resident on the selected row, or null when nothing is selected.</summary>
    private int? SelectedResidentId()
    {
        if (_grid.CurrentRow?.DataBoundItem is Row row) return row.Id;
        return null;
    }

    private void OnAdd(object? sender, EventArgs e)
    {
        using var dialog = new ResidentEditForm();
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    private void OnEdit(object? sender, EventArgs e)
    {
        if (!UserSession.Can(Permission.EditResident)) return;

        var id = SelectedResidentId();
        if (id is null)
        {
            MessageBox.Show(this, "Select a resident first.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new ResidentEditForm(id.Value);
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    private void OnDelete(object? sender, EventArgs e)
    {
        var id = SelectedResidentId();
        if (id is null)
        {
            MessageBox.Show(this, "Select a resident first.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = (Row)_grid.CurrentRow!.DataBoundItem;

        var confirm = MessageBox.Show(this,
            $"Remove {row.Name} from the active resident list?\n\n" +
            "The record is retained for historical reference and can be restored by an administrator.",
            "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        try
        {
            _residents.Delete(id.Value);
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not remove resident",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
