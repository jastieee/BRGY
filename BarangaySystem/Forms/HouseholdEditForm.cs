using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

public class HouseholdEditForm : Form
{
    private readonly HouseholdService _households = new();

    /// <summary>Null until the household exists in the database. Members cannot be added before then.</summary>
    private int? _householdId;

    private TextBox _address = null!, _purok = null!;
    private ComboBox _head = null!;
    private DataGridView _members = null!;
    private Label _heading = null!, _numberLabel = null!;
    private Button _save = null!, _addMember = null!, _removeMember = null!;
    private Panel _membersSection = null!;

    private record HeadOption(int Id, string Label)
    {
        public override string ToString() => Label;
    }

    private class MemberRow
    {
        public int Id { get; init; }
        public string ResidentNumber { get; init; } = "";
        public string Name { get; init; } = "";
        public int Age { get; init; }
        public string Relationship { get; init; } = "";
        public string Status { get; init; } = "";
    }

    public HouseholdEditForm(int? householdId = null)
    {
        _householdId = householdId;
        BuildUi();

        if (_householdId.HasValue) LoadHousehold();
        else ApplyNewHouseholdState();
    }

    private void BuildUi()
    {
        Text = _householdId.HasValue ? "Household" : "Add Household";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        ClientSize = new Size(760, 620);
        MinimumSize = new Size(700, 560);
        BackColor = Theme.Surface;

        _heading = Theme.Heading("Household");
        _heading.Location = new Point(24, 20);

        _numberLabel = Theme.Caption("");
        _numberLabel.Location = new Point(26, 52);

        Controls.Add(_heading);
        Controls.Add(_numberLabel);

        var y = 86;

        Controls.Add(new Label
        {
            Text = "HOUSEHOLD DETAILS",
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = Theme.Primary,
            AutoSize = true,
            Location = new Point(24, y)
        });
        y += 26;

        Controls.Add(Place(Theme.FieldLabel("House number and street *"), 24, y));
        _address = Theme.TextBoxControl(420);
        _address.Location = new Point(24, y + 22);
        Controls.Add(_address);

        Controls.Add(Place(Theme.FieldLabel("Purok / Sitio *"), 464, y));
        _purok = Theme.TextBoxControl(250);
        _purok.Location = new Point(464, y + 22);
        Controls.Add(_purok);
        y += 58;

        Controls.Add(Place(Theme.FieldLabel("Head of household"), 24, y));
        _head = Theme.ComboBoxControl(420);
        _head.Location = new Point(24, y + 22);
        Controls.Add(_head);

        var headHint = Theme.Caption("Only current members may be designated as head.");
        headHint.Location = new Point(464, y + 27);
        Controls.Add(headHint);
        y += 62;

        _save = Theme.PrimaryButton("Save");
        _save.Size = new Size(130, 36);
        _save.Location = new Point(24, y);
        _save.Click += OnSave;
        Controls.Add(_save);

        var canEdit = UserSession.Can(Permission.EditHousehold) ||
                      (!_householdId.HasValue && UserSession.Can(Permission.CreateHousehold));
        _save.Visible = canEdit;
        _address.ReadOnly = !canEdit;
        _purok.ReadOnly = !canEdit;
        _head.Enabled = canEdit;

        y += 52;

        // --- Members ------------------------------------------------------
        _membersSection = new Panel
        {
            Location = new Point(24, y),
            Size = new Size(ClientSize.Width - 48, ClientSize.Height - y - 70),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BackColor = Theme.Surface
        };

        var membersTitle = new Label
        {
            Text = "MEMBERS",
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = Theme.Primary,
            AutoSize = true,
            Location = new Point(0, 0)
        };

        _addMember = Theme.SecondaryButton("+ Add Member");
        _addMember.Size = new Size(130, 32);
        _addMember.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _addMember.Click += OnAddMember;
        _addMember.Visible = UserSession.Can(Permission.EditHousehold);

        _removeMember = Theme.SecondaryButton("Remove");
        _removeMember.Size = new Size(100, 32);
        _removeMember.ForeColor = Theme.Danger;
        _removeMember.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _removeMember.Click += OnRemoveMember;
        _removeMember.Visible = UserSession.Can(Permission.EditHousehold);

        _members = Theme.Grid();

        var gridHost = new Panel
        {
            Location = new Point(0, 40),
            Size = new Size(_membersSection.Width, _membersSection.Height - 40),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(1)
        };
        gridHost.Controls.Add(_members);

        _membersSection.Controls.AddRange(new Control[]
            { membersTitle, _addMember, _removeMember, gridHost });

        void PositionMemberButtons()
        {
            var right = _membersSection.ClientSize.Width;
            _addMember.Location = new Point(right - _addMember.Width, -4);
            _removeMember.Location = new Point(_addMember.Left - _removeMember.Width - 8, -4);
        }
        _membersSection.Resize += (_, _) => PositionMemberButtons();
        _membersSection.HandleCreated += (_, _) => PositionMemberButtons();

        Controls.Add(_membersSection);

        var close = Theme.SecondaryButton("Close");
        close.Size = new Size(100, 34);
        close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        close.Location = new Point(ClientSize.Width - 124, ClientSize.Height - 48);
        close.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(close);
    }

    private static T Place<T>(T control, int x, int y) where T : Control
    {
        control.Location = new Point(x, y);
        return control;
    }

    /// <summary>A household must exist before residents can be attached to it.</summary>
    private void ApplyNewHouseholdState()
    {
        _heading.Text = "New Household";
        _numberLabel.Text = "The household number is assigned automatically when you save.";
        _membersSection.Enabled = false;
        _head.Enabled = false;
    }

    private void LoadHousehold()
    {
        var household = _households.GetById(_householdId!.Value);
        if (household is null)
        {
            MessageBox.Show(this, "This household no longer exists.", "Not found",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        _heading.Text = $"Household {household.HouseholdNumber}";
        _numberLabel.Text = $"Created {household.CreatedAt.ToLocalTime():MMMM d, yyyy}";
        _address.Text = household.AddressLine;
        _purok.Text = household.Purok;

        _membersSection.Enabled = true;

        var activeMembers = household.Members
            .Where(m => !m.IsDeleted)
            .OrderBy(m => m.RelationshipToHead == HouseholdRelationship.Head ? 0 : 1)
            .ThenBy(m => m.LastName)
            .ToList();

        // Head choices are restricted to members, so the head is always a resident here.
        _head.Items.Clear();
        _head.Items.Add(new HeadOption(0, "(no head assigned)"));
        foreach (var member in activeMembers)
            _head.Items.Add(new HeadOption(member.Id, member.FullName));

        _head.SelectedIndex = 0;
        foreach (HeadOption option in _head.Items)
        {
            if (option.Id == (household.HeadResidentId ?? 0))
            {
                _head.SelectedItem = option;
                break;
            }
        }

        _members.DataSource = activeMembers.Select(m => new MemberRow
        {
            Id = m.Id,
            ResidentNumber = m.ResidentNumber,
            Name = m.FullName,
            Age = m.Age,
            Relationship = m.Id == household.HeadResidentId
                ? "Head"
                : m.RelationshipToHead?.ToString() ?? "—",
            Status = m.ResidencyStatus.ToString()
        }).ToList();

        if (_members.Columns.Count > 0)
        {
            _members.Columns[nameof(MemberRow.Id)].Visible = false;
            _members.Columns[nameof(MemberRow.ResidentNumber)].HeaderText = "Resident No.";
            _members.Columns[nameof(MemberRow.Name)].HeaderText = "Name";
            _members.Columns[nameof(MemberRow.Age)].HeaderText = "Age";
            _members.Columns[nameof(MemberRow.Relationship)].HeaderText = "Relationship";
            _members.Columns[nameof(MemberRow.Status)].HeaderText = "Status";
            _members.Columns[nameof(MemberRow.Name)].FillWeight = 170;
            _members.Columns[nameof(MemberRow.Age)].FillWeight = 50;
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var selectedHead = _head.SelectedItem as HeadOption;

        var household = new Household
        {
            Id = _householdId ?? 0,
            AddressLine = _address.Text.Trim(),
            Purok = _purok.Text.Trim(),
            HeadResidentId = selectedHead is null || selectedHead.Id == 0 ? null : selectedHead.Id
        };

        try
        {
            if (_householdId.HasValue)
            {
                _households.Update(household);
                MessageBox.Show(this, "Household saved.", "Saved",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadHousehold();
            }
            else
            {
                var created = _households.Create(household);

                // Switch the dialog into edit mode so the user can immediately add
                // members, rather than closing and reopening the record.
                _householdId = created.Id;
                Text = "Household";
                _membersSection.Enabled = true;
                _head.Enabled = UserSession.Can(Permission.EditHousehold);
                LoadHousehold();

                MessageBox.Show(this,
                    $"Household {created.HouseholdNumber} created. You can now add members.",
                    "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not save household",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnAddMember(object? sender, EventArgs e)
    {
        if (_householdId is null) return;

        using var dialog = new AddMemberForm(_householdId.Value);
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadHousehold();
    }

    private void OnRemoveMember(object? sender, EventArgs e)
    {
        if (_householdId is null) return;

        if (_members.CurrentRow?.DataBoundItem is not MemberRow row)
        {
            MessageBox.Show(this, "Select a member first.", "No selection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Remove {row.Name} from this household?\n\n" +
            "They will remain a resident of the barangay.",
            "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        try
        {
            _households.RemoveMember(_householdId.Value, row.Id);
            LoadHousehold();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not remove member",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
