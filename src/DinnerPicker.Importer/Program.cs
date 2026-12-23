using DinnerPicker.Data;
using DinnerPicker.Data.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Exit codes: 0 all imported, 1 something failed, 2 could not start.
const string DryRunFlag = "--dry-run";

var dryRun = args.Contains(DryRunFlag);
if (args.Where(a => a != DryRunFlag).ToArray() is not [var path] || string.IsNullOrWhiteSpace(path) || path.StartsWith('-'))
{
    Console.Error.WriteLine($"Usage: DinnerPicker.Importer <path to recipes-dinner.jsonl> [{DryRunFlag}]");
    return 2;
}

try
{
    File.OpenRead(path).Dispose();
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Cannot read the file: {error.Message}");
    return 2;
}

var configuration = new ConfigurationBuilder();
if (Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") == "Development")
{
    configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.Development.json"));
}

var connectionString = configuration.AddEnvironmentVariables().Build().GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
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
catch (ArgumentException error)
{
    Console.Error.WriteLine($"The connection string is wrong: {error.Message}");
    return 2;
}
catch (Exception error) when (IsDatabaseError(error))
{
    Console.Error.WriteLine($"Cannot use the database: {error.GetBaseException().Message}");
    return 2;
}

var summary = new ImportSummary();
try
{
    summary = await new RecipeImporter(CreateContext, dryRun).ImportAsync(
        File.ReadLinesAsync(path),
        progress =>
        {
            summary = progress;
            Console.Error.WriteLine($"  {progress}");
        });

    Console.WriteLine(dryRun ? $"Dry run, nothing written. An import would give: {summary}" : $"Done: {summary}");
    WriteFailures(summary);
    return summary.Failed == 0 ? 0 : 1;
}
catch (Exception error) when (error is IOException || IsDatabaseError(error))
{
    Console.Error.WriteLine($"Stopped: {error.GetBaseException().Message}");
    if (!dryRun)
    {
        Console.Error.WriteLine("Batches saved before this stay saved; run the import again to finish.");
    }

    WriteFailures(summary);
    return 1;
}

static void WriteFailures(ImportSummary summary)
{
    foreach (var reason in summary.FailureReasons)
    {
        Console.WriteLine($"  {reason}");
    }

    if (summary.Failed > summary.FailureReasons.Count)
    {
        Console.WriteLine($"  and {summary.Failed - summary.FailureReasons.Count} more");
    }
}

// EF Core wraps the database's exceptions, sometimes twice.
static bool IsDatabaseError(Exception? error) =>
    error is not null && (error is NpgsqlException || IsDatabaseError(error.InnerException));
