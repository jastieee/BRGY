using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Views;

public class HouseholdsView : UserControl
{
    private const int PageSize = 50;

    private readonly HouseholdService _households = new();

    private TextBox _search = null!;
    private DataGridView _grid = null!;
    private Label _summary = null!;
    private Button _prev = null!, _next = null!, _edit = null!, _delete = null!;

    private int _page = 1;
    private int _totalPages = 1;

    private class Row
    {
        public int Id { get; init; }
        public string HouseholdNumber { get; init; } = "";
        public string Address { get; init; } = "";
        public string Purok { get; init; } = "";
        public string Head { get; init; } = "";
        public int Members { get; init; }
    }

    public HouseholdsView()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        BuildUi();
        LoadData();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Theme.Background };

        var title = Theme.Heading("Households");
        title.Location = new Point(0, 0);

        var subtitle = Theme.Caption("Group residents into households and designate a head for each.");
        subtitle.Location = new Point(2, 32);

        _search = Theme.TextBoxControl(280);
        _search.Location = new Point(2, 60);
        _search.PlaceholderText = "Search by household number, address, or purok...";
        _search.TextChanged += (_, _) => { _page = 1; LoadData(); };

        var add = Theme.PrimaryButton("+ Add Household");
        add.Width = 150;
        add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        add.Click += OnAdd;
        add.Visible = UserSession.Can(Permission.CreateHousehold);

        _edit = Theme.SecondaryButton("Open");
        _edit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _edit.Click += OnEdit;

        _delete = Theme.DangerButton("Remove");
        _delete.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _delete.Click += OnDelete;
        _delete.Visible = UserSession.Can(Permission.DeleteHousehold);

        header.Controls.AddRange(new Control[] { title, subtitle, _search, add, _edit, _delete });

        void PositionButtons()
        {
            var right = header.ClientSize.Width;
            add.Location = new Point(right - add.Width, 58);
            _edit.Location = new Point(add.Left - _edit.Width - 8, 58);
            _delete.Location = new Point(_edit.Left - _delete.Width - 8, 58);
        }
        header.Resize += (_, _) => PositionButtons();
        header.HandleCreated += (_, _) => PositionButtons();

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
            var result = _households.Search(_search.Text, _page, PageSize);
            _totalPages = Math.Max(1, result.TotalPages);

            _grid.DataSource = result.Items.Select(h => new Row
            {
                Id = h.Id,
                HouseholdNumber = h.HouseholdNumber,
                Address = h.AddressLine,
                Purok = h.Purok,
                Head = h.HeadResident?.FullName ?? "— not set —",
                Members = h.ActiveMemberCount
            }).ToList();

            if (_grid.Columns.Count > 0)
            {
                _grid.Columns[nameof(Row.Id)].Visible = false;
                _grid.Columns[nameof(Row.HouseholdNumber)].HeaderText = "Household No.";
                _grid.Columns[nameof(Row.Address)].HeaderText = "Address";
                _grid.Columns[nameof(Row.Purok)].HeaderText = "Purok / Sitio";
                _grid.Columns[nameof(Row.Head)].HeaderText = "Head of Household";
                _grid.Columns[nameof(Row.Members)].HeaderText = "Members";
                _grid.Columns[nameof(Row.Address)].FillWeight = 180;
                _grid.Columns[nameof(Row.Members)].FillWeight = 70;
            }

            var from = result.TotalCount == 0 ? 0 : (_page - 1) * PageSize + 1;
            var to = Math.Min(_page * PageSize, result.TotalCount);
            _summary.Text = result.TotalCount == 0
                ? "No households found."
                : $"Showing {from}–{to} of {result.TotalCount:N0} households  ·  Page {_page} of {_totalPages}";

            _prev.Enabled = _page > 1;
            _next.Enabled = _page < _totalPages;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load households",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private int? SelectedId() =>
        _grid.CurrentRow?.DataBoundItem is Row row ? row.Id : null;

    private void OnAdd(object? sender, EventArgs e)
    {
        using var dialog = new HouseholdEditForm();
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    private void OnEdit(object? sender, EventArgs e)
    {
        var id = SelectedId();
        if (id is null)
        {
            MessageBox.Show(this, "Select a household first.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new HouseholdEditForm(id.Value);
        dialog.ShowDialog(this);
        LoadData();  // membership may have changed even when the dialog was cancelled
    }

    private void OnDelete(object? sender, EventArgs e)
    {
        var id = SelectedId();
        if (id is null)
        {
            MessageBox.Show(this, "Select a household first.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = (Row)_grid.CurrentRow!.DataBoundItem;

        var confirm = MessageBox.Show(this,
            $"Remove household {row.HouseholdNumber}?\n\n" +
            $"Its {row.Members} member(s) will remain residents of the barangay but will no " +
            "longer belong to any household.",
            "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        try
        {
            _households.Delete(id.Value);
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not remove household",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
