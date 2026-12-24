using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DinnerPicker.Data;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed partial class PickResultsTests(DatabaseFixture database) : IDisposable
{
    private const string Anna = "0123456789abcdef0123456789abcdef";
    private const string Bo = "fedcba9876543210fedcba9876543210";
    private const string Stranger = "ffffffffffffffffffffffffffffffff";

    private readonly WebApplicationFactory<Program> _site = PickRecipes.CreateSite(database);

    [Fact]
    public async Task Joining_by_link_makes_one_participant_per_browser()
    {
        var (code, _) = await StartAsync(joinBo: false);
        var browser = _site.CreateClient(new() { AllowAutoRedirect = false });
        var results = $"/pick/{code}/results";

        var invitation = await browser.GetStringAsync(results);
        Assert.Contains("Your name", invitation);
        Assert.DoesNotContain("Still swiping", invitation);
        Assert.Single(await PeopleAsync(code));

        for (var i = 0; i < 2; i++)
        {
            var joined = await PostAsync(browser, invitation, $"{results}?handler=Join", ("name", "Bo"));
            Assert.Equal(HttpStatusCode.Redirect, joined.StatusCode);
            Assert.Equal($"/pick/{code}", joined.Headers.Location!.OriginalString);
        }

        Assert.Equal(["Anna", "Bo"], (await PeopleAsync(code)).Select(person => person.DisplayName));
        var page = await browser.GetStringAsync(results);
        Assert.Contains("<h2>Bo (you)</h2>", page);
        Assert.DoesNotContain("Your name", page);

        var other = _site.CreateClient(new() { AllowAutoRedirect = false });
        await PostAsync(other, await other.GetStringAsync(results), $"{results}?handler=Join", ("name", "Carl"));
        Assert.Equal(["Anna", "Bo", "Carl"], (await PeopleAsync(code)).Select(person => person.DisplayName));
    }

    [Fact]
    public async Task Page_shows_what_each_person_liked()
    {
        var (code, recipes) = await StartAsync();
        await SwipeAsync(code, Anna, (recipes[0], true), (recipes[1], true), (recipes[2], false));
        await SwipeAsync(code, Bo, (recipes[0], true));

        var page = await Browser(Anna).GetStringAsync($"/pick/{code}/results");

        Assert.Contains($"value=\"http://localhost/pick/{code}\"", page);
        Assert.Matches("<label class=\"switch\">\\s*<input id=\"only-one\" type=\"checkbox\"", page);
        var sections = Section().Matches(page).Select(match => match.Value).ToList();
        Assert.Equal(2, sections.Count);
        Assert.Contains("Done, liked 2 of 3", sections[0]);
        Assert.Contains("Still swiping: 1 of 3", sections[1]);

        // Both liked the first recipe, only Anna the second.
        Assert.Equal(2, Regex.Count(sections[0], "<li"));
        Assert.Single(Regex.Matches(sections[0], "one-liker"));
        Assert.Single(Regex.Matches(sections[0], "#icon-heart\" /></svg>Everyone liked this"));
        Assert.DoesNotContain("one-liker", sections[1]);
        Assert.Single(Regex.Matches(sections[1], "Everyone liked this"));
        Assert.Contains("Nothing that only Bo liked", sections[1]);
    }

    [Fact]
    public async Task Page_says_how_a_recipe_does_in_all_sessions()
    {
        var (code, recipes) = await StartAsync();
        var other = await SessionsAsync(sessions =>
            sessions.CreateAsync(new PickFilter([], []), 25, PickerKey.Guest(Stranger), "Carl"));
        await SwipeAsync(other!, Stranger, (recipes[0], false), (recipes[0], true), (recipes[1], true));
        await SwipeAsync(code, Anna, (recipes[0], true));

        var page = await Browser(Anna).GetStringAsync($"/pick/{code}/results");

        // Anna's only like. The other session's recipes are not on her page.
        Assert.Single(Regex.Matches(page, "Liked "));
        Assert.Contains("Liked 2 of 3 swipes overall<", page);
    }

    [Fact]
    public async Task Json_says_where_the_session_stands()
    {
        var (code, recipes) = await StartAsync();
        await SwipeAsync(code, Anna, (recipes[0], true), (recipes[1], true), (recipes[2], false));
        await SwipeAsync(code, Bo, (recipes[0], true));

        var state = await StateAsync(code);

        Assert.Equal(3, state.GetProperty("cardCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, state.GetProperty("chosenRecipeId").ValueKind);
        Assert.Equal([recipes[1]], Ids(state.GetProperty("onlyOneLiked")));
        Assert.Equal([recipes[0]], Ids(state.GetProperty("everyoneLiked")));
        Assert.False(state.GetProperty("settled").GetBoolean());
        var people = state.GetProperty("people");
        Assert.True(people[0].GetProperty("done").GetBoolean());
        Assert.Equal([recipes[0], recipes[1]], Ids(people[0].GetProperty("liked")));
        Assert.Equal("Bo", people[1].GetProperty("name").GetString());
        Assert.Equal(1, people[1].GetProperty("swiped").GetInt32());
        Assert.False(people[1].GetProperty("done").GetBoolean());
        Assert.DoesNotContain(Bo, state.GetRawText());

        await SwipeAsync(code, Bo, (recipes[1], false), (recipes[2], false));
        await ChooseAsync(code, Anna, recipes[0]);
        Assert.True((await StateAsync(code)).GetProperty("settled").GetBoolean());
    }

    [Fact]
    public async Task Json_is_for_participants()
    {
        var (code, _) = await StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await Browser(Stranger).GetAsync($"/pick/{code}/results.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Browser(Anna).GetAsync("/pick/nosuch22/results.json")).StatusCode);
    }

    [Fact]
    public async Task Alone_nothing_is_liked_by_everyone_and_there_is_no_toggle()
    {
        var (code, recipes) = await StartAsync(joinBo: false);
        await SwipeAsync(code, Anna, (recipes[0], true));

        var page = await Browser(Anna).GetStringAsync($"/pick/{code}/results");

        Assert.Contains("Choose this", page);
        Assert.DoesNotContain("Everyone liked this", page);
        Assert.DoesNotContain("id=\"only-one\"", page);
    }

    [Fact]
    public async Task Creator_chooses_and_everyone_sees_it()
    {
        var (code, recipes) = await StartAsync();
        await SwipeAsync(code, Anna, (recipes[0], true), (recipes[1], true));

        Assert.Equal(HttpStatusCode.Redirect, (await ChooseAsync(code, Anna, recipes[0])).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await ChooseAsync(code, Anna, recipes[1])).StatusCode);
        // Still shown after nobody likes it any more.
        await SwipeAsync(code, Anna, (recipes[1], false));

        var (title, url) = await RecipeAsync(recipes[1]);
        foreach (var token in new[] { Anna, Bo, Stranger })
        {
            var page = await Browser(token).GetStringAsync($"/pick/{code}/results");
            var chosen = Assert.Single(Section().Matches(page), match => match.Value.Contains("Dinner is chosen")).Value;
            Assert.Contains(title, chosen);
            Assert.Contains($"href=\"{url}\"", chosen);
            // Dinner comes first, then the link to share or, for a stranger, the way to join.
            Assert.True(page.IndexOf("Dinner is chosen") < page.IndexOf(token == Stranger ? "id=\"name\"" : "id=\"share-link\""));
        }
    }

    [Fact]
    public async Task What_can_have_focus_in_the_refreshed_parts_has_an_id()
    {
        var (code, recipes) = await StartAsync();
        await SwipeAsync(code, Anna, (recipes[0], true), (recipes[1], true));
        await SwipeAsync(code, Bo, (recipes[0], true));
        await ChooseAsync(code, Anna, recipes[0]);

        var page = await Browser(Anna).GetStringAsync($"/pick/{code}/results");

        // pick-results.js puts the focus back by it.
        var elements = Section().Matches(page).SelectMany(section => Regex.Matches(section.Value, "<(a|button) [^>]*>")).ToList();
        Assert.Equal(10, elements.Count); // Open the recipe, Keep swiping, three titles, one Choose this and four hearts.
        Assert.All(elements, element => Assert.Contains(" id=\"", element.Value));
    }

    [Fact]
    public async Task Others_cannot_choose()
    {
        var (code, recipes) = await StartAsync();
        await SwipeAsync(code, Bo, (recipes[0], true));

        Assert.DoesNotContain("Choose this", await Browser(Bo).GetStringAsync($"/pick/{code}/results"));
        Assert.Equal(HttpStatusCode.Forbidden, (await ChooseAsync(code, Bo, recipes[0])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ChooseAsync(code, Anna, 0)).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await StateAsync(code)).GetProperty("chosenRecipeId").ValueKind);
    }

    public void Dispose() => _site.Dispose();

    /// <summary>A session of three recipes that Anna started, and that Bo joined.</summary>
    private async Task<(string Code, IReadOnlyList<long> Recipes)> StartAsync(bool joinBo = true)
    {
        await _site.SeedAsync(PickRecipes.Many(3, "Ret", "1 porre"));
        return await SessionsAsync(async sessions =>
        {
            var code = (await sessions.CreateAsync(new PickFilter([], []), 25, PickerKey.Guest(Anna), "Anna"))!;
            if (joinBo)
            {
                await sessions.JoinAsync(code, PickerKey.Guest(Bo), "Bo");
            }

            return (code, (IReadOnlyList<long>)[.. (await sessions.GetAsync(code))!.Cards.Select(card => card.RecipeId)]);
        });
    }

    private Task<IReadOnlyList<PickPerson>> PeopleAsync(string code) =>
        SessionsAsync(async sessions => (await sessions.GetAsync(code))!.Participants);

    private Task SwipeAsync(string code, string token, params (long Recipe, bool Liked)[] swipes) =>
        SessionsAsync(async sessions =>
        {
            foreach (var (recipe, liked) in swipes)
            {
                Assert.Equal(PickOutcome.Done, await sessions.SwipeAsync(code, PickerKey.Guest(token), recipe, liked));
            }

            return true;
        });

    private async Task<T> SessionsAsync<T>(Func<PickSessionService, Task<T>> use)
    {
        await using var scope = _site.Services.CreateAsyncScope();
        return await use(scope.ServiceProvider.GetRequiredService<PickSessionService>());
    }

    private async Task<(string Title, string Url)> RecipeAsync(long id)
    {
        await using var scope = _site.Services.CreateAsyncScope();
        var recipe = await scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>().Recipes.SingleAsync(r => r.Id == id);
        return (recipe.Title, recipe.Url);
    }

    private async Task<JsonElement> StateAsync(string code) =>
        JsonDocument.Parse(await Browser(Anna).GetStringAsync($"/pick/{code}/results.json")).RootElement;

    private static IEnumerable<long> Ids(JsonElement ids) => ids.EnumerateArray().Select(id => id.GetInt64());

    /// <summary>The anti-forgery token comes from the invitation, since only the creator's page has the form.</summary>
    private async Task<HttpResponseMessage> ChooseAsync(string code, string token, long recipe)
    {
        var results = $"/pick/{code}/results";
        var invitation = await Browser(Stranger).GetAsync(results);
        var antiforgeryCookie = invitation.Headers.GetValues("Set-Cookie").Single(c => c.Contains("Antiforgery")).Split(';')[0];
        var browser = _site.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });
        browser.DefaultRequestHeaders.Add("Cookie", $"{PickIdentity.CookieName}={token}; {antiforgeryCookie}");
        return await PostAsync(
            browser, await invitation.Content.ReadAsStringAsync(), $"{results}?handler=Choose", ("recipeId", $"{recipe}"));
    }

    private HttpClient Browser(string token)
    {
        var browser = _site.CreateClient(new() { HandleCookies = false });
        browser.DefaultRequestHeaders.Add("Cookie", $"{PickIdentity.CookieName}={token}");
        return browser;
    }

    private static Task<HttpResponseMessage> PostAsync(
        HttpClient browser, string page, string action, params (string Name, string Value)[] fields) =>
        browser.PostAsync(action, new FormUrlEncodedContent(fields
            .Append(("__RequestVerificationToken", AntiforgeryToken().Match(page).Groups[1].Value))
            .Select(field => KeyValuePair.Create(field.Item1, field.Item2))));

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();

    [GeneratedRegex("<section.*?</section>", RegexOptions.Singleline)]
    private static partial Regex Section();
}
