using System.Net;
using System.Text.RegularExpressions;
using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DinnerPicker.Tests;

/// <summary>Each test gets a site on a database of its own, because the list shows every recipe there is.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class RecipesPageTests(DatabaseFixture database) : IDisposable
{
    private readonly WebApplicationFactory<Program> _site = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Default", new NpgsqlConnectionStringBuilder(database.ConnectionString)
            {
                Database = $"recipes_{Guid.NewGuid():N}",
            }.ConnectionString)
            .UseSetting("Database:MigrateOnStartup", "true"));

    [Theory]
    [InlineData("/recipes")]
    [InlineData("/recipes?q=kylling")]
    public async Task Without_recipes_the_list_says_so(string path)
    {
        Assert.Contains("No recipes imported yet, see README", await GetAsync(path));
    }

    [Fact]
    public async Task List_shows_title_source_image_time_and_link()
    {
        var recipe = NewRecipe("Græsk gryde");
        recipe.Image = "https://example.com/gryde.jpg";
        recipe.TotalTimeMinutes = 35;
        await SeedAsync(recipe, NewRecipe("Uden billede og tid"));

        var page = await GetAsync("/recipes");

        Assert.Contains("2 recipes", page);
        Assert.Contains("Græsk gryde", page);
        Assert.Contains("Uden billede og tid", page);
        Assert.Contains("HelloFresh", page);
        Assert.Contains("35 min", page);
        Assert.Contains($"href=\"{recipe.Url}\"", page);
        Assert.Contains("src=\"https://example.com/gryde.jpg\"", page);
    }

    [Fact]
    public async Task Tiles_load_pictures_late_and_keep_their_place()
    {
        var recipe = NewRecipe("Græsk gryde");
        recipe.Image = "https://example.com/gryde.jpg";
        var nameless = NewRecipe("Uden filnavn");
        nameless.Image = "https://img.hellofresh.com/f_auto,fl_lossy,h_640,q_auto,w_1200/";
        await SeedAsync(recipe, NewRecipe("Uden billede"), nameless);

        var page = await GetAsync("/recipes");

        Assert.Equal(3, Regex.Count(page, "<li class=\"tile\">"));
        var picture = Assert.Single(Regex.Matches(page, "<img class=\"picture\"[^>]*>")).Value;
        Assert.Contains("width=\"600\" height=\"400\"", picture);
        Assert.Contains("loading=\"lazy\"", picture);
        Assert.Matches("(?s)class=\"picture no-picture\"((?!<li).)*Uden billede</a>", page);
        Assert.Matches("(?s)class=\"picture no-picture\"((?!<li).)*Uden filnavn</a>", page);
    }

    [Fact]
    public async Task List_says_how_a_recipe_does_only_once_it_was_swiped()
    {
        var popular = NewRecipe("Græsk gryde");
        var once = NewRecipe("Suppe");
        await SeedAsync(popular, once, NewRecipe("Aldrig vist"));
        Assert.DoesNotContain("Liked", await GetAsync("/recipes"));

        await using (var scope = _site.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();
            db.SwipeEvents.AddRange(
                NewSwipe(popular, true), NewSwipe(popular, false), NewSwipe(popular, true), NewSwipe(once, false));
            await db.SaveChangesAsync();
        }

        var page = await GetAsync("/recipes");
        Assert.Equal(2, Regex.Count(page, "Liked"));
        Assert.Matches("(?s)Græsk gryde</a>((?!<li).)*Liked 2 of 3 swipes overall<", page);
        Assert.Matches("(?s)Suppe</a>((?!<li).)*Liked 0 of 1 swipe overall<", page);

        static SwipeEvent NewSwipe(Recipe recipe, bool liked) =>
            new() { RecipeId = recipe.Id, Liked = liked, SwipedAt = DateTimeOffset.UtcNow };
    }

    [Theory]
    [InlineData("kylling", "Kyllingesuppe")] // part of a compound word
    [InlineData("tærten", "Tærte med porrer")] // another ending of the same word
    [InlineData("porre", "Tærte med porrer")]
    [InlineData("100%", "100% rugbrød")] // not a wildcard
    public async Task Search_filters_the_list(string search, string expected)
    {
        string[] titles = ["Kyllingesuppe", "Tærte med porrer", "100% rugbrød", "1000 små boller"];
        await SeedAsync([.. titles.Select(NewRecipe)]);

        var page = await GetAsync($"/recipes?q={Uri.EscapeDataString(search)}");

        Assert.Equal([expected], titles.Where(title => page.Contains(title)));
    }

    [Fact]
    public async Task List_asks_hellofresh_for_an_image_the_size_of_a_tile()
    {
        var recipe = NewRecipe("Græsk gryde");
        recipe.Image = "https://img.hellofresh.com/f_auto,fl_lossy,h_640,q_auto,w_1200/hellofresh_s3/image/gryde.jpg";
        await SeedAsync(recipe);

        Assert.Contains(
            "src=\"https://img.hellofresh.com/f_auto,fl_lossy,q_auto,w_600/hellofresh_s3/image/gryde.jpg\"",
            await GetAsync("/recipes"));
    }

    [Fact]
    public async Task List_is_in_danish_alphabetical_order()
    {
        string[] titles = ["Bøf", "Zucchinisuppe", "Æbleflæsk", "Ørred", "Åben sandwich"];
        await SeedAsync([.. titles.Reverse().Select(NewRecipe)]);

        var page = await GetAsync("/recipes");

        Assert.Equal(titles, titles.OrderBy(title => page.IndexOf(title, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("lasagne")]
    [InlineData("\0lasagne")]
    public async Task Search_without_a_match_says_so(string search)
    {
        await SeedAsync(NewRecipe("Kyllingesuppe"));

        Assert.Contains("No recipes match “lasagne”", await GetAsync($"/recipes?q={Uri.EscapeDataString(search)}"));
    }

    [Fact]
    public async Task List_is_split_into_pages_that_keep_the_search()
    {
        await SeedAsync([.. Enumerable.Range(1, 31).Select(i => NewRecipe($"Suppe {i:00}"))]);

        var first = await GetAsync("/recipes?q=suppe");
        Assert.Contains("Suppe 30", first);
        Assert.DoesNotContain("Suppe 31", first);
        Assert.Contains("href=\"/recipes?q=suppe&p=2\"", first);

        var second = await GetAsync("/recipes?q=suppe&p=2");
        Assert.Contains("Suppe 31", second);
        Assert.DoesNotContain("Suppe 30", second);
    }

    [Theory]
    [InlineData("0", "Page 1 of 2")]
    [InlineData("nonsense", "Page 1 of 2")]
    [InlineData("2147483647", "Page 2 of 2")]
    public async Task Page_number_outside_the_list_shows_the_nearest_page(string number, string expected)
    {
        await SeedAsync([.. Enumerable.Range(1, 31).Select(i => NewRecipe($"Suppe {i:00}"))]);

        Assert.Contains(expected, await GetAsync($"/recipes?p={number}"));
    }

    [Fact]
    public async Task Landing_page_leads_to_the_recipes_and_the_account_pages()
    {
        var page = await GetAsync("/");

        Assert.Contains("href=\"/recipes\"", page);
        Assert.Contains("href=\"/Identity/Account/Register\"", page);
        Assert.Contains("href=\"/Identity/Account/Login\"", page);
    }

    public void Dispose() => _site.Dispose();

    private async Task<string> GetAsync(string path)
    {
        var response = await _site.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    private async Task SeedAsync(params Recipe[] recipes)
    {
        await using var scope = _site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();
        db.Recipes.AddRange(recipes);
        await db.SaveChangesAsync();
    }

    private static Recipe NewRecipe(string title)
    {
        var id = Guid.NewGuid().ToString();
        return new Recipe
        {
            Source = "hellofresh",
            SourceId = id,
            Slug = id,
            Url = $"https://example.com/{id}",
            Title = title,
            Lang = "da",
            Kind = "dinner",
        };
    }
}
