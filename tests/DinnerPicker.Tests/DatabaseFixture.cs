using DinnerPicker.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace DinnerPicker.Tests;

/// <summary>A fresh PostgreSQL in a container, migrated once and shared by the tests in the collection.</summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _container.GetConnectionString();

    public DinnerPickerDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DinnerPickerDbContext>();
        options.UseDinnerPickerDatabase(ConnectionString);
        return new DinnerPickerDbContext(options.Options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "database";
}
