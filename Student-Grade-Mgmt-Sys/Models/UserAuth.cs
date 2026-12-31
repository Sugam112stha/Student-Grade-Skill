using SQLite;

namespace Student_Grade_Mgmt_Sys.Models;

[Table("UserAuth")]
public class UserAuth
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, NotNull]
    public string Username { get; set; } = string.Empty;

    [NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    [NotNull]
    public string PinHash { get; set; } = string.Empty;

    [NotNull]
    public string RecoveryQuestion { get; set; } = string.Empty;

    [NotNull]
    public string RecoveryAnswerHash { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
