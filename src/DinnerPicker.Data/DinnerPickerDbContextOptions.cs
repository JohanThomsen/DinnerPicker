using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Data;

public static class DinnerPickerDbContextOptions
{
    /// <summary>The one way to point a context at the database, shared by the site, the importer and the tests.</summary>
    public static DbContextOptionsBuilder UseDinnerPickerDatabase(
        this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
}
