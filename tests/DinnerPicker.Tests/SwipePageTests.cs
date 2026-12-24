using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Pages.Pick;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

/// <summary>/pick/{code} as a browser goes through it.</summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class SwipePageTests(DatabaseFixture database) : IDisposable
{
    private const string Anna = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private readonly WebApplicationFactory<Program> _site = PickRecipes.CreateSite(database);

    [Fact]
    public async Task Someone_new_is_asked_for_a_name_once()
    {
        var code = await StartAsync(PickRecipes.Many(3, "Ret", "1 porre"));
        var browser = _site.CreateClient();

        var asked = await browser.GetStringAsync($"/pick/{code}");
        Assert.Contains("name=\"DisplayName\"", asked);
        Assert.DoesNotContain("id=\"swipe-card\"", asked);

        var joined = await JoinAsync(browser, code, "Bo");
        Assert.Contains("id=\"swipe-card\"", joined);
        // Pass and like take the bar's place.
        Assert.Contains("class=\"tab-bar", asked);
        Assert.DoesNotContain("class=\"tab-bar", joined);

        var reloaded = await browser.GetStringAsync($"/pick/{code}");
        Assert.DoesNotContain("name=\"DisplayName\"", reloaded);
        Assert.Contains("id=\"swipe-card\"", reloaded);
        Assert.Equal(["Anna", "Bo"], (await SessionAsync(code)).Participants.Select(p => p.DisplayName));
    }

    [Fact]
    public async Task Blank_name_is_asked_for_again()
    {
        var code = await StartAsync(PickRecipes.Many(3, "Ret", "1 porre"));

        var page = await JoinAsync(_site.CreateClient(), code, " ");

        Assert.Contains("Enter a name.", page);
        Assert.Single((await SessionAsync(code)).Participants);
    }

    [Fact]
    public async Task Card_shows_what_is_known_of_the_recipe()
    {
        var recipe = PickRecipes.New("Laks <i>med</i> ris", "500 g laks, i tern", "2 dl ris", "1 tsk salt");
        recipe.Url = "https://www.hellofresh.dk/recipes/laks";
        recipe.TotalTimeMinutes = 35;
        recipe.Nutrition = JsonDocument.Parse("""{"calories": "650 kcal"}""");
        var code = await StartAsync([recipe]);

        var page = await JoinAsync(_site.CreateClient(), code, "Bo");

        Assert.Contains($"src=\"{recipe.Image}\"", page);
        Assert.Contains("Laks &lt;i&gt;med&lt;/i&gt; ris</h2>", page);
        Assert.DoesNotContain("<i>med", page);
        Assert.Contains(">Laks, Ris</p>", page);
        Assert.Contains("35 min · ~650 kcal · HelloFresh", WebUtility.HtmlDecode(page));
        Assert.Contains(">1 of 1</p>", page);
    }

    [Fact]
    public async Task Buttons_are_outside_the_card_that_is_copied_when_it_flies_out()
    {
        var code = await StartAsync(PickRecipes.Many(4, "Ret", "1 porre"));

        var page = await JoinAsync(_site.CreateClient(), code, "Bo");

        var card = CardMarkup().Match(page).Value;
        Assert.Contains("data-field=\"title\"", card);
        Assert.DoesNotContain("<button", card);
        Assert.Contains("aria-label=\"Pass\"", page);
        Assert.Contains("aria-label=\"Like\"", page);
        Assert.Matches("id=\"swipe-undo\"[^>]* aria-disabled=\"true\"", page);
        Assert.Contains("--at: 1; --of: 4", page);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://img.hellofresh.com/f_auto,fl_lossy,h_640,q_auto,w_1200/")]
    public async Task Card_without_a_picture_shows_a_plate(string? image)
    {
        var recipe = PickRecipes.New("Ret", "1 porre");
        recipe.Image = image;
        var code = await StartAsync([recipe]);

        var page = await JoinAsync(_site.CreateClient(), code, "Bo");

        var card = CardMarkup().Match(page).Value;
        Assert.Contains("class=\"swipe-picture no-picture\"", card);
        Assert.DoesNotContain("<img", card);
        Assert.Null(Assert.Single(Cards(page)).Image);
    }

    [Fact]
    public async Task Picture_comes_in_the_size_the_card_needs()
    {
        var recipe = PickRecipes.New("Ret", "1 porre");
        recipe.Image = "https://img.hellofresh.com/f_auto,fl_lossy,h_640,q_auto,w_1200/image/ret.jpg";
        var code = await StartAsync([recipe]);

        var page = await JoinAsync(_site.CreateClient(), code, "Bo");

        // Without the height, which would squeeze the photo.
        var image = WebUtility.HtmlDecode(Image().Match(CardMarkup().Match(page).Value).Value);
        Assert.Contains(" src=\"https://img.hellofresh.com/f_auto,fl_lossy,q_auto,w_1200/image/ret.jpg\"", image);
        Assert.Contains("https://img.hellofresh.com/f_auto,fl_lossy,q_auto,w_800/image/ret.jpg 800w, ", image);
        Assert.Contains($" sizes=\"{SwipeCard.ImageSizes}\"", image);
        Assert.DoesNotContain("h_640", page);
        // pick-swipe.js makes the pictures after the first from these.
        Assert.Contains($"srcset=\"{Assert.Single(Cards(page)).ImageSet}\"", image);
        Assert.Contains($"data-sizes=\"{SwipeCard.ImageSizes}\"", WebUtility.HtmlDecode(page));
    }

    [Fact]
    public void Picture_that_comes_in_one_size_has_no_srcset()
    {
        const string image = "https://www.valdemarsro.dk/wp-content/2023/11/boef-lindstroem.jpg";
        var card = SwipeCard.From(new PickCard(1, "Ret", image, [], null, null, "https://www.valdemarsro.dk/ret/"), 1);

        Assert.Equal(image, card.Image);
        Assert.Null(card.ImageSet);
    }

    [Fact]
    public void Card_leaves_out_what_is_not_known()
    {
        var card = new PickCard(1, "Ret", null, [], null, null, "https://www.valdemarsro.dk/ret/");

        Assert.Equal("Valdemarsro", SwipeCard.From(card, 1).Facts);
    }

    [Fact]
    public async Task Swiping_every_card_ends_at_the_results()
    {
        var code = await StartAsync(PickRecipes.Many(4, "Ret", "1 porre"));
        var expected = (await SessionAsync(code)).Cards.Select(card => card.RecipeId).ToList();
        var browser = _site.CreateClient();
        var page = await JoinAsync(browser, code, "Bo");
        Assert.Equal(expected, Cards(page).Select(card => card.RecipeId));

        // Reloads after each swipe, so this also checks that people continue where they were.
        for (var swiped = 0; swiped < expected.Count; swiped++)
        {
            var card = Cards(page)[0];
            Assert.Equal(expected[swiped], card.RecipeId);
            Assert.Contains($">{swiped + 1} of 4</p>", page);
            Assert.Contains($"{card.Title}</h2>", page);
            // Where pick-swipe.js goes once the last swipe is saved. Until then it shows "Saving…".
            Assert.Contains($"data-results=\"/pick/{code}/results\"", page);
            Assert.Matches("id=\"swipe-saving\"[^>]* hidden", page);

            var response = await browser.PostAsJsonAsync(
                $"/pick/{code}/swipes", new { recipeId = card.RecipeId, liked = swiped % 2 == 0 });
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            page = await browser.GetStringAsync($"/pick/{code}");
        }

        Assert.DoesNotContain("id=\"swipe-card\"", page);
        Assert.Contains("<h1>Results</h1>", page);
        Assert.Contains("Done, liked 2 of 4", page);
        Assert.Contains($"value=\"http://localhost/pick/{code}\"", page);
        var bo = (await SessionAsync(code)).Participants[1];
        Assert.Equal([true, false, true, false], expected.Select(id => bo.Swipes[id]));
    }

    [Fact]
    public async Task Only_someone_with_nothing_left_to_swipe_is_redirected_to_the_results()
    {
        var code = await StartAsync(PickRecipes.Many(1, "Ret", "1 porre"));
        var anna = _site.CreateClient(new() { AllowAutoRedirect = false });
        anna.DefaultRequestHeaders.Add("Cookie", $"{PickIdentity.CookieName}={Anna}");
        var card = Assert.Single(Cards(await anna.GetStringAsync($"/pick/{code}")));

        // The last swipe is refused, so its card is still there to try again.
        var refused = await anna.PostAsJsonAsync($"/pick/{code}/swipes", new { recipeId = 0, liked = true });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(card.RecipeId, Assert.Single(Cards(await anna.GetStringAsync($"/pick/{code}"))).RecipeId);

        var saved = await anna.PostAsJsonAsync($"/pick/{code}/swipes", new { recipeId = card.RecipeId, liked = true });
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        var done = await anna.GetAsync($"/pick/{code}");
        Assert.Equal(HttpStatusCode.Redirect, done.StatusCode);
        Assert.Equal($"/pick/{code}/results", done.Headers.Location!.OriginalString);

        // Someone new still gets the name form.
        Assert.Contains("name=\"DisplayName\"", await _site.CreateClient().GetStringAsync($"/pick/{code}"));
    }

    [Fact]
    public async Task Joining_an_unknown_session_is_not_found()
    {
        var code = await StartAsync(PickRecipes.Many(1, "Ret", "1 porre"));
        var browser = _site.CreateClient();
        var token = Token(await browser.GetStringAsync($"/pick/{code}"));

        var response = await PostNameAsync(browser, "nosuch22", "Bo", token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public void Dispose() => _site.Dispose();

    /// <summary>A session that Anna started, in another browser.</summary>
    private async Task<string> StartAsync(IEnumerable<Recipe> recipes)
    {
        await _site.SeedAsync(recipes);
        using var scope = _site.Services.CreateScope();
        var code = await scope.ServiceProvider.GetRequiredService<PickSessionService>()
            .CreateAsync(new PickFilter([], []), 25, PickerKey.Guest(Anna), "Anna");
        return code!;
    }

    private async Task<PickSessionDetails> SessionAsync(string code)
    {
        using var scope = _site.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<PickSessionService>().GetAsync(code))!;
    }

    /// <summary>Fills in the name and returns the page that follows.</summary>
    private static async Task<string> JoinAsync(HttpClient browser, string code, string name)
    {
        var token = Token(await browser.GetStringAsync($"/pick/{code}"));
        var response = await PostNameAsync(browser, code, name, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    private static Task<HttpResponseMessage> PostNameAsync(HttpClient browser, string code, string name, string token) =>
        browser.PostAsync($"/pick/{code}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["DisplayName"] = name,
            ["__RequestVerificationToken"] = token,
        }));

    /// <summary>The cards that pick-swipe.js gets.</summary>
    private static List<SwipeCard> Cards(string page) =>
        JsonSerializer.Deserialize<List<SwipeCard>>(CardData().Match(page).Groups[1].Value, JsonSerializerOptions.Web)!;

    private static string Token(string page) => AntiforgeryToken().Match(page).Groups[1].Value;

    [GeneratedRegex("<script type=\"application/json\" id=\"swipe-cards\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex CardData();

    [GeneratedRegex("<article.*?</article>", RegexOptions.Singleline)]
    private static partial Regex CardMarkup();

    [GeneratedRegex("<img[^>]*>")]
    private static partial Regex Image();

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
