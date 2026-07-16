using System.Drawing;
using System.Windows.Forms;
using BarangaySystem.Services;
using BarangaySystem.UI;

namespace BarangaySystem.Views;

public class DashboardView : UserControl
{
    private readonly DashboardService _dashboard = new();

    public DashboardView()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        AutoScroll = true;
        BuildUi();
    }

    private void BuildUi()
    {
        var stats = _dashboard.GetStats();

        var root = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Theme.Background
        };

        root.Controls.Add(Theme.Heading($"Good day, {UserSession.CurrentUser!.FullName.Split(' ')[0]}"));

        var subtitle = Theme.Caption(
            $"Barangay statistics as of {DateTime.Now:MMMM d, yyyy}. " +
            "Counts cover active residents only.");
        subtitle.Margin = new Padding(3, 0, 3, 16);
        root.Controls.Add(subtitle);

        // --- Primary statistic cards ------------------------------------
        var cardRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = true,
            Width = 1000,
            Margin = new Padding(0, 0, 0, 8)
        };

        cardRow.Controls.Add(StatCard("Total Residents", stats.TotalResidents.ToString("N0"), Theme.Primary));
        cardRow.Controls.Add(StatCard("Households", stats.TotalHouseholds.ToString("N0"), Theme.Success));
        cardRow.Controls.Add(StatCard("Registered Voters", stats.RegisteredVoters.ToString("N0"), Theme.PrimaryDark));
        cardRow.Controls.Add(StatCard("Senior Citizens", stats.SeniorCitizens.ToString("N0"), Theme.Warning));

        root.Controls.Add(cardRow);

        var cardRow2 = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = true,
            Width = 1000,
            Margin = new Padding(0, 0, 0, 16)
        };

        cardRow2.Controls.Add(StatCard("Male", stats.MaleCount.ToString("N0"), Theme.TextMuted));
        cardRow2.Controls.Add(StatCard("Female", stats.FemaleCount.ToString("N0"), Theme.TextMuted));
        cardRow2.Controls.Add(StatCard("Minors (under 18)", stats.Minors.ToString("N0"), Theme.TextMuted));
        cardRow2.Controls.Add(StatCard("Avg. Household Size", stats.AverageHouseholdSize.ToString("0.0"), Theme.TextMuted));

        root.Controls.Add(cardRow2);

        // --- Secondary panels -------------------------------------------
        var lower = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = true,
            Width = 1000
        };

        lower.Controls.Add(BuildSectoralPanel(stats));
        lower.Controls.Add(BuildPurokPanel());

        root.Controls.Add(lower);

        Controls.Add(root);
    }

    private static Panel StatCard(string caption, string value, Color accent)
    {
        var card = new Panel
        {
            Size = new Size(230, 110),
            BackColor = Theme.Surface,
            Margin = new Padding(0, 0, 14, 14),
            BorderStyle = BorderStyle.FixedSingle
        };

        // Coloured accent bar down the left edge.
        card.Controls.Add(new Panel
        {
            Dock = DockStyle.Left,
            Width = 4,
            BackColor = accent
        });

        card.Controls.Add(new Label
        {
            Text = value,
            Font = Theme.FontStat,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(22, 22)
        });

        card.Controls.Add(new Label
        {
            Text = caption.ToUpperInvariant(),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(24, 72)
        });

        return card;
    }

    private static Panel BuildSectoralPanel(DashboardStats stats)
    {
        var card = Theme.Card();
        card.Size = new Size(470, 240);
        card.Margin = new Padding(0, 0, 14, 14);

        var title = new Label
        {
            Text = "Sectoral Breakdown",
            Font = Theme.FontSubheading,
            AutoSize = true,
            Location = new Point(16, 12)
        };
        card.Controls.Add(title);

        var rows = new (string Label, int Value)[]
        {
            ("Senior Citizens (60+)", stats.SeniorCitizens),
            ("Persons with Disability", stats.PwdCount),
            ("Solo Parents", stats.SoloParents),
            ("Minors (under 18)", stats.Minors),
            ("New residents this month", stats.NewResidentsThisMonth)
        };

        var y = 52;
        foreach (var (label, value) in rows)
        {
            card.Controls.Add(new Label
            {
                Text = label,
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(16, y)
            });

            card.Controls.Add(new Label
            {
                Text = value.ToString("N0"),
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Theme.TextPrimary,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(80, 20),
                Location = new Point(350, y)
            });

            y += 32;
        }

        return card;
    }

    private Panel BuildPurokPanel()
    {
        var card = Theme.Card();
        card.Size = new Size(470, 240);
        card.Margin = new Padding(0, 0, 0, 14);

        card.Controls.Add(new Label
        {
            Text = "Population by Purok",
            Font = Theme.FontSubheading,
            AutoSize = true,
            Location = new Point(16, 12)
        });

        var breakdown = _dashboard.GetPurokBreakdown();

        if (breakdown.Count == 0)
        {
            card.Controls.Add(new Label
            {
                Text = "No households recorded yet.",
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(16, 56)
            });
            return card;
        }

        var y = 52;
        foreach (var (purok, residents, households) in breakdown.Take(5))
        {
            card.Controls.Add(new Label
            {
                Text = purok,
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(16, y)
            });

            card.Controls.Add(new Label
            {
                Text = $"{residents:N0} residents · {households:N0} HH",
                Font = new Font("Segoe UI Semibold", 9.5F),
                ForeColor = Theme.TextPrimary,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(190, 20),
                Location = new Point(240, y)
            });

            y += 32;
        }

        return card;
    }
}
