using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DinnerPicker.Data;
using DinnerPicker.Data.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed partial class FavouriteTests(DatabaseFixture database) : IDisposable
{
    private const string Page = "/profile/favourites";

    private readonly WebApplicationFactory<Program> _site = PickRecipes.CreateSite(database);

    [Fact]
    public async Task Endpoint_toggles_and_answers_the_new_state()
    {
        var recipe = (await SeedAsync("Suppe"))[0];
        var browser = await LoggedInAsync();

        Assert.True(await ToggleAsync());
        Assert.Contains("Suppe", await browser.GetStringAsync(Page));
        Assert.False(await ToggleAsync());
        Assert.DoesNotContain("Suppe", await browser.GetStringAsync(Page));

        async Task<bool> ToggleAsync()
        {
            var response = await PostAsync(browser, recipe, json: true);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return answer.RootElement.GetProperty("favourite").GetBoolean();
        }
    }

    [Fact]
    public async Task Form_on_the_recipe_list_adds_and_removes_and_comes_back()
    {
        var recipe = (await SeedAsync("Suppe", "Gryde"))[0];
        var browser = await LoggedInAsync();

        foreach (var (pressed, label) in new[] { ("false", "Add to"), ("true", "Remove from"), ("false", "Add to") })
        {
            var form = HeartForm(await browser.GetStringAsync("/recipes?q=suppe"), recipe);
            Assert.Contains($"aria-pressed=\"{pressed}\"", form);
            Assert.Contains($"aria-label=\"{label} favourites: Suppe\"", form);
            var response = await PostAsync(browser, recipe, fields: Fields(form));

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal($"/recipes?q=suppe#favourite-{recipe}", response.Headers.Location!.OriginalString);
        }
    }

    [Fact]
    public async Task Page_that_is_behind_does_not_do_the_opposite_of_its_heart()
    {
        var recipe = (await SeedAsync("Suppe"))[0];
        var browser = await LoggedInAsync();
        var add = Fields(HeartForm(await browser.GetStringAsync("/recipes"), recipe));

        await PostAsync(browser, recipe, fields: add);
        await PostAsync(browser, recipe, fields: add);

        Assert.Contains("Suppe", await browser.GetStringAsync(Page));
    }

    [Fact]
    public async Task Guest_is_sent_to_log_in_and_back()
    {
        var recipe = (await SeedAsync("Suppe"))[0];
        var guest = Browser();

        var heart = Regex.Match(await guest.GetStringAsync("/recipes?q=suppe"), "<a [^>]*class=\"favourite\"[^>]*>").Value;
        Assert.Contains(
            $"href=\"/Identity/Account/Login?ReturnUrl=%2Frecipes%3Fq%3Dsuppe%23favourite-{recipe}\"", heart);

        var page = await guest.GetAsync(Page);
        Assert.Equal("/Identity/Account/Login?ReturnUrl=%2Fprofile%2Ffavourites", page.Headers.Location!.PathAndQuery);

        // A page from before they logged out.
        var post = await PostAsync(guest, recipe, fields: [("returnUrl", "/recipes")]);
        Assert.Equal("/Identity/Account/Login?ReturnUrl=%2Frecipes", post.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync(guest, recipe, json: true)).StatusCode);
        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task Post_is_refused_without_a_token_or_a_recipe_and_never_leaves_the_site()
    {
        var recipe = (await SeedAsync("Suppe"))[0];
        var browser = await LoggedInAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync($"/favourites/{recipe}", null)).StatusCode);
        Assert.Equal(0, await CountAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(browser, 0)).StatusCode);

        var away = await PostAsync(browser, recipe, fields: [("returnUrl", "https://example.com/")]);
        Assert.Equal(Page, away.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Page_lists_the_visitors_own_favourites_newest_first()
    {
        var recipes = await SeedAsync("Suppe", "Gryde", "Tærte", "Bøf");
        var browser = await LoggedInAsync();
        var other = await LoggedInAsync();
        Assert.Contains("No favourites yet", await browser.GetStringAsync(Page));
        Assert.Matches("class=\"empty\">[^<]*<a href=\"/recipes\"", await browser.GetStringAsync(Page));

        await PostAsync(browser, recipes[1]);
        await PostAsync(browser, recipes[0]);
        await PostAsync(browser, recipes[2]);
        await PostAsync(other, recipes[3]);
        Assert.Equal(["Tærte", "Suppe", "Gryde"], await TitlesAsync());

        var form = HeartForm(await browser.GetStringAsync(Page), recipes[0]);
        Assert.Contains("aria-pressed=\"true\"", form);
        await PostAsync(browser, recipes[0], fields: Fields(form));
        Assert.Equal(["Tærte", "Gryde"], await TitlesAsync());

        async Task<IEnumerable<string>> TitlesAsync() => Regex
            .Matches(WebUtility.HtmlDecode(await browser.GetStringAsync(Page)), "lang=\"da\">([^<]*)</a>")
            .Select(match => match.Groups[1].Value);
    }

    [Fact]
    public async Task Results_have_a_heart_on_each_recipe()
    {
        var recipes = await SeedAsync("Suppe", "Gryde");
        var browser = await LoggedInAsync();

        string code;
        await using (var scope = _site.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();
            var sessions = scope.ServiceProvider.GetRequiredService<PickSessionService>();
            var anna = PickerKey.User((await db.Users.SingleAsync()).Id);
            code = (await sessions.CreateAsync(new PickFilter([], []), 25, anna, "Anna"))!;
            await sessions.SwipeAsync(code, anna, recipes[0], true);
            await sessions.SwipeAsync(code, anna, recipes[1], true);
            await sessions.ChooseAsync(code, recipes[0], anna);
        }

        await PostAsync(browser, recipes[0]);
        var page = await browser.GetStringAsync($"/pick/{code}/results");

        // The first is there twice: as the chosen dinner and in the list.
        var hearts = Regex.Matches(page, "<button [^>]*class=\"favourite\"[^>]*>").Select(match => match.Value).ToList();
        Assert.Equal(3, hearts.Count);
        Assert.All(hearts, heart => Assert.Contains(
            heart.Contains($"data-recipe=\"{recipes[0]}\"") ? "aria-pressed=\"true\"" : "aria-pressed=\"false\"", heart));

        var guest = await Browser().GetStringAsync($"/pick/{code}/results");
        Assert.Contains($"ReturnUrl=%2Fpick%2F{code}%2Fresults%23favourite-chosen\"", guest);
    }

    public void Dispose() => _site.Dispose();

    private HttpClient Browser() => _site.CreateClient(new() { AllowAutoRedirect = false });

    private async Task<HttpClient> LoggedInAsync()
    {
        const string register = "/Identity/Account/Register";
        const string password = "Dinner-4-two";
        var browser = Browser();
        var response = await browser.PostAsync(register, new FormUrlEncodedContent(
        [
            new("Input.Email", $"cook-{Guid.NewGuid():N}@example.com"),
            new("Input.Password", password),
            new("Input.ConfirmPassword", password),
            new("__RequestVerificationToken", Token(await browser.GetStringAsync(register))),
        ]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return browser;
    }

    private async Task<long[]> SeedAsync(params string[] titles)
    {
        var recipes = titles.Select(title => PickRecipes.New(title, "1 porre")).ToArray();
        await _site.SeedAsync(recipes);
        return [.. recipes.Select(recipe => recipe.Id)];
    }

    private async Task<int> CountAsync()
    {
        await using var scope = _site.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>().Favourites.CountAsync();
    }

    /// <summary>Posts a heart's form. Without fields it is only the anti-forgery token, which toggles.</summary>
    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient browser, long recipe, bool json = false, (string, string)[]? fields = null)
    {
        fields ??= [];
        if (!fields.Any(field => field.Item1 == "__RequestVerificationToken"))
        {
            // Every page with the log out button has one, and the log in page.
            var page = await browser.GetAsync("/Identity/Account/Manage/ChangePassword");
            var html = page.StatusCode == HttpStatusCode.OK
                ? await page.Content.ReadAsStringAsync()
                : await browser.GetStringAsync("/Identity/Account/Login");
            fields = [.. fields, ("__RequestVerificationToken", Token(html))];
        }

        var request = new HttpRequestMessage(HttpMethod.Post, $"/favourites/{recipe}")
        {
            Content = new FormUrlEncodedContent(fields.Select(field => KeyValuePair.Create(field.Item1, field.Item2))),
        };
        if (json)
        {
            request.Headers.Accept.ParseAdd("application/json");
        }

        return await browser.SendAsync(request);
    }

    private static string HeartForm(string page, long recipe) =>
        Regex.Match(page, $"<form [^>]*action=\"/favourites/{recipe}\".*?</form>", RegexOptions.Singleline).Value;

    private static (string, string)[] Fields(string form) =>
        [.. HiddenInput().Matches(form).Select(match =>
            (match.Groups[1].Value, WebUtility.HtmlDecode(match.Groups[2].Value)))];

    private static string Token(string page) =>
        Fields(page).First(field => field.Item1 == "__RequestVerificationToken").Item2;

    [GeneratedRegex("<input (?=[^>]*type=\"hidden\")[^>]*name=\"([^\"]+)\"[^>]*value=\"([^\"]*)\"")]
    private static partial Regex HiddenInput();
}
