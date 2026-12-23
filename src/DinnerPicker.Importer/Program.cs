using DinnerPicker.Data;
using DinnerPicker.Data.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Exit codes: 0 all imported, 1 something failed, 2 could not start.
const string DryRunFlag = "--dry-run";

var dryRun = args.Contains(DryRunFlag);
if (args.Where(a => a != DryRunFlag).ToArray() is not [var path] || path.StartsWith('-'))
{
    Console.Error.WriteLine($"Usage: DinnerPicker.Importer <path to recipes-dinner.jsonl> [{DryRunFlag}]");
    return 2;
}

if (!File.Exists(path))
{
    Console.Error.WriteLine($"No such file: {path}");
    return 2;
}

var configuration = new ConfigurationBuilder();
if (Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") == "Development")
{
    configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.Development.json"));
}

var connectionString = configuration.AddEnvironmentVariables().Build().GetConnectionString("Default");
if (string.IsNullOrEmpty(connectionString))
{
    Console.Error.WriteLine("No database configured. Set the environment variable ConnectionStrings__Default.");
    return 2;
}

var options = new DbContextOptionsBuilder<DinnerPickerDbContext>();
options.UseDinnerPickerDatabase(connectionString);
DinnerPickerDbContext CreateContext() => new(options.Options);

try
{
    await using var db = CreateContext();
    if ((await db.Database.GetPendingMigrationsAsync()).Any())
    {
        Console.Error.WriteLine("The database is missing migrations. Apply them first, see README.md.");
        return 2;
    }
}
catch (Exception error) when (error is ArgumentException || IsDatabaseError(error))
{
    // ArgumentException: the connection string itself is malformed.
    Console.Error.WriteLine($"Cannot use the database: {error.GetBaseException().Message}");
    return 2;
}

try
{
    var summary = await new RecipeImporter(CreateContext, dryRun).ImportAsync(
        File.ReadLinesAsync(path),
        progress => Console.Error.WriteLine($"  {progress}"));

    Console.WriteLine(dryRun ? $"Dry run, nothing written. An import would give: {summary}" : $"Done: {summary}");
    foreach (var reason in summary.FailureReasons)
    {
        Console.WriteLine($"  {reason}");
    }

    if (summary.Failed > summary.FailureReasons.Count)
    {
        Console.WriteLine($"  and {summary.Failed - summary.FailureReasons.Count} more");
    }

    return summary.Failed == 0 ? 0 : 1;
}
catch (Exception error) when (error is IOException || IsDatabaseError(error))
{
    Console.Error.WriteLine($"Stopped: {error.GetBaseException().Message}");
    Console.Error.WriteLine("Batches saved before this stay saved; run the import again to finish.");
    return 1;
}

// EF Core wraps the database's exceptions, sometimes twice.
static bool IsDatabaseError(Exception? error) =>
    error is not null && (error is NpgsqlException || IsDatabaseError(error.InnerException));
