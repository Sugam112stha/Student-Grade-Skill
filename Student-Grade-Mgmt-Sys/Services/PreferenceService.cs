using SQLite;
using Student_Grade_Mgmt_Sys.Models;

namespace Student_Grade_Mgmt_Sys.Services;

public class PreferenceService
{
    private const string DbFileName = "sgms_local.db3";
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _db;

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
        return await db.Table<AppPreference>().FirstOrDefaultAsync()
               ?? new AppPreference();
    }

    public async Task SavePreferencesAsync(AppPreference preferences)
    {
        var db = await GetDatabaseAsync();
        preferences.Theme = "Light";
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
    }
}
