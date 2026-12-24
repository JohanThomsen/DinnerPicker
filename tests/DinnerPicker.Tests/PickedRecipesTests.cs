using System.Net;
using System.Text.RegularExpressions;
using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

/// <summary>The dinners chosen in a session, kept for its logged-in participants and shown in their profile.</summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class PickedRecipesTests : IDisposable
{
    private const string Page = "/profile/picked";
    private const string Register = "/Identity/Account/Register";

    private readonly WebApplicationFactory<Program> _site;
    private readonly IServiceScope _scope;
    private readonly DinnerPickerDbContext _db;
    private readonly PickSessionService _sessions;

    public PickedRecipesTests(DatabaseFixture database)
    {
        _site = PickRecipes.CreateSite(database);
        _scope = _site.Services.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();
        _sessions = _scope.ServiceProvider.GetRequiredService<PickSessionService>();
    }

    [Fact]
    public async Task Choice_is_kept_for_logged_in_participants_and_not_for_guests()
    {
        var (anna, bo) = (await UserAsync("anna"), await UserAsync("bo"));
        var (code, recipes) = await StartAsync(anna, bo);

        Assert.Equal(PickOutcome.NotAllowed, await _sessions.ChooseAsync(code, recipes[0].RecipeId, bo));
        Assert.Empty(await PicksAsync());

        await ChooseAsync(code, anna, recipes[0]);

        var picks = await PicksAsync();
        Assert.Equal(new HashSet<string> { anna.UserId!, bo.UserId! }, picks.Select(p => p.UserId).ToHashSet());
        Assert.Equal(2, picks.Count);
        Assert.All(picks, p => Assert.Equal((recipes[0].RecipeId, null), (p.RecipeId, p.ReplacedAt)));
    }

    [Fact]
    public async Task Changed_choice_adds_a_row_and_marks_the_old_one()
    {
        var (anna, bo) = (await UserAsync("anna"), await UserAsync("bo"));
        var (code, recipes) = await StartAsync(anna, bo);

        await ChooseAsync(code, anna, recipes[0]);
        await ChooseAsync(code, anna, recipes[1]);

        var picks = await PicksAsync();
        Assert.Equal(4, picks.Count);
        Assert.All(picks.Where(p => p.RecipeId == recipes[0].RecipeId), p => Assert.Equal(picks[^1].PickedAt, p.ReplacedAt));
        Assert.All(picks.Where(p => p.RecipeId == recipes[1].RecipeId), p => Assert.Null(p.ReplacedAt));

        // The same again changes nothing, and going back to the first one makes that the dinner that stands.
        await ChooseAsync(code, anna, recipes[1]);
        Assert.Equal(picks.Select(p => p.PickedAt), (await PicksAsync()).Select(p => p.PickedAt));
        await ChooseAsync(code, anna, recipes[0]);
        picks = await PicksAsync();
        Assert.Equal(4, picks.Count);
        Assert.Equal([recipes[1].RecipeId, recipes[0].RecipeId], picks.Select(p => p.RecipeId).Distinct());
        Assert.All(picks, p => Assert.Equal(p.RecipeId == recipes[0].RecipeId, p.ReplacedAt is null));
    }

    [Fact]
    public async Task Choices_at_the_same_moment_leave_one_that_stands()
    {
        var anna = await UserAsync("anna");
        var (code, recipes) = await StartAsync(anna, await UserAsync("bo"));

        await Task.WhenAll(Enumerable.Range(0, 12).Select(async i =>
        {
            await using var scope = _site.Services.CreateAsyncScope();
            var sessions = scope.ServiceProvider.GetRequiredService<PickSessionService>();
            Assert.Equal(PickOutcome.Done, await sessions.ChooseAsync(code, recipes[i % 3].RecipeId, anna));
        }));

        var chosen = (await _sessions.ResultsAsync(code))!.ChosenRecipeId;
        var standing = (await PicksAsync()).Where(p => p.ReplacedAt is null).ToList();
        Assert.Equal(2, standing.Count);
        Assert.All(standing, p => Assert.Equal(chosen, p.RecipeId));
    }

    [Fact]
    public async Task Page_lists_newest_first_by_month_with_the_company_and_the_changed_choice()
    {
        var (browser, anna) = await SignUpAsync("anna");
        var (first, firstRecipes) = await StartAsync(anna, await UserAsync("bo"));
        var alone = (await _sessions.CreateAsync(new PickFilter([], []), 25, anna, "Anna"))!;
        await ChooseAsync(first, anna, firstRecipes[0]);
        await ChooseAsync(first, anna, firstRecipes[1]);
        await ChooseAsync(alone, anna, firstRecipes[2]);
        // The last evening of November in UTC is already December in Denmark.
        await DateAsync(first, firstRecipes[0], "2026-11-14T17:00:00Z");
        await DateAsync(first, firstRecipes[1], "2026-11-14T17:05:00Z");
        await DateAsync(alone, firstRecipes[2], "2026-11-30T23:30:00Z");

        var html = WebUtility.HtmlDecode(await browser.GetStringAsync(Page));

        Assert.Equal(["December 2026", "November 2026"], Heading().Matches(html).Select(m => m.Groups[1].Value));
        var tiles = Tile().Matches(html).Select(m => m.Value).ToList();
        Assert.Equal(3, tiles.Count);
        Assert.Contains(firstRecipes[2].Title, tiles[0]);
        Assert.Contains("1 December</time>, on your own", tiles[0]);
        Assert.Contains($"href=\"/pick/{alone}/results\"", tiles[0]);
        Assert.Contains($">{firstRecipes[1].Title}</a>", tiles[1]);
        Assert.Contains("14 November</time>, with Bo and Guest Carl", tiles[1]);
        Assert.DoesNotContain("replaced", tiles[1]);
        Assert.Contains($">{firstRecipes[0].Title}</a>", tiles[2]);
        Assert.Contains("class=\"tile replaced\"", tiles[2]);
        Assert.Contains($"Changed to <span lang=\"da\">{firstRecipes[1].Title}</span>", tiles[2]);
    }

    [Fact]
    public async Task Page_shows_only_your_own_and_says_when_there_are_none()
    {
        var other = await UserAsync("bo");
        var (code, recipes) = await StartAsync(other, await UserAsync("carl"));
        await ChooseAsync(code, other, recipes[0]);
        var (browser, _) = await SignUpAsync("anna");

        var html = await browser.GetStringAsync(Page);

        Assert.Contains("Nothing picked yet.", html);
        Assert.Contains("<a href=\"/pick\">Start picking</a>", html);
        Assert.DoesNotContain("class=\"tile", html);
    }

    [Fact]
    public async Task Guest_is_sent_to_log_in_and_back()
    {
        var response = await Browser().GetAsync(Page);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Identity/Account/Login?ReturnUrl=%2Fprofile%2Fpicked", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task Profile_is_linked_from_the_header_and_the_account_pages()
    {
        var (browser, _) = await SignUpAsync("anna");

        Assert.Matches("Hi <a [^>]*href=\"/profile/picked\"", await browser.GetStringAsync("/"));
        Assert.Contains("<a href=\"/profile/picked\">Profile</a>",
            await browser.GetStringAsync("/Identity/Account/Manage/ChangePassword"));
        var tabs = Regex.Match(await browser.GetStringAsync(Page), "<nav class=\"profile-menu.*?</nav>", RegexOptions.Singleline).Value;
        Assert.Matches("<a [^>]*aria-current=\"page\"[^>]*>Picked recipes</a>", tabs);
        Assert.Contains("href=\"/Identity/Account/Manage/ChangePassword\"", tabs);
        Assert.DoesNotContain("href=\"\"", tabs);
    }

    public void Dispose()
    {
        _scope.Dispose();
        _site.Dispose();
    }

    private async Task<PickerKey> UserAsync(string name)
    {
        var user = new ApplicationUser { UserName = name };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return PickerKey.User(user.Id);
    }

    /// <summary>A session of three recipes that the first started, and that the second and a guest joined.</summary>
    private async Task<(string Code, IReadOnlyList<PickCard> Recipes)> StartAsync(PickerKey creator, PickerKey second)
    {
        await _site.SeedAsync(PickRecipes.Many(3, "Ret", "1 porre"));
        var code = (await _sessions.CreateAsync(new PickFilter([], []), 25, creator, "Anna"))!;
        await _sessions.JoinAsync(code, second, "Bo");
        await _sessions.JoinAsync(code, PickerKey.Guest("carl"), "Guest Carl");
        return (code, (await _sessions.GetAsync(code))!.Cards);
    }

    private async Task ChooseAsync(string code, PickerKey creator, PickCard recipe) =>
        Assert.Equal(PickOutcome.Done, await _sessions.ChooseAsync(code, recipe.RecipeId, creator));

    /// <summary>Everyone's, oldest first.</summary>
    private Task<List<PickedRecipe>> PicksAsync() =>
        _db.PickedRecipes.AsNoTracking().OrderBy(p => p.PickedAt).ToListAsync();

    private Task DateAsync(string code, PickCard recipe, string pickedAt) =>
        _db.PickedRecipes
            .Where(p => p.Session!.Code == code && p.RecipeId == recipe.RecipeId)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.PickedAt, DateTimeOffset.Parse(pickedAt)));

    private HttpClient Browser() => _site.CreateClient(new() { AllowAutoRedirect = false });

    private async Task<(HttpClient Browser, PickerKey User)> SignUpAsync(string name)
    {
        var browser = Browser();
        var email = $"{name}@example.com";
        var token = AntiforgeryToken().Match(await browser.GetStringAsync(Register)).Groups[1].Value;
        var response = await browser.PostAsync(Register, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = "Dinner-4-two",
            ["Input.ConfirmPassword"] = "Dinner-4-two",
            ["__RequestVerificationToken"] = token,
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return (browser, PickerKey.User((await _db.Users.SingleAsync(u => u.Email == email)).Id));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();

    [GeneratedRegex("<h2>(.*?)</h2>")]
    private static partial Regex Heading();

    [GeneratedRegex("<li class=\"tile.*?</li>", RegexOptions.Singleline)]
    private static partial Regex Tile();
}
