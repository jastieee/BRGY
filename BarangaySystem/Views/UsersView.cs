using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Views;

public class UsersView : UserControl
{
    private readonly UserService _users = new();

    private DataGridView _grid = null!;
    private Button _edit = null!, _toggleActive = null!, _resetPassword = null!, _unlock = null!;

    private class Row
    {
        public int Id { get; init; }
        public string Username { get; init; } = "";
        public string FullName { get; init; } = "";
        public string Role { get; init; } = "";
        public string Status { get; init; } = "";
        public string LastLogin { get; init; } = "";
        public bool IsActive { get; init; }
        public bool IsLockedOut { get; init; }
    }

    public UsersView()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        BuildUi();
        LoadData();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Theme.Background };

        var title = Theme.Heading("User Management");
        title.Location = new Point(0, 0);

        var subtitle = Theme.Caption("Create accounts and assign the role that matches each official's duties.");
        subtitle.Location = new Point(2, 32);

        var add = Theme.PrimaryButton("+ Add User");
        add.Width = 130;
        add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        add.Click += OnAdd;
        add.Visible = UserSession.Can(Permission.CreateUser);

        _edit = Theme.SecondaryButton("Edit");
        _edit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _edit.Click += OnEdit;
        _edit.Visible = UserSession.Can(Permission.EditUser);

        _resetPassword = Theme.SecondaryButton("Reset Password");
        _resetPassword.Width = 130;
        _resetPassword.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _resetPassword.Click += OnResetPassword;
        _resetPassword.Visible = UserSession.Can(Permission.ResetUserPassword);

        _unlock = Theme.SecondaryButton("Unlock");
        _unlock.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _unlock.Click += OnUnlock;
        _unlock.Visible = UserSession.Can(Permission.EditUser);

        _toggleActive = Theme.SecondaryButton("Deactivate");
        _toggleActive.Width = 110;
        _toggleActive.ForeColor = Theme.Danger;
        _toggleActive.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _toggleActive.Click += OnToggleActive;
        _toggleActive.Visible = UserSession.Can(Permission.DeactivateUser);

        header.Controls.AddRange(new Control[]
            { title, subtitle, add, _edit, _resetPassword, _unlock, _toggleActive });

        void PositionButtons()
        {
            var x = header.ClientSize.Width;
            foreach (var button in new[] { add, _edit, _resetPassword, _unlock, _toggleActive })
            {
                if (!button.Visible) continue;
                x -= button.Width;
                button.Location = new Point(x, 50);
                x -= 8;
            }
        }
        header.Resize += (_, _) => PositionButtons();
        header.HandleCreated += (_, _) => PositionButtons();

        _grid = Theme.Grid();
        _grid.SelectionChanged += (_, _) => UpdateButtonStates();
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OnEdit(this, EventArgs.Empty); };

        // Deactivated and locked-out accounts should be obvious at a glance.
        _grid.CellFormatting += (_, e) =>
        {
            if (_grid.Rows[e.RowIndex].DataBoundItem is not Row row) return;

            if (!row.IsActive)
                _grid.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Theme.TextMuted;
            else if (row.IsLockedOut)
                _grid.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Theme.Danger;
        };

        var gridHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Padding = new Padding(1),
            BorderStyle = BorderStyle.FixedSingle
        };
        gridHost.Controls.Add(_grid);

        Controls.Add(gridHost);
        Controls.Add(header);
    }

    private void LoadData()
    {
        try
        {
            var users = _users.GetAll();

            _grid.DataSource = users.Select(u => new Row
            {
                Id = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                Role = u.RoleDisplayName,
                Status = !u.IsActive ? "Deactivated"
                       : u.IsLockedOut ? "Locked out"
                       : u.MustChangePassword ? "Must change password"
                       : "Active",
                LastLogin = u.LastLoginAt.HasValue
                    ? u.LastLoginAt.Value.ToLocalTime().ToString("MMM d, yyyy h:mm tt")
                    : "Never",
                IsActive = u.IsActive,
                IsLockedOut = u.IsLockedOut
            }).ToList();

            if (_grid.Columns.Count > 0)
            {
                _grid.Columns[nameof(Row.Id)].Visible = false;
                _grid.Columns[nameof(Row.IsActive)].Visible = false;
                _grid.Columns[nameof(Row.IsLockedOut)].Visible = false;
                _grid.Columns[nameof(Row.Username)].HeaderText = "Username";
                _grid.Columns[nameof(Row.FullName)].HeaderText = "Full Name";
                _grid.Columns[nameof(Row.Role)].HeaderText = "Role";
                _grid.Columns[nameof(Row.Status)].HeaderText = "Status";
                _grid.Columns[nameof(Row.LastLogin)].HeaderText = "Last Sign-In";
                _grid.Columns[nameof(Row.FullName)].FillWeight = 150;
            }

            UpdateButtonStates();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load users",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Row? Selected() => _grid.CurrentRow?.DataBoundItem as Row;

    private void UpdateButtonStates()
    {
        var row = Selected();
        if (row is null) return;

        _toggleActive.Text = row.IsActive ? "Deactivate" : "Activate";
        _toggleActive.ForeColor = row.IsActive ? Theme.Danger : Theme.Success;

        // Unlocking only means something for an account that is actually locked.
        _unlock.Enabled = row.IsLockedOut;
    }

    private void OnAdd(object? sender, EventArgs e)
    {
        using var dialog = new UserEditForm();
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    private void OnEdit(object? sender, EventArgs e)
    {
        if (!UserSession.Can(Permission.EditUser)) return;

        var row = Selected();
        if (row is null) { RequireSelection(); return; }

        using var dialog = new UserEditForm(row.Id);
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    private void OnToggleActive(object? sender, EventArgs e)
    {
        var row = Selected();
        if (row is null) { RequireSelection(); return; }

        var activating = !row.IsActive;
        var verb = activating ? "Activate" : "Deactivate";

        var confirm = MessageBox.Show(this,
            $"{verb} the account '{row.Username}'?",
            $"Confirm {verb}", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        try
        {
            _users.SetActive(row.Id, activating);
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, $"Could not {verb.ToLower()} user",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnUnlock(object? sender, EventArgs e)
    {
        var row = Selected();
        if (row is null) { RequireSelection(); return; }

        try
        {
            _users.Unlock(row.Id);
            MessageBox.Show(this, $"'{row.Username}' can sign in again.", "Unlocked",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not unlock user",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnResetPassword(object? sender, EventArgs e)
    {
        var row = Selected();
        if (row is null) { RequireSelection(); return; }

        using var dialog = new ResetPasswordForm(row.Id, row.Username);
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    private void RequireSelection() =>
        MessageBox.Show(this, "Select a user first.", "No selection",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
}
