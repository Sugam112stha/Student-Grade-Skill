using SQLite;
using Student_Grade_Mgmt_Sys.Models;

namespace Student_Grade_Mgmt_Sys.Services;

public class PreferenceService
{
    private const string DbFileName = "sgms_local.db3";
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _db;

    public string CurrentTheme { get; private set; } = "Light";
    public event Action? OnThemeChanged;

    private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        if (_db is not null)
        {
            return _db;
        }

        await _initLock.WaitAsync();
        try
        {
            if (_db is not null)
            {
                return _db;
            }

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, DbFileName);
            var connection = new SQLiteAsyncConnection(dbPath);
            await connection.CreateTableAsync<AppPreference>();

            var existing = await connection.Table<AppPreference>().FirstOrDefaultAsync();
            if (existing is null)
            {
                await connection.InsertAsync(new AppPreference
                {
                    Theme = "Light",
                    RowsPerPage = 25,
                    RowDensity = "Balanced",
                    UpdatedAt = DateTime.UtcNow
                });
            }

            _db = connection;
            return _db;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<AppPreference> GetPreferencesAsync()
    {
        var db = await GetDatabaseAsync();
        var prefs = await db.Table<AppPreference>().FirstOrDefaultAsync()
                    ?? new AppPreference();

        prefs.Theme = NormalizeTheme(prefs.Theme);
        ApplyTheme(prefs.Theme);
        return prefs;
    }

    public async Task SavePreferencesAsync(AppPreference preferences)
    {
        var db = await GetDatabaseAsync();
        preferences.Theme = NormalizeTheme(preferences.Theme);
        preferences.UpdatedAt = DateTime.UtcNow;

        var existing = await db.Table<AppPreference>().FirstOrDefaultAsync();
        if (existing is null)
        {
            await db.InsertAsync(preferences);
        }
        else
        {
            preferences.Id = existing.Id;
            await db.UpdateAsync(preferences);
        }

        ApplyTheme(preferences.Theme);
    }

    public void ApplyTheme(string theme)
    {
        var normalized = NormalizeTheme(theme);
        if (CurrentTheme != normalized)
        {
            CurrentTheme = normalized;
            OnThemeChanged?.Invoke();
        }
    }

    private static string NormalizeTheme(string? theme) =>
        string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
}
