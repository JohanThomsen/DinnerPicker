using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DinnerPicker.Tests;

/// <summary>What the pick tests share: a site on a database of its own, because a draw looks at every recipe there is.</summary>
internal static class PickRecipes
{
    public static WebApplicationFactory<Program> CreateSite(DatabaseFixture database) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Default", new NpgsqlConnectionStringBuilder(database.ConnectionString)
            {
                Database = $"pick_{Guid.NewGuid():N}",
            }.ConnectionString)
            .UseSetting("Database:MigrateOnStartup", "true"));

    public static async Task SeedAsync(this WebApplicationFactory<Program> site, IEnumerable<Recipe> recipes)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();
        db.Recipes.AddRange(recipes);
        await db.SaveChangesAsync();
    }

    public static IEnumerable<Recipe> Many(int count, string title, params string[] ingredients) =>
        Enumerable.Range(1, count).Select(i => New($"{title} {i}", ingredients));

    public static Recipe New(string title, params string[] ingredients)
    {
        var id = Guid.NewGuid().ToString();
        var recipe = new Recipe
        {
            Source = "hellofresh",
            SourceId = id,
            Slug = id,
            Url = $"https://example.com/{id}",
            Title = title,
            Image = $"https://example.com/{id}.jpg",
            Lang = "da",
            Kind = "dinner",
            IngredientsText = string.Join('\n', ingredients),
        };
        recipe.Ingredients.AddRange(ingredients.Select((text, position) =>
            new RecipeIngredient { Position = position, Text = text }));
        return recipe;
    }
}
