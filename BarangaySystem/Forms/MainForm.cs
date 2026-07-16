using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;
using BarangaySystem.Views;

namespace BarangaySystem.Forms;

public class MainForm : Form
{
    private readonly AuthService _auth = new();
    private readonly SettingsService _settings = new();

    private Panel _content = null!;
    private Panel _sidebar = null!;
    private Label _headerTitle = null!;

    private readonly List<Button> _navButtons = new();

    /// <summary>Describes one sidebar entry and the permission required to see it.</summary>
    private record NavItem(string Text, Permission Required, Func<UserControl> CreateView);

    public MainForm()
    {
        BuildUi();
        LoadDefaultView();
    }

    private void BuildUi()
    {
        Text = "Barangay Information System";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 700);
        BackColor = Theme.Background;

        _content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Padding = new Padding(20),
            AutoScroll = true
        };

        var header = BuildHeader();
        _sidebar = BuildSidebar();

        // Added in reverse z-order: Fill must be added before the docked edges
        // it should sit inside of.
        Controls.Add(_content);
        Controls.Add(header);
        Controls.Add(_sidebar);
    }

    private Panel BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Theme.Surface,
            Padding = new Padding(24, 0, 24, 0)
        };

        _headerTitle = new Label
        {
            Text = "Dashboard",
            Font = Theme.FontSubheading,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(24, 22)
        };

        var user = UserSession.CurrentUser!;

        var userLabel = new Label
        {
            Text = user.FullName,
            Font = new Font("Segoe UI Semibold", 9.75F),
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var roleLabel = new Label
        {
            Text = user.RoleDisplayName,
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var changePassword = Theme.SecondaryButton("Change Password");
        changePassword.Size = new Size(140, 32);
        changePassword.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        changePassword.Click += (_, _) =>
        {
            using var dialog = new ChangePasswordForm(UserSession.CurrentUser!.Id);
            dialog.ShowDialog(this);
        };

        var signOut = Theme.SecondaryButton("Sign Out");
        signOut.Size = new Size(90, 32);
        signOut.ForeColor = Theme.Danger;
        signOut.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        signOut.Click += OnSignOut;

        header.Controls.AddRange(new Control[]
            { _headerTitle, userLabel, roleLabel, changePassword, signOut });

        // Right-align the header cluster, and keep it aligned as the window resizes.
        void PositionRightCluster()
        {
            var right = header.ClientSize.Width - 24;
            signOut.Location = new Point(right - signOut.Width, 16);
            changePassword.Location = new Point(signOut.Left - changePassword.Width - 8, 16);

            var textRight = changePassword.Left - 16;
            userLabel.Location = new Point(textRight - userLabel.Width, 14);
            roleLabel.Location = new Point(textRight - roleLabel.Width, 33);
        }

        header.Resize += (_, _) => PositionRightCluster();
        header.HandleCreated += (_, _) => PositionRightCluster();

        return header;
    }

    private Panel BuildSidebar()
    {
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 230,
            BackColor = Theme.Sidebar
        };

        var settings = _settings.Get();
        var brand = new Label
        {
            Text = string.IsNullOrWhiteSpace(settings.BarangayName)
                ? "Barangay System"
                : settings.BarangayName,
            Font = new Font("Segoe UI Semibold", 13F),
            ForeColor = Color.White,
            AutoSize = false,
            Size = new Size(230, 30),
            Location = new Point(20, 22),
            AutoEllipsis = true
        };

        var brandSub = new Label
        {
            Text = "Information System",
            Font = Theme.FontSmall,
            ForeColor = Color.FromArgb(140, 155, 175),
            AutoSize = true,
            Location = new Point(20, 52)
        };

        sidebar.Controls.Add(brand);
        sidebar.Controls.Add(brandSub);

        var navItems = new[]
        {
            new NavItem("Dashboard",      Permission.ViewDashboard,  () => new DashboardView()),
            new NavItem("Residents",      Permission.ViewResidents,  () => new ResidentsView()),
            new NavItem("Households",     Permission.ViewHouseholds, () => new HouseholdsView()),
            new NavItem("User Management", Permission.ViewUsers,     () => new UsersView()),
            new NavItem("Audit Logs",     Permission.ViewAuditLogs,  () => new AuditLogView()),
            new NavItem("Settings",       Permission.ViewSettings,   () => new SettingsView())
        };

        var top = 100;
        foreach (var item in navItems)
        {
            // The sidebar renders only what the signed-in role may open. Services
            // re-check the same permission, so hiding here is convenience, not security.
            if (!UserSession.Can(item.Required)) continue;

            var button = BuildNavButton(item, top);
            sidebar.Controls.Add(button);
            _navButtons.Add(button);
            top += 44;
        }

        var version = new Label
        {
            Text = "Phase 1 — Core Foundation",
            Font = Theme.FontSmall,
            ForeColor = Color.FromArgb(100, 115, 135),
            AutoSize = true,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        sidebar.Controls.Add(version);
        sidebar.Resize += (_, _) =>
            version.Location = new Point(20, sidebar.ClientSize.Height - 34);

        return sidebar;
    }

    private Button BuildNavButton(NavItem item, int top)
    {
        var button = new Button
        {
            Text = "   " + item.Text,
            Tag = item,
            Size = new Size(230, 42),
            Location = new Point(0, top),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Theme.FontBody,
            ForeColor = Color.FromArgb(200, 210, 225),
            BackColor = Theme.Sidebar,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;

        button.Click += (_, _) => Navigate(button);
        return button;
    }

    private void Navigate(Button button)
    {
        var item = (NavItem)button.Tag!;

        try
        {
            var view = item.CreateView();

            // Capture the outgoing views before clearing, then dispose them so their
            // grids release their window handles.
            var outgoing = _content.Controls.Cast<Control>().ToList();
            _content.Controls.Clear();
            foreach (var old in outgoing) old.Dispose();

            view.Dock = DockStyle.Fill;
            _content.Controls.Add(view);

            _headerTitle.Text = item.Text;
            HighlightActive(button);
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(this, ex.Message, "Access Denied",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not open {item.Text}: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void HighlightActive(Button active)
    {
        foreach (var button in _navButtons)
        {
            var isActive = button == active;
            button.BackColor = isActive ? Theme.Primary : Theme.Sidebar;
            button.ForeColor = isActive ? Color.White : Color.FromArgb(200, 210, 225);
            button.Font = isActive ? new Font("Segoe UI Semibold", 9.75F) : Theme.FontBody;
        }
    }

    /// <summary>Opens the first module the user is allowed to see.</summary>
    private void LoadDefaultView()
    {
        if (_navButtons.Count > 0)
        {
            Navigate(_navButtons[0]);
            return;
        }

        // A role with no permitted modules is a configuration error, not a normal state.
        _content.Controls.Add(new Label
        {
            Text = "Your account has no modules assigned. Please contact an administrator.",
            Font = Theme.FontBody,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(30, 30)
        });
    }

    private void OnSignOut(object? sender, EventArgs e)
    {
        var confirm = MessageBox.Show(this, "Sign out of the system?", "Confirm Sign Out",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        _auth.Logout();

        // Tell Program.cs this was a deliberate sign-out so it can show the login
        // screen again rather than exiting the process.
        DialogResult = DialogResult.Retry;
        Close();
    }
}
