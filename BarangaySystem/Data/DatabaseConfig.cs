namespace BarangaySystem.Data;

/// <summary>
/// Resolves where the SQLite database file lives. Kept in one place so that a
/// future move to a shared network path or a server database touches a single file.
/// </summary>
public static class DatabaseConfig
{
    public const string FileName = "barangay.db";

    private static string? _overridePath;

    /// <summary>
    /// Points the application at a different database file. Intended for automated
    /// checks and for pointing a workstation at a shared copy; must be called before
    /// any <see cref="AppDbContext"/> is constructed.
    /// </summary>
    public static void UseDatabasePath(string path) => _overridePath = path;

    /// <summary>
    /// %LOCALAPPDATA%\BarangaySystem\barangay.db — outside Program Files, so the
    /// application does not need administrator rights to write to it.
    /// </summary>
    public static string DatabasePath => _overridePath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BarangaySystem",
        FileName);

    public static string DatabaseDirectory =>
        Path.GetDirectoryName(DatabasePath)
        ?? throw new InvalidOperationException($"Invalid database path: {DatabasePath}");

    public static string ConnectionString => $"Data Source={DatabasePath}";

    public static void EnsureDirectoryExists() => Directory.CreateDirectory(DatabaseDirectory);
}
