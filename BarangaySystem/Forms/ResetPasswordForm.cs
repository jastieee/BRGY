using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

/// <summary>
/// Administrative password reset. The administrator types a temporary password and
/// hands it to the user, who is then forced to change it at next sign-in.
/// </summary>
public class ResetPasswordForm : Form
{
    private readonly UserService _users = new();
    private readonly int _userId;
    private readonly string _username;

    private TextBox _password = null!, _confirm = null!;

    public ResetPasswordForm(int userId, string username)
    {
        _userId = userId;
        _username = username;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Reset Password";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 300);
        BackColor = Theme.Surface;

        var heading = Theme.Heading("Reset Password");
        heading.Location = new Point(24, 20);

        var subtitle = Theme.Caption($"Set a temporary password for '{_username}'.");
        subtitle.Location = new Point(26, 52);

        var passLabel = Theme.FieldLabel("Temporary password *");
        passLabel.Location = new Point(24, 84);
        _password = Theme.TextBoxControl(380, isPassword: true);
        _password.Location = new Point(24, 106);

        var confirmLabel = Theme.FieldLabel("Confirm password *");
        confirmLabel.Location = new Point(24, 142);
        _confirm = Theme.TextBoxControl(380, isPassword: true);
        _confirm.Location = new Point(24, 164);

        var show = new CheckBox
        {
            Text = "Show password",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(24, 196)
        };
        show.CheckedChanged += (_, _) =>
        {
            _password.UseSystemPasswordChar = !show.Checked;
            _confirm.UseSystemPasswordChar = !show.Checked;
        };

        var hint = Theme.Caption("The user must change this password the next time they sign in.");
        hint.MaximumSize = new Size(380, 0);
        hint.Location = new Point(26, 220);

        var save = Theme.PrimaryButton("Reset Password");
        save.Size = new Size(150, 36);
        save.Location = new Point(254, 250);
        save.Click += OnSave;

        var cancel = Theme.SecondaryButton("Cancel");
        cancel.Size = new Size(100, 36);
        cancel.Location = new Point(144, 250);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[]
            { heading, subtitle, passLabel, _password, confirmLabel, _confirm, show, hint, save, cancel });

        ClientSize = new Size(430, 302);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        if (_password.Text != _confirm.Text)
        {
            MessageBox.Show(this, "The passwords do not match.", "Check the password",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _users.ResetPassword(_userId, _password.Text);

            MessageBox.Show(this,
                $"The password for '{_username}' has been reset.\n\n" +
                "Give them the temporary password. They will be asked to change it when they sign in.",
                "Password Reset", MessageBoxButtons.OK, MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not reset password",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
