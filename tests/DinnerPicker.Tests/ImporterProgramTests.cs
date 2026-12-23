using System.Diagnostics;

namespace DinnerPicker.Tests;

/// <summary>Runs the importer as a program: its exit codes are what a script sees.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class ImporterProgramTests(DatabaseFixture database) : IDisposable
{
    private readonly string _file = Path.GetTempFileName();

    [Fact]
    public async Task Exit_code_is_0_when_all_is_imported_and_1_when_a_record_fails()
    {
        var good = RecipeFixtures.HelloFresh().WithNewId().ToJsonString();

        await File.WriteAllLinesAsync(_file, [good]);
        Assert.Equal(0, (await RunAsync(database.ConnectionString, _file)).ExitCode);

        await File.WriteAllLinesAsync(_file, [good, "{}"]);
        var (exitCode, output) = await RunAsync(database.ConnectionString, _file);
        Assert.Equal(1, exitCode);
        Assert.Contains("1 unchanged, 1 failed", output);
        Assert.Contains("line 2:", output);
    }

    [Theory]
    [InlineData(" ", "No database configured")]
    [InlineData("nonsense", "connection string is wrong")]
    [InlineData("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x", "Cannot use the database")]
    public async Task Exit_code_is_2_without_a_usable_database(string connectionString, string message)
    {
        var (exitCode, output) = await RunAsync(connectionString, _file);

        Assert.Equal(2, exitCode);
        Assert.Contains(message, output);
    }

    [Fact]
    public async Task Exit_code_is_2_without_a_readable_file()
    {
        Assert.Equal(2, (await RunAsync(database.ConnectionString)).ExitCode);
        Assert.Equal(2, (await RunAsync(database.ConnectionString, "")).ExitCode);
        Assert.Equal(2, (await RunAsync(database.ConnectionString, _file + ".missing")).ExitCode);

        // A folder gives the same UnauthorizedAccessException as a file without read permission.
        Assert.Equal(2, (await RunAsync(database.ConnectionString, Path.GetTempPath())).ExitCode);
    }

    public void Dispose() => File.Delete(_file);

    private static async Task<(int ExitCode, string Output)> RunAsync(string connectionString, params string[] arguments)
    {
        // bin/<configuration>/<framework> is the same for both projects.
        var program = AppContext.BaseDirectory.Replace(
            Path.Combine("tests", "DinnerPicker.Tests"), Path.Combine("src", "DinnerPicker.Importer"));
        var start = new ProcessStartInfo("dotnet", [Path.Combine(program, "DinnerPicker.Importer.dll"), .. arguments])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["ConnectionStrings__Default"] = connectionString;

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await errors);
    }
}
