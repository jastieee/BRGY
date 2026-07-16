using System.Windows.Forms;
using BarangaySystem.Data;
using BarangaySystem.Forms;

namespace BarangaySystem;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            DbInitializer.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The database could not be opened.\n\n{ex.Message}\n\n" +
                $"Expected location:\n{DatabaseConfig.DatabasePath}",
                "Barangay Information System", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Sign-out returns DialogResult.Retry, which brings the user back to the login
        // screen instead of ending the process. Any other result exits the application.
        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) return;

            using var main = new MainForm();
            Application.Run(main);

            if (main.DialogResult != DialogResult.Retry) return;
        }
    }
}
