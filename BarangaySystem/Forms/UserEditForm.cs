using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

public class UserEditForm : Form
{
    private readonly UserService _users = new();
    private readonly int? _userId;

    private TextBox _username = null!, _fullName = null!, _email = null!, _contact = null!;
    private TextBox _password = null!, _confirmPassword = null!;
    private ComboBox _role = null!;
    private Label _roleDescription = null!;

    /// <summary>Wraps a role so the combo box shows its formal title.</summary>
    private record RoleOption(UserRole Role)
    {
        public override string ToString() => RolePermissions.DisplayName(Role);
    }

    public UserEditForm(int? userId = null)
    {
        _userId = userId;
        BuildUi();
        if (_userId.HasValue) LoadUser(_userId.Value);
        UpdateRoleDescription();
    }

    private bool IsNew => !_userId.HasValue;

    private void BuildUi()
    {
        Text = IsNew ? "Add User" : "Edit User";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Theme.Surface;

        var heading = Theme.Heading(IsNew ? "New User Account" : "Edit User Account");
        heading.Location = new Point(24, 20);
        Controls.Add(heading);

        var y = 66;

        Controls.Add(Place(Theme.FieldLabel("Username *"), 24, y));
        _username = Theme.TextBoxControl(400);
        _username.Location = new Point(24, y + 22);
        // The username is the identity every audit entry is written against;
        // renaming it would orphan history, so it is fixed once created.
        _username.ReadOnly = !IsNew;
        _username.BackColor = IsNew ? Color.White : Theme.Background;
        Controls.Add(_username);
        y += 56;

        if (!IsNew)
        {
            var note = Theme.Caption("The username cannot be changed after the account is created.");
            note.Location = new Point(26, y - 8);
            Controls.Add(note);
            y += 14;
        }

        Controls.Add(Place(Theme.FieldLabel("Full name *"), 24, y));
        _fullName = Theme.TextBoxControl(400);
        _fullName.Location = new Point(24, y + 22);
        Controls.Add(_fullName);
        y += 56;

        Controls.Add(Place(Theme.FieldLabel("Email address"), 24, y));
        _email = Theme.TextBoxControl(400);
        _email.Location = new Point(24, y + 22);
        Controls.Add(_email);
        y += 56;

        Controls.Add(Place(Theme.FieldLabel("Contact number"), 24, y));
        _contact = Theme.TextBoxControl(400);
        _contact.Location = new Point(24, y + 22);
        Controls.Add(_contact);
        y += 56;

        Controls.Add(Place(Theme.FieldLabel("Role *"), 24, y));
        _role = Theme.ComboBoxControl(400);
        _role.Location = new Point(24, y + 22);
        foreach (var role in Enum.GetValues<UserRole>()) _role.Items.Add(new RoleOption(role));
        _role.SelectedIndex = 0;
        _role.SelectedIndexChanged += (_, _) => UpdateRoleDescription();
        Controls.Add(_role);
        y += 52;

        _roleDescription = new Label
        {
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            AutoSize = false,
            Size = new Size(400, 50),
            Location = new Point(24, y)
        };
        Controls.Add(_roleDescription);
        y += 58;

        if (IsNew)
        {
            Controls.Add(Place(Theme.FieldLabel("Temporary password *"), 24, y));
            _password = Theme.TextBoxControl(400, isPassword: true);
            _password.Location = new Point(24, y + 22);
            Controls.Add(_password);
            y += 56;

            Controls.Add(Place(Theme.FieldLabel("Confirm password *"), 24, y));
            _confirmPassword = Theme.TextBoxControl(400, isPassword: true);
            _confirmPassword.Location = new Point(24, y + 22);
            Controls.Add(_confirmPassword);
            y += 52;

            var hint = Theme.Caption(
                "The user will be required to change this password when they first sign in.");
            hint.MaximumSize = new Size(400, 0);
            hint.Location = new Point(26, y);
            Controls.Add(hint);
            y += 34;
        }
        else
        {
            // Keep the fields non-null; they are never shown in edit mode.
            _password = new TextBox();
            _confirmPassword = new TextBox();
        }

        var save = Theme.PrimaryButton(IsNew ? "Create User" : "Save Changes");
        save.Size = new Size(140, 38);
        save.Location = new Point(284, y);
        save.Click += OnSave;

        var cancel = Theme.SecondaryButton("Cancel");
        cancel.Size = new Size(100, 38);
        cancel.Location = new Point(174, y);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.Add(save);
        Controls.Add(cancel);

        ClientSize = new Size(450, y + 58);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private static T Place<T>(T control, int x, int y) where T : Control
    {
        control.Location = new Point(x, y);
        return control;
    }

    /// <summary>Spells out what the selected role can do, so privileges are granted knowingly.</summary>
    private void UpdateRoleDescription()
    {
        if (_role.SelectedItem is not RoleOption option) return;

        var permissions = RolePermissions.PermissionsFor(option.Role);

        var summary = option.Role switch
        {
            UserRole.Admin => "Full access, including user management and system settings.",
            UserRole.Captain => "Oversight of all records, settings, and audit logs. Cannot manage accounts.",
            UserRole.Secretary => "Full management of resident and household records.",
            UserRole.Treasurer => "Read-only access to residents and households.",
            UserRole.Kagawad => "Read-only access to residents, households, and the dashboard.",
            UserRole.HealthWorker => "May view records and update resident details.",
            _ => ""
        };

        _roleDescription.Text = $"{summary}  ({permissions.Count} permissions)";
    }

    private void LoadUser(int id)
    {
        var user = _users.GetById(id);
        if (user is null)
        {
            MessageBox.Show(this, "This user no longer exists.", "Not found",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        _username.Text = user.Username;
        _fullName.Text = user.FullName;
        _email.Text = user.Email ?? "";
        _contact.Text = user.ContactNumber ?? "";

        foreach (RoleOption option in _role.Items)
        {
            if (option.Role == user.Role)
            {
                _role.SelectedItem = option;
                break;
            }
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var role = ((RoleOption)_role.SelectedItem!).Role;

        var user = new User
        {
            Id = _userId ?? 0,
            Username = _username.Text.Trim(),
            FullName = _fullName.Text.Trim(),
            Email = NullIfBlank(_email.Text),
            ContactNumber = NullIfBlank(_contact.Text),
            Role = role
        };

        try
        {
            if (IsNew)
            {
                if (_password.Text != _confirmPassword.Text)
                {
                    MessageBox.Show(this, "The passwords do not match.", "Check the password",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _users.Create(user, _password.Text);
            }
            else
            {
                _users.Update(user);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not save user",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string? NullIfBlank(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
