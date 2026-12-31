using SQLite;

namespace Student_Grade_Mgmt_Sys.Models;

[Table("AppPreference")]
public class AppPreference
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Theme { get; set; } = "Light";

    public int RowsPerPage { get; set; } = 25;

    [NotNull]
    public string RowDensity { get; set; } = "Balanced";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
