using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

public class ChangePasswordForm : Form
{
    private readonly AuthService _auth = new();
    private readonly int _userId;
    private readonly bool _forced;

    private TextBox _current = null!;
    private TextBox _new = null!;
    private TextBox _confirm = null!;
    private Label _error = null!;

    /// <param name="forced">
    /// When true the dialog cannot be dismissed without setting a new password —
    /// used after a seeded or administrator-reset password.
    /// </param>
    public ChangePasswordForm(int userId, bool forced = false)
    {
        _userId = userId;
        _forced = forced;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Change Password";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, _forced ? 340 : 320);
        BackColor = Theme.Surface;

        // Deny the close button when the change is mandatory.
        ControlBox = !_forced;

        var y = 20;

        if (_forced)
        {
            var notice = new Label
            {
                Text = "Your password must be changed before you can continue.",
                Font = Theme.FontBody,
                ForeColor = Theme.Warning,
                AutoSize = false,
                Size = new Size(370, 36),
                Location = new Point(25, y)
            };
            Controls.Add(notice);
            y += 44;
        }

        var currentLabel = Theme.FieldLabel("Current password");
        currentLabel.Location = new Point(25, y);
        _current = Theme.TextBoxControl(370, isPassword: true);
        _current.Location = new Point(25, y + 23);
        y += 62;

        var newLabel = Theme.FieldLabel("New password");
        newLabel.Location = new Point(25, y);
        _new = Theme.TextBoxControl(370, isPassword: true);
        _new.Location = new Point(25, y + 23);
        y += 62;

        var confirmLabel = Theme.FieldLabel("Confirm new password");
        confirmLabel.Location = new Point(25, y);
        _confirm = Theme.TextBoxControl(370, isPassword: true);
        _confirm.Location = new Point(25, y + 23);
        y += 56;

        var hint = Theme.Caption("At least 8 characters, with an uppercase letter, a lowercase letter, and a number.");
        hint.MaximumSize = new Size(370, 0);
        hint.Location = new Point(25, y);
        y += 34;

        _error = new Label
        {
            ForeColor = Theme.Danger,
            Font = Theme.FontSmall,
            AutoSize = false,
            Size = new Size(370, 32),
            Location = new Point(25, y),
            Visible = false
        };
        y += 36;

        var save = Theme.PrimaryButton("Change Password");
        save.Size = new Size(150, 36);
        save.Location = new Point(245, y);
        save.Click += OnSave;

        var cancel = Theme.SecondaryButton("Cancel");
        cancel.Size = new Size(100, 36);
        cancel.Location = new Point(135, y);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        cancel.Visible = !_forced;

        Controls.AddRange(new Control[]
        {
            currentLabel, _current, newLabel, _new,
            confirmLabel, _confirm, hint, _error, save, cancel
        });

        ClientSize = new Size(420, y + 56);
        AcceptButton = save;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        _error.Visible = false;

        if (_new.Text != _confirm.Text)
        {
            ShowError("The new passwords do not match.");
            return;
        }

        var (success, message) = _auth.ChangeOwnPassword(_userId, _current.Text, _new.Text);

        if (!success)
        {
            ShowError(message);
            return;
        }

        MessageBox.Show(this, message, "Password Changed",
            MessageBoxButtons.OK, MessageBoxIcon.Information);

        DialogResult = DialogResult.OK;
        Close();
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.Visible = true;
    }
}
