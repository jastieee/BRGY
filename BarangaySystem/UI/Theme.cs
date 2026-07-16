using System.Drawing;
using System.Windows.Forms;

namespace BarangaySystem.UI;

/// <summary>
/// Central palette and control factories. Every screen builds its controls through
/// this class so that a colour or font change happens in exactly one place.
/// </summary>
public static class Theme
{
    public static readonly Color Primary = Color.FromArgb(21, 101, 192);
    public static readonly Color PrimaryDark = Color.FromArgb(13, 71, 137);
    public static readonly Color Sidebar = Color.FromArgb(27, 38, 59);
    public static readonly Color SidebarHover = Color.FromArgb(42, 57, 85);
    public static readonly Color Surface = Color.White;
    public static readonly Color Background = Color.FromArgb(244, 246, 249);
    public static readonly Color Border = Color.FromArgb(222, 226, 232);
    public static readonly Color TextPrimary = Color.FromArgb(33, 37, 41);
    public static readonly Color TextMuted = Color.FromArgb(108, 117, 125);
    public static readonly Color Danger = Color.FromArgb(198, 40, 40);
    public static readonly Color Success = Color.FromArgb(46, 125, 50);
    public static readonly Color Warning = Color.FromArgb(230, 145, 0);

    public static readonly Font FontHeading = new("Segoe UI Semibold", 16F);
    public static readonly Font FontSubheading = new("Segoe UI Semibold", 11F);
    public static readonly Font FontBody = new("Segoe UI", 9.75F);
    public static readonly Font FontSmall = new("Segoe UI", 8.5F);
    public static readonly Font FontStat = new("Segoe UI Semibold", 22F);

    public static Label Heading(string text) => new()
    {
        Text = text,
        Font = FontHeading,
        ForeColor = TextPrimary,
        AutoSize = true
    };

    public static Label Caption(string text) => new()
    {
        Text = text,
        Font = FontSmall,
        ForeColor = TextMuted,
        AutoSize = true
    };

    public static Label FieldLabel(string text) => new()
    {
        Text = text,
        Font = FontBody,
        ForeColor = TextPrimary,
        AutoSize = true,
        Margin = new Padding(0, 6, 0, 2)
    };

    public static Button PrimaryButton(string text) => StyleButton(new Button
    {
        Text = text,
        BackColor = Primary,
        ForeColor = Color.White
    });

    public static Button SecondaryButton(string text) => StyleButton(new Button
    {
        Text = text,
        BackColor = Color.White,
        ForeColor = TextPrimary,
        FlatAppearance = { BorderColor = Border, BorderSize = 1 }
    });

    public static Button DangerButton(string text) => StyleButton(new Button
    {
        Text = text,
        BackColor = Danger,
        ForeColor = Color.White
    });

    private static Button StyleButton(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.Font = FontBody;
        b.Height = 34;
        b.MinimumSize = new Size(90, 34);
        b.Cursor = Cursors.Hand;
        b.UseVisualStyleBackColor = false;
        if (b.BackColor != Color.White)
            b.FlatAppearance.BorderSize = 0;
        return b;
    }

    public static TextBox TextBoxControl(int width = 240, bool isPassword = false) => new()
    {
        Width = width,
        Font = FontBody,
        BorderStyle = BorderStyle.FixedSingle,
        UseSystemPasswordChar = isPassword
    };

    public static ComboBox ComboBoxControl(int width = 240) => new()
    {
        Width = width,
        Font = FontBody,
        DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat
    };

    public static DateTimePicker DatePickerControl(int width = 240) => new()
    {
        Width = width,
        Font = FontBody,
        Format = DateTimePickerFormat.Short
    };

    /// <summary>A read-only, full-row-select grid with the usual noise turned off.</summary>
    public static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        BackgroundColor = Surface,
        BorderStyle = BorderStyle.None,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        ReadOnly = true,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Font = FontBody,
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 38,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Background,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0),
            SelectionBackColor = Background,
            SelectionForeColor = TextPrimary
        },
        DefaultCellStyle = new DataGridViewCellStyle
        {
            Padding = new Padding(8, 0, 0, 0),
            SelectionBackColor = Color.FromArgb(227, 238, 250),
            SelectionForeColor = TextPrimary
        },
        RowTemplate = { Height = 34 }
    };

    /// <summary>A white card with a hairline border, used as a section container.</summary>
    public static Panel Card() => new()
    {
        BackColor = Surface,
        Padding = new Padding(16),
        BorderStyle = BorderStyle.FixedSingle
    };
}
