using BCryptNet;
using SQLite;
using Student_Grade_Mgmt_Sys.Models;

namespace Student_Grade_Mgmt_Sys.Services;

public class AuthService
{
    private const string DbFileName = "sgms_local.db3";
    private const string DefaultUsername = "admin_teacher";
    private const string DefaultPassword = "password123";
    private const string DefaultPin = "1234";
    private const string DefaultRecoveryQuestion = "First school taught at?";
    private const string DefaultRecoveryAnswer = "greenwood";

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _db;

    public bool IsAuthenticated { get; private set; }
    public string? CurrentUsername { get; private set; }

    public event Action? OnAuthStateChanged;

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
            await connection.CreateTableAsync<UserAuth>();

            var existing = await connection.Table<UserAuth>().FirstOrDefaultAsync();
            if (existing is null)
            {
                var seeded = new UserAuth
                {
                    Username = DefaultUsername,
                    PasswordHash = BCrypt.HashPassword(DefaultPassword),
                    PinHash = BCrypt.HashPassword(DefaultPin),
                    RecoveryQuestion = DefaultRecoveryQuestion,
                    RecoveryAnswerHash = BCrypt.HashPassword(NormalizeAnswer(DefaultRecoveryAnswer)),
                    UpdatedAt = DateTime.UtcNow
                };
                await connection.InsertAsync(seeded);
            }

            _db = connection;
            return _db;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<string> GetRecoveryQuestionAsync()
    {
        var db = await GetDatabaseAsync();
        var user = await db.Table<UserAuth>().FirstOrDefaultAsync();
        return string.IsNullOrWhiteSpace(user?.RecoveryQuestion)
            ? DefaultRecoveryQuestion
            : user.RecoveryQuestion;
    }

    public async Task<(bool ok, string message)> LoginWithPasswordAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return (false, "Please enter both your username and password.");
        }

        var db = await GetDatabaseAsync();
        var trimmedUser = username.Trim();
        var user = await db.Table<UserAuth>()
            .Where(u => u.Username == trimmedUser)
            .FirstOrDefaultAsync();

        if (user is null || !BCrypt.Verify(password, user.PasswordHash))
        {
            return (false, "Invalid username or workspace password.");
        }

        SetAuthenticated(user.Username);
        return (true, "Workspace unlocked.");
    }

    public async Task<(bool ok, string message)> LoginWithPinAsync(string pin)
    {
        if (string.IsNullOrWhiteSpace(pin) || pin.Length < 4 || pin.Length > 6 || !pin.All(char.IsDigit))
        {
            return (false, "Enter a valid 4–6 digit Quick PIN.");
        }

        var db = await GetDatabaseAsync();
        var user = await db.Table<UserAuth>().FirstOrDefaultAsync();

        if (user is null || !BCrypt.Verify(pin, user.PinHash))
        {
            return (false, "Incorrect Quick PIN.");
        }

        SetAuthenticated(user.Username);
        return (true, "Workspace unlocked.");
    }

    public async Task<(bool ok, string message)> ResetCredentialsAsync(
        string recoveryAnswer,
        string newPassword,
        string newPin)
    {
        if (string.IsNullOrWhiteSpace(recoveryAnswer))
        {
            return (false, "Please enter your recovery answer.");
        }

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
        {
            return (false, "New password must be at least 6 characters long.");
        }

        if (string.IsNullOrWhiteSpace(newPin) || newPin.Length < 4 || newPin.Length > 6 || !newPin.All(char.IsDigit))
        {
            return (false, "New Quick PIN must be 4–6 digits.");
        }

        var db = await GetDatabaseAsync();
        var user = await db.Table<UserAuth>().FirstOrDefaultAsync();

        if (user is null)
        {
            return (false, "No local educator account was found.");
        }

        if (!BCrypt.Verify(NormalizeAnswer(recoveryAnswer), user.RecoveryAnswerHash))
        {
            return (false, "Recovery answer does not match.");
        }

        user.PasswordHash = BCrypt.HashPassword(newPassword);
        user.PinHash = BCrypt.HashPassword(newPin);
        user.UpdatedAt = DateTime.UtcNow;

        await db.UpdateAsync(user);
        return (true, "Credentials updated. You can now sign in with your new password or Quick PIN.");
    }

    public void Logout()
    {
        IsAuthenticated = false;
        CurrentUsername = null;
        OnAuthStateChanged?.Invoke();
    }

    private void SetAuthenticated(string username)
    {
        IsAuthenticated = true;
        CurrentUsername = username;
        OnAuthStateChanged?.Invoke();
    }

    private static string NormalizeAnswer(string answer) => answer.Trim().ToLowerInvariant();
}
