using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Forms;

public class LoginForm : Form
{
    private readonly AuthService _auth = new();
    private readonly SettingsService _settings = new();

    private TextBox _username = null!;
    private TextBox _password = null!;
    private Button _loginButton = null!;
    private Label _error = null!;
    private CheckBox _showPassword = null!;

    public LoginForm()
    {
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Sign In — Barangay Information System";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(760, 460);
        BackColor = Theme.Surface;

        // --- Left branding panel ---------------------------------------
        var banner = new Panel
        {
            Dock = DockStyle.Left,
            Width = 300,
            BackColor = Theme.Sidebar
        };

        var settings = _settings.Get();
        var barangayName = string.IsNullOrWhiteSpace(settings.BarangayName)
            ? "Barangay"
            : settings.BarangayName;

        var bannerTitle = new Label
        {
            Text = barangayName,
            Font = new Font("Segoe UI Semibold", 20F),
            ForeColor = Color.White,
            AutoSize = false,
            Size = new Size(240, 70),
            Location = new Point(30, 150)
        };

        var bannerSubtitle = new Label
        {
            Text = "Information System",
            Font = new Font("Segoe UI", 11F),
            ForeColor = Color.FromArgb(160, 174, 192),
            AutoSize = false,
            Size = new Size(240, 30),
            Location = new Point(30, 220)
        };

        var bannerFooter = new Label
        {
            Text = string.IsNullOrWhiteSpace(settings.FullAddress)
                ? "Not yet configured"
                : settings.FullAddress,
            Font = Theme.FontSmall,
            ForeColor = Color.FromArgb(120, 134, 152),
            AutoSize = false,
            Size = new Size(240, 40),
            Location = new Point(30, 380)
        };

        banner.Controls.AddRange(new Control[] { bannerTitle, bannerSubtitle, bannerFooter });

        // --- Right form panel ------------------------------------------
        var title = Theme.Heading("Sign in to your account");
        title.Location = new Point(340, 90);

        var subtitle = Theme.Caption("Enter the credentials issued to you by the administrator.");
        subtitle.Location = new Point(340, 122);

        var userLabel = Theme.FieldLabel("Username");
        userLabel.Location = new Point(340, 165);

        _username = Theme.TextBoxControl(360);
        _username.Location = new Point(340, 188);

        var passLabel = Theme.FieldLabel("Password");
        passLabel.Location = new Point(340, 225);

        _password = Theme.TextBoxControl(360, isPassword: true);
        _password.Location = new Point(340, 248);

        _showPassword = new CheckBox
        {
            Text = "Show password",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(340, 280)
        };
        _showPassword.CheckedChanged += (_, _) =>
            _password.UseSystemPasswordChar = !_showPassword.Checked;

        _error = new Label
        {
            ForeColor = Theme.Danger,
            Font = Theme.FontSmall,
            AutoSize = false,
            Size = new Size(360, 40),
            Location = new Point(340, 306),
            Visible = false
        };

        _loginButton = Theme.PrimaryButton("Sign In");
        _loginButton.Size = new Size(360, 40);
        _loginButton.Location = new Point(340, 352);
        _loginButton.Click += OnLoginClicked;

        Controls.AddRange(new Control[]
        {
            banner, title, subtitle, userLabel, _username,
            passLabel, _password, _showPassword, _error, _loginButton
        });

        AcceptButton = _loginButton;
        ActiveControl = _username;
    }

    private void OnLoginClicked(object? sender, EventArgs e)
    {
        _error.Visible = false;
        _loginButton.Enabled = false;
        _loginButton.Text = "Signing in...";
        Application.DoEvents();

        try
        {
            // BCrypt verification is intentionally slow (~100ms), so this runs
            // synchronously but is fast enough not to warrant a background thread.
            var result = _auth.Login(_username.Text, _password.Text);

            if (!result.Succeeded)
            {
                ShowError(result.Message);
                _password.Clear();
                _password.Focus();
                return;
            }

            var user = result.User!;
            UserSession.SignIn(user);

            // A user whose password was seeded or reset by an administrator cannot
            // reach the application until they choose their own password.
            if (user.MustChangePassword)
            {
                using var change = new ChangePasswordForm(user.Id, forced: true);
                if (change.ShowDialog(this) != DialogResult.OK)
                {
                    UserSession.SignOut();
                    ShowError("You must change your password before continuing.");
                    _password.Clear();
                    return;
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ShowError($"Could not sign in: {ex.Message}");
        }
        finally
        {
            _loginButton.Enabled = true;
            _loginButton.Text = "Sign In";
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.Visible = true;
    }
}
