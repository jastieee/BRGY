using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

/// <summary>
/// Attaches an existing, unassigned resident to a household. Residents who already
/// belong elsewhere are not offered, so a person can never appear in two households.
/// </summary>
public class AddMemberForm : Form
{
    private readonly ResidentService _residents = new();
    private readonly HouseholdService _households = new();
    private readonly int _householdId;

    private TextBox _filter = null!;
    private ListBox _list = null!;
    private ComboBox _relationship = null!;

    private List<Resident> _available = new();

    private record Option(int Id, string Label)
    {
        public override string ToString() => Label;
    }

    public AddMemberForm(int householdId)
    {
        _householdId = householdId;
        BuildUi();
        LoadResidents();
    }

    private void BuildUi()
    {
        Text = "Add Member";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 480);
        BackColor = Theme.Surface;

        var heading = Theme.Heading("Add Member");
        heading.Location = new Point(24, 20);

        var subtitle = Theme.Caption("Only residents not yet assigned to a household are listed.");
        subtitle.Location = new Point(26, 52);

        _filter = Theme.TextBoxControl(410);
        _filter.Location = new Point(24, 84);
        _filter.PlaceholderText = "Search residents...";
        _filter.TextChanged += (_, _) => ApplyFilter();

        _list = new ListBox
        {
            Location = new Point(24, 120),
            Size = new Size(410, 230),
            Font = Theme.FontBody,
            BorderStyle = BorderStyle.FixedSingle
        };

        var relLabel = Theme.FieldLabel("Relationship to head *");
        relLabel.Location = new Point(24, 362);

        _relationship = Theme.ComboBoxControl(410);
        _relationship.Location = new Point(24, 384);
        foreach (var value in Enum.GetValues<HouseholdRelationship>())
            _relationship.Items.Add(value);
        _relationship.SelectedItem = HouseholdRelationship.Child;

        var add = Theme.PrimaryButton("Add to Household");
        add.Size = new Size(160, 36);
        add.Location = new Point(274, 424);
        add.Click += OnAdd;

        var cancel = Theme.SecondaryButton("Cancel");
        cancel.Size = new Size(100, 36);
        cancel.Location = new Point(164, 424);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[]
            { heading, subtitle, _filter, _list, relLabel, _relationship, add, cancel });

        AcceptButton = add;
        CancelButton = cancel;
    }

    private void LoadResidents()
    {
        try
        {
            _available = _residents.GetUnassigned();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load residents",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyFilter()
    {
        var term = _filter.Text.Trim();

        var matches = string.IsNullOrEmpty(term)
            ? _available
            : _available.Where(r =>
                r.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ResidentNumber.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();

        _list.Items.Clear();
        foreach (var resident in matches)
            _list.Items.Add(new Option(resident.Id, $"{resident.ListingName}  ·  {resident.ResidentNumber}"));

        if (_list.Items.Count > 0) _list.SelectedIndex = 0;
    }

    private void OnAdd(object? sender, EventArgs e)
    {
        if (_list.SelectedItem is not Option option)
        {
            MessageBox.Show(this, "Select a resident to add.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            _households.AddMember(_householdId, option.Id, (HouseholdRelationship)_relationship.SelectedItem!);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not add member",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
