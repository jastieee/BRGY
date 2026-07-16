using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Views;

public class SettingsView : UserControl
{
    private readonly SettingsService _settings = new();

    private TextBox _name = null!, _municipality = null!, _province = null!, _region = null!, _zip = null!;
    private TextBox _captain = null!, _secretary = null!, _treasurer = null!;
    private TextBox _contact = null!, _email = null!;
    private Button _save = null!;

    public SettingsView()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        AutoScroll = true;
        BuildUi();
        LoadSettings();
    }

    private void BuildUi()
    {
        var canEdit = UserSession.Can(Permission.EditSettings);

        var title = Theme.Heading("System Settings");
        title.Location = new Point(0, 0);

        var subtitle = Theme.Caption(
            "This information appears on the sign-in screen and will be printed on " +
            "certificates issued in Phase 2.");
        subtitle.Location = new Point(2, 32);

        Controls.Add(title);
        Controls.Add(subtitle);

        var card = Theme.Card();
        card.Location = new Point(0, 70);
        card.Size = new Size(820, 470);

        var y = 10;

        card.Controls.Add(Section("BARANGAY IDENTITY", 0, y));
        y += 28;

        (_name, y) = AddField(card, "Barangay name *", 0, y, 360);
        (_municipality, _) = AddField(card, "Municipality / City *", 390, y - 56, 360);

        (_province, y) = AddField(card, "Province *", 0, y, 360);
        (_region, _) = AddField(card, "Region", 390, y - 56, 360);

        (_zip, y) = AddField(card, "ZIP code", 0, y, 160);

        y += 10;
        card.Controls.Add(Section("BARANGAY OFFICIALS", 0, y));
        y += 28;

        (_captain, y) = AddField(card, "Punong Barangay", 0, y, 360);
        (_secretary, _) = AddField(card, "Barangay Secretary", 390, y - 56, 360);

        (_treasurer, y) = AddField(card, "Barangay Treasurer", 0, y, 360);

        y += 10;
        card.Controls.Add(Section("CONTACT", 0, y));
        y += 28;

        (_contact, y) = AddField(card, "Contact number", 0, y, 360);
        (_email, _) = AddField(card, "Email address", 390, y - 56, 360);

        _save = Theme.PrimaryButton("Save Settings");
        _save.Size = new Size(150, 38);
        _save.Location = new Point(0, y + 10);
        _save.Click += OnSave;
        _save.Visible = canEdit;
        card.Controls.Add(_save);

        if (!canEdit)
        {
            var readOnlyNotice = Theme.Caption("You have read-only access to these settings.");
            readOnlyNotice.ForeColor = Theme.Warning;
            readOnlyNotice.Location = new Point(2, y + 20);
            card.Controls.Add(readOnlyNotice);

            foreach (var box in new[]
                     { _name, _municipality, _province, _region, _zip,
                       _captain, _secretary, _treasurer, _contact, _email })
            {
                box.ReadOnly = true;
                box.BackColor = Theme.Background;
            }
        }

        card.Height = y + 70;
        Controls.Add(card);

        // Where the data lives matters for backups; surface it rather than hide it.
        var dbLocation = Theme.Caption($"Database file: {DatabaseConfig.DatabasePath}");
        dbLocation.Location = new Point(2, card.Bottom + 16);
        Controls.Add(dbLocation);

        var backupHint = Theme.Caption(
            "Back this file up regularly. Copying it while the application is closed " +
            "produces a complete, restorable backup.");
        backupHint.Location = new Point(2, card.Bottom + 36);
        Controls.Add(backupHint);
    }

    private static Label Section(string text, int x, int y) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 8F, FontStyle.Bold),
        ForeColor = Theme.Primary,
        AutoSize = true,
        Location = new Point(x, y)
    };

    private static (TextBox, int) AddField(Control parent, string label, int x, int y, int width)
    {
        parent.Controls.Add(new Label
        {
            Text = label,
            Font = Theme.FontBody,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(x, y)
        });

        var box = Theme.TextBoxControl(width);
        box.Location = new Point(x, y + 22);
        parent.Controls.Add(box);

        return (box, y + 56);
    }

    private void LoadSettings()
    {
        var settings = _settings.Get();

        _name.Text = settings.BarangayName;
        _municipality.Text = settings.Municipality;
        _province.Text = settings.Province;
        _region.Text = settings.Region;
        _zip.Text = settings.ZipCode ?? "";
        _captain.Text = settings.CaptainName ?? "";
        _secretary.Text = settings.SecretaryName ?? "";
        _treasurer.Text = settings.TreasurerName ?? "";
        _contact.Text = settings.ContactNumber ?? "";
        _email.Text = settings.Email ?? "";
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var settings = new BarangaySettings
        {
            Id = 1,
            BarangayName = _name.Text.Trim(),
            Municipality = _municipality.Text.Trim(),
            Province = _province.Text.Trim(),
            Region = _region.Text.Trim(),
            ZipCode = NullIfBlank(_zip.Text),
            CaptainName = NullIfBlank(_captain.Text),
            SecretaryName = NullIfBlank(_secretary.Text),
            TreasurerName = NullIfBlank(_treasurer.Text),
            ContactNumber = NullIfBlank(_contact.Text),
            Email = NullIfBlank(_email.Text)
        };

        try
        {
            _settings.Update(settings);

            MessageBox.Show(this,
                "Settings saved. The barangay name will appear after you sign in again.",
                "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not save settings",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string? NullIfBlank(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
