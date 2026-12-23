using System.Net;
using DinnerPicker.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class SiteTests(DatabaseFixture database) : IDisposable
{
    private readonly WebApplicationFactory<Program> _site = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Default", database.ConnectionString));

    [Theory]
    [InlineData("/healthz", "Healthy")]
    [InlineData("/", "DinnerPicker")]
    [InlineData("/Identity/Account/Register", "Password")]
    [InlineData("/Identity/Account/Login", "Password")]
    public async Task Page_answers(string path, string expected)
    {
        var response = await _site.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Error_page_in_production_is_written_for_visitors()
    {
        await using var site = _site.WithWebHostBuilder(host => host.UseEnvironment("Production"));

        var response = await site.CreateClient().GetAsync("/Error");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Something went wrong", html);
        Assert.Contains("Request id: ", html);
        Assert.DoesNotContain("Development", html);
        Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", html);
    }

    [Fact]
    public void Site_and_migrations_agree_on_the_model()
    {
        using var scope = _site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Site_migrates_an_empty_database_on_startup_when_told_to()
    {
        var emptyDatabase = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = "startup_migration" };
        await using var site = _site.WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Default", emptyDatabase.ConnectionString)
            .UseSetting("Database:MigrateOnStartup", "true"));

        using var scope = site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    public void Dispose() => _site.Dispose();
}
