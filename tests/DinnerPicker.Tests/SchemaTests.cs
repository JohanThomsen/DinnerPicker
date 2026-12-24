using System.Text.Json;
using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public class SchemaTests(DatabaseFixture database)
{
    [Fact]
    public async Task Migrations_apply_to_a_fresh_database_and_match_the_model()
    {
        await using var db = database.CreateContext();

        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Recipe_round_trips_and_is_found_by_an_inflected_word()
    {
        var recipe = NewRecipe();
        recipe.Nutrition = JsonDocument.Parse("""{"calories": "473 kcal"}""");
        recipe.Keywords = ["Græsk"];
        recipe.IngredientsText = "500 g Kartofler\n1 stk Løg";
        recipe.Ingredients.Add(new RecipeIngredient { Position = 0, Text = "500 g Kartofler" });
        recipe.Ingredients.Add(new RecipeIngredient { Position = 1, GroupName = "Til servering", Text = "1 stk Løg" });
        await using (var db = database.CreateContext())
        {
            db.Recipes.Add(recipe);
            await db.SaveChangesAsync();
        }

        await using var read = database.CreateContext();
        var found = await read.Recipes
            .Include(r => r.Ingredients.OrderBy(i => i.Position))
            .SingleAsync(r => r.Id == recipe.Id
                && r.Keywords.Contains("Græsk")
                && r.SearchVector.Matches(EF.Functions.WebSearchToTsQuery(DinnerPickerDbContext.SearchConfig, "kartoffel OR kartoflerne")));

        Assert.Equal("473 kcal", found.Nutrition!.RootElement.GetProperty("calories").GetString());
        Assert.Equal([null, "Til servering"], found.Ingredients.Select(i => i.GroupName));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Rating_outside_one_to_five_stars_is_refused(short stars)
    {
        await using var db = database.CreateContext();
        var user = new ApplicationUser { UserName = Guid.NewGuid().ToString() };
        db.Ratings.Add(new Rating { UserId = user.Id, User = user, Recipe = NewRecipe(), Stars = stars });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("ck_ratings_stars", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }

    [Fact]
    public async Task Pick_session_from_before_the_choice_asked_for_25_recipes()
    {
        var options = new DbContextOptionsBuilder<DinnerPickerDbContext>();
        options.UseDinnerPickerDatabase(new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = $"schema_{Guid.NewGuid():N}",
        }.ConnectionString);
        await using var db = new DinnerPickerDbContext(options.Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("AddPickSessions");
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO pick_sessions (code, included_types, excluded_types) VALUES ('before22', '{{}}', '{{}}')");

        await migrator.MigrateAsync();

        Assert.Equal(25, (await db.PickSessions.SingleAsync()).RecipeCount);
    }

    private static Recipe NewRecipe() => new()
    {
        Source = "test",
        SourceId = Guid.NewGuid().ToString(),
        Slug = "test",
        Url = "https://example.com/test",
        Title = "Test",
        Lang = "da",
        Kind = "dinner",
    };
}
