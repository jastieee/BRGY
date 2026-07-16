using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

public class ResidentEditForm : Form
{
    private readonly ResidentService _residents = new();
    private readonly HouseholdService _households = new();
    private readonly int? _residentId;

    private TextBox _firstName = null!, _middleName = null!, _lastName = null!, _suffix = null!;
    private TextBox _birthPlace = null!, _nationality = null!, _religion = null!, _occupation = null!;
    private TextBox _contact = null!, _email = null!;
    private DateTimePicker _birthDate = null!, _residencySince = null!;
    private ComboBox _sex = null!, _civilStatus = null!, _status = null!, _household = null!, _relationship = null!;
    private CheckBox _isVoter = null!, _isPwd = null!, _isSoloParent = null!, _is4Ps = null!;
    private Label _ageDisplay = null!;

    /// <summary>Wraps a household so the combo box shows a label but yields an Id.</summary>
    private record HouseholdOption(int Id, string Label)
    {
        public override string ToString() => Label;
    }

    public ResidentEditForm(int? residentId = null)
    {
        _residentId = residentId;
        BuildUi();
        LoadHouseholds();

        if (_residentId.HasValue) LoadResident(_residentId.Value);
        else _birthDate.Value = DateTime.Today.AddYears(-25);

        UpdateAgeDisplay();
    }

    private void BuildUi()
    {
        Text = _residentId.HasValue ? "Edit Resident" : "Add Resident";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(820, 620);
        BackColor = Theme.Surface;

        const int col1 = 30;
        const int col2 = 430;

        var heading = Theme.Heading(_residentId.HasValue ? "Edit Resident" : "New Resident");
        heading.Location = new Point(col1, 20);
        Controls.Add(heading);

        var sub = Theme.Caption("Fields marked with an asterisk are required.");
        sub.Location = new Point(col1 + 2, 52);
        Controls.Add(sub);

        // --- Column 1: identity -----------------------------------------
        var y = 90;
        Controls.Add(SectionLabel("PERSONAL INFORMATION", col1, y));
        y += 26;

        (_firstName, y) = AddTextField("First name *", col1, y, 340);
        (_middleName, y) = AddTextField("Middle name", col1, y, 340);
        (_lastName, y) = AddTextField("Last name *", col1, y, 340);
        (_suffix, y) = AddTextField("Suffix (Jr., Sr., III)", col1, y, 340);

        Controls.Add(Positioned(Theme.FieldLabel("Date of birth *"), col1, y));
        _birthDate = Theme.DatePickerControl(200);
        _birthDate.Location = new Point(col1, y + 22);
        _birthDate.MaxDate = DateTime.Today;
        _birthDate.ValueChanged += (_, _) => UpdateAgeDisplay();
        Controls.Add(_birthDate);

        _ageDisplay = new Label
        {
            Font = new Font("Segoe UI Semibold", 9.5F),
            ForeColor = Theme.Primary,
            AutoSize = true,
            Location = new Point(col1 + 212, y + 26)
        };
        Controls.Add(_ageDisplay);
        y += 58;

        (_birthPlace, y) = AddTextField("Place of birth", col1, y, 340);

        Controls.Add(Positioned(Theme.FieldLabel("Sex *"), col1, y));
        _sex = Theme.ComboBoxControl(160);
        _sex.Location = new Point(col1, y + 22);
        foreach (var value in Enum.GetValues<Sex>()) _sex.Items.Add(value);
        _sex.SelectedIndex = 0;
        Controls.Add(_sex);

        Controls.Add(Positioned(Theme.FieldLabel("Civil status *"), col1 + 180, y));
        _civilStatus = Theme.ComboBoxControl(160);
        _civilStatus.Location = new Point(col1 + 180, y + 22);
        foreach (var value in Enum.GetValues<CivilStatus>()) _civilStatus.Items.Add(value);
        _civilStatus.SelectedIndex = 0;
        Controls.Add(_civilStatus);
        y += 58;

        // --- Column 2: contact, residency --------------------------------
        var y2 = 90;
        Controls.Add(SectionLabel("CONTACT & BACKGROUND", col2, y2));
        y2 += 26;

        (_nationality, y2) = AddTextField("Nationality", col2, y2, 340);
        _nationality.Text = "Filipino";
        (_religion, y2) = AddTextField("Religion", col2, y2, 340);
        (_occupation, y2) = AddTextField("Occupation", col2, y2, 340);
        (_contact, y2) = AddTextField("Contact number", col2, y2, 340);
        (_email, y2) = AddTextField("Email address", col2, y2, 340);

        y2 += 8;
        Controls.Add(SectionLabel("RESIDENCY", col2, y2));
        y2 += 26;

        Controls.Add(Positioned(Theme.FieldLabel("Household"), col2, y2));
        _household = Theme.ComboBoxControl(340);
        _household.Location = new Point(col2, y2 + 22);
        Controls.Add(_household);
        y2 += 58;

        Controls.Add(Positioned(Theme.FieldLabel("Relationship to head"), col2, y2));
        _relationship = Theme.ComboBoxControl(160);
        _relationship.Location = new Point(col2, y2 + 22);
        _relationship.Items.Add("(none)");
        foreach (var value in Enum.GetValues<HouseholdRelationship>()) _relationship.Items.Add(value);
        _relationship.SelectedIndex = 0;
        Controls.Add(_relationship);

        Controls.Add(Positioned(Theme.FieldLabel("Residency status *"), col2 + 180, y2));
        _status = Theme.ComboBoxControl(160);
        _status.Location = new Point(col2 + 180, y2 + 22);
        foreach (var value in Enum.GetValues<ResidencyStatus>()) _status.Items.Add(value);
        _status.SelectedIndex = 0;
        Controls.Add(_status);
        y2 += 58;

        Controls.Add(Positioned(Theme.FieldLabel("Resident since"), col2, y2));
        _residencySince = Theme.DatePickerControl(200);
        _residencySince.Location = new Point(col2, y2 + 22);
        _residencySince.ShowCheckBox = true;   // unchecked => unknown
        _residencySince.Checked = false;
        Controls.Add(_residencySince);
        y2 += 58;

        // --- Sectoral flags ---------------------------------------------
        var flagsTop = Math.Max(y, y2) + 6;
        Controls.Add(SectionLabel("SECTORAL CLASSIFICATION", col1, flagsTop));
        flagsTop += 26;

        _isVoter = MakeCheckBox("Registered voter", col1, flagsTop);
        _isPwd = MakeCheckBox("Person with disability", col1 + 190, flagsTop);
        _isSoloParent = MakeCheckBox("Solo parent", col1 + 400, flagsTop);
        _is4Ps = MakeCheckBox("4Ps beneficiary", col1 + 560, flagsTop);
        Controls.AddRange(new Control[] { _isVoter, _isPwd, _isSoloParent, _is4Ps });

        // --- Actions ------------------------------------------------------
        var buttonTop = flagsTop + 46;

        var save = Theme.PrimaryButton(_residentId.HasValue ? "Save Changes" : "Add Resident");
        save.Size = new Size(150, 38);
        save.Location = new Point(ClientSize.Width - 180, buttonTop);
        save.Click += OnSave;

        var cancel = Theme.SecondaryButton("Cancel");
        cancel.Size = new Size(100, 38);
        cancel.Location = new Point(save.Left - 110, buttonTop);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.Add(save);
        Controls.Add(cancel);

        ClientSize = new Size(820, buttonTop + 60);
        AcceptButton = save;
        CancelButton = cancel;
    }

    // --- Small layout helpers -------------------------------------------

    private static Label SectionLabel(string text, int x, int y) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 8F, FontStyle.Bold),
        ForeColor = Theme.Primary,
        AutoSize = true,
        Location = new Point(x, y)
    };

    private static T Positioned<T>(T control, int x, int y) where T : Control
    {
        control.Location = new Point(x, y);
        return control;
    }

    private (TextBox, int) AddTextField(string label, int x, int y, int width)
    {
        Controls.Add(Positioned(Theme.FieldLabel(label), x, y));
        var textBox = Theme.TextBoxControl(width);
        textBox.Location = new Point(x, y + 22);
        Controls.Add(textBox);
        return (textBox, y + 56);
    }

    private static CheckBox MakeCheckBox(string text, int x, int y) => new()
    {
        Text = text,
        Font = Theme.FontBody,
        AutoSize = true,
        Location = new Point(x, y)
    };

    private void UpdateAgeDisplay()
    {
        var probe = new Resident { BirthDate = _birthDate.Value };
        _ageDisplay.Text = $"Age: {probe.Age}";
    }

    // --- Data -------------------------------------------------------------

    private void LoadHouseholds()
    {
        _household.Items.Add(new HouseholdOption(0, "(no household)"));

        try
        {
            foreach (var (id, label) in _households.GetPickList())
                _household.Items.Add(new HouseholdOption(id, label));
        }
        catch (UnauthorizedAccessException)
        {
            // A role that may edit residents but not view households simply gets
            // no household choices rather than a hard failure.
        }

        _household.SelectedIndex = 0;
    }

    private void LoadResident(int id)
    {
        var resident = _residents.GetById(id);
        if (resident is null)
        {
            MessageBox.Show(this, "This resident no longer exists.", "Not found",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        _firstName.Text = resident.FirstName;
        _middleName.Text = resident.MiddleName ?? "";
        _lastName.Text = resident.LastName;
        _suffix.Text = resident.Suffix ?? "";
        _birthDate.Value = resident.BirthDate == default ? DateTime.Today : resident.BirthDate;
        _birthPlace.Text = resident.BirthPlace ?? "";
        _sex.SelectedItem = resident.Sex;
        _civilStatus.SelectedItem = resident.CivilStatus;
        _nationality.Text = resident.Nationality ?? "";
        _religion.Text = resident.Religion ?? "";
        _occupation.Text = resident.Occupation ?? "";
        _contact.Text = resident.ContactNumber ?? "";
        _email.Text = resident.Email ?? "";
        _status.SelectedItem = resident.ResidencyStatus;

        if (resident.ResidencySince.HasValue)
        {
            _residencySince.Checked = true;
            _residencySince.Value = resident.ResidencySince.Value;
        }

        _relationship.SelectedItem = resident.RelationshipToHead is null
            ? "(none)"
            : resident.RelationshipToHead;

        foreach (HouseholdOption option in _household.Items)
        {
            if (option.Id == (resident.HouseholdId ?? 0))
            {
                _household.SelectedItem = option;
                break;
            }
        }

        _isVoter.Checked = resident.IsRegisteredVoter;
        _isPwd.Checked = resident.IsPwd;
        _isSoloParent.Checked = resident.IsSoloParent;
        _is4Ps.Checked = resident.Is4PsBeneficiary;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var selectedHousehold = (HouseholdOption?)_household.SelectedItem;

        var resident = new Resident
        {
            Id = _residentId ?? 0,
            FirstName = _firstName.Text.Trim(),
            MiddleName = NullIfBlank(_middleName.Text),
            LastName = _lastName.Text.Trim(),
            Suffix = NullIfBlank(_suffix.Text),
            BirthDate = _birthDate.Value.Date,
            BirthPlace = NullIfBlank(_birthPlace.Text),
            Sex = (Sex)_sex.SelectedItem!,
            CivilStatus = (CivilStatus)_civilStatus.SelectedItem!,
            Nationality = NullIfBlank(_nationality.Text),
            Religion = NullIfBlank(_religion.Text),
            Occupation = NullIfBlank(_occupation.Text),
            ContactNumber = NullIfBlank(_contact.Text),
            Email = NullIfBlank(_email.Text),
            HouseholdId = selectedHousehold is null || selectedHousehold.Id == 0
                ? null
                : selectedHousehold.Id,
            RelationshipToHead = _relationship.SelectedItem is HouseholdRelationship rel ? rel : null,
            ResidencyStatus = (ResidencyStatus)_status.SelectedItem!,
            ResidencySince = _residencySince.Checked ? _residencySince.Value.Date : null,
            IsRegisteredVoter = _isVoter.Checked,
            IsPwd = _isPwd.Checked,
            IsSoloParent = _isSoloParent.Checked,
            Is4PsBeneficiary = _is4Ps.Checked
        };

        try
        {
            if (_residentId.HasValue) _residents.Update(resident);
            else _residents.Create(resident);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not save resident",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string? NullIfBlank(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
