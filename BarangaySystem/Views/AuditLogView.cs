using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Views;

/// <summary>
/// Read-only view over the audit trail. There is deliberately no edit or delete
/// action here — the log is append-only and the database enforces that.
/// </summary>
public class AuditLogView : UserControl
{
    private const int ResultLimit = 500;

    private readonly AuditService _audit = new();

    private DateTimePicker _from = null!, _to = null!;
    private ComboBox _action = null!;
    private TextBox _username = null!;
    private DataGridView _grid = null!;
    private Label _summary = null!;

    private class Row
    {
        public string Timestamp { get; init; } = "";
        public string Username { get; init; } = "";
        public string Action { get; init; } = "";
        public string Entity { get; init; } = "";
        public string Details { get; init; } = "";
        public string Workstation { get; init; } = "";
        public bool IsSecurityEvent { get; init; }
    }

    public AuditLogView()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        BuildUi();
        LoadData();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 132, BackColor = Theme.Background };

        var title = Theme.Heading("Audit Logs");
        title.Location = new Point(0, 0);

        var subtitle = Theme.Caption(
            "An append-only record of every sign-in and change made in the system. " +
            "Entries cannot be edited or deleted.");
        subtitle.Location = new Point(2, 32);

        var fromLabel = Theme.Caption("From");
        fromLabel.Location = new Point(2, 62);
        _from = Theme.DatePickerControl(140);
        _from.Location = new Point(2, 80);
        _from.Value = DateTime.Today.AddDays(-30);

        var toLabel = Theme.Caption("To");
        toLabel.Location = new Point(154, 62);
        _to = Theme.DatePickerControl(140);
        _to.Location = new Point(154, 80);
        _to.Value = DateTime.Today;

        var actionLabel = Theme.Caption("Action");
        actionLabel.Location = new Point(306, 62);
        _action = Theme.ComboBoxControl(160);
        _action.Location = new Point(306, 80);
        _action.Items.Add("All actions");
        foreach (var action in Enum.GetValues<AuditAction>()) _action.Items.Add(action);
        _action.SelectedIndex = 0;

        var userLabel = Theme.Caption("Username");
        userLabel.Location = new Point(478, 62);
        _username = Theme.TextBoxControl(160);
        _username.Location = new Point(478, 80);
        _username.PlaceholderText = "Any user";

        var apply = Theme.PrimaryButton("Apply Filter");
        apply.Size = new Size(120, 30);
        apply.Location = new Point(650, 80);
        apply.Click += (_, _) => LoadData();

        header.Controls.AddRange(new Control[]
        {
            title, subtitle, fromLabel, _from, toLabel, _to,
            actionLabel, _action, userLabel, _username, apply
        });

        _grid = Theme.Grid();

        // Failed logins and lockouts are what an auditor scans for; colour them.
        _grid.CellFormatting += (_, e) =>
        {
            if (_grid.Rows[e.RowIndex].DataBoundItem is Row { IsSecurityEvent: true })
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

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = Theme.Background };
        _summary = Theme.Caption("");
        _summary.Location = new Point(2, 12);
        footer.Controls.Add(_summary);

        Controls.Add(gridHost);
        Controls.Add(footer);
        Controls.Add(header);
    }

    private void LoadData()
    {
        try
        {
            AuditAction? action = _action.SelectedIndex <= 0
                ? null
                : (AuditAction)_action.SelectedItem!;

            var entries = _audit.Search(
                from: _from.Value.Date,
                to: _to.Value.Date,
                action: action,
                username: string.IsNullOrWhiteSpace(_username.Text) ? null : _username.Text.Trim(),
                limit: ResultLimit);

            _grid.DataSource = entries.Select(entry => new Row
            {
                // Timestamps are stored in UTC; operators think in local time.
                Timestamp = entry.Timestamp.ToLocalTime().ToString("MMM d, yyyy  h:mm:ss tt"),
                Username = entry.Username,
                Action = SplitCamelCase(entry.Action.ToString()),
                Entity = entry.EntityId.HasValue
                    ? $"{entry.EntityType} #{entry.EntityId}"
                    : entry.EntityType,
                Details = entry.Details,
                Workstation = entry.MachineName,
                IsSecurityEvent = entry.Action is AuditAction.LoginFailed
                    or AuditAction.AccountLocked or AuditAction.PermissionDenied
            }).ToList();

            if (_grid.Columns.Count > 0)
            {
                _grid.Columns[nameof(Row.IsSecurityEvent)].Visible = false;
                _grid.Columns[nameof(Row.Timestamp)].HeaderText = "Date & Time";
                _grid.Columns[nameof(Row.Username)].HeaderText = "User";
                _grid.Columns[nameof(Row.Action)].HeaderText = "Action";
                _grid.Columns[nameof(Row.Entity)].HeaderText = "Record";
                _grid.Columns[nameof(Row.Details)].HeaderText = "Details";
                _grid.Columns[nameof(Row.Workstation)].HeaderText = "Workstation";

                _grid.Columns[nameof(Row.Timestamp)].FillWeight = 130;
                _grid.Columns[nameof(Row.Details)].FillWeight = 240;
                _grid.Columns[nameof(Row.Workstation)].FillWeight = 90;
            }

            _summary.Text = entries.Count == 0
                ? "No audit entries match these filters."
                : entries.Count == ResultLimit
                    ? $"Showing the {ResultLimit} most recent matching entries. Narrow the date range to see older ones."
                    : $"{entries.Count:N0} entr{(entries.Count == 1 ? "y" : "ies")} found.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load audit logs",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>"LoginFailed" -> "Login Failed", for display.</summary>
    private static string SplitCamelCase(string value) =>
        System.Text.RegularExpressions.Regex.Replace(value, "(?<!^)([A-Z])", " $1");
}
