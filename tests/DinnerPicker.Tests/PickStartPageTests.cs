using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using DinnerPicker.Data.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed partial class PickStartPageTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _site;
    private readonly HttpClient _browser;

    public PickStartPageTests(DatabaseFixture database)
    {
        _site = PickRecipes.CreateSite(database);
        _browser = _site.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task Page_shows_every_food_type_and_how_many_recipes_there_are()
    {
        await _site.SeedAsync([PickRecipes.New("Porretærte", "1 porre")]);

        var page = await _browser.GetStringAsync("/pick");

        Assert.All(FoodTypes.All, type =>
        {
            Assert.Contains($"role=\"radiogroup\" aria-label=\"{type.Name}\"", page);
            Assert.Contains($"name=\"Food[{type.Id}]\" value=\"yes\"", page);
            Assert.Contains($"name=\"Food[{type.Id}]\" value=\"no\"", page);
        });
        Assert.Contains("<strong>1</strong> recipe matches", page);
        Assert.Equal(HttpStatusCode.OK, (await _browser.GetAsync("/js/pick-start.js")).StatusCode);
    }

    [Fact]
    public async Task Start_draws_recipes_that_pass_the_filter()
    {
        await SeedRiceAndFishAsync(rice: 30);

        var response = await StartAsync("Anna", ("rice", "yes"), ("fish", "no"), ("pasta", ""));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var session = await SessionAsync(response);
        Assert.Equal(25, session.Cards.Count);
        Assert.All(session.Cards, card => Assert.StartsWith("Kylling med ris", card.Title));
        Assert.Equal(["rice"], session.Filter.Include);
        Assert.Equal(["fish"], session.Filter.Exclude);
        var creator = Assert.Single(session.Participants);
        Assert.Equal("Anna", creator.DisplayName);
        Assert.True(creator.IsCreator);
    }

    [Fact]
    public async Task Next_time_the_page_knows_the_name()
    {
        await SeedRiceAndFishAsync(rice: 30);
        await StartAsync("Anna");
        await StartAsync("Anna B");

        Assert.Contains("value=\"Anna B\"", await _browser.GetStringAsync("/pick"));
        Assert.DoesNotContain("Anna", await _site.CreateClient().GetStringAsync("/pick"));
    }

    [Fact]
    public async Task Page_offers_the_counts_with_25_chosen()
    {
        var page = await _browser.GetStringAsync("/pick");

        Assert.Equal(["10", "15", "20", "25", "30", "40", "50"], CountChoices().Matches(page).Select(m => m.Groups[1].Value));
        Assert.Equal("25", ChosenCount(page));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    public async Task Start_draws_the_chosen_number(int count)
    {
        await SeedRiceAndFishAsync(rice: count);

        var response = await StartAsync("Anna", count, ("rice", "yes"), ("fish", "no"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(count, (await SessionAsync(response)).Cards.Count);
        Assert.Matches($@"\b1 of {count}\b", await _browser.GetStringAsync(response.Headers.Location));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [InlineData(5000)]
    public async Task Count_that_is_not_offered_is_refused(int count)
    {
        await SeedRiceAndFishAsync(rice: 30);

        Assert.Equal(HttpStatusCode.BadRequest, (await StartAsync("Anna", count)).StatusCode);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(50)]
    public async Task Fewer_matches_than_chosen_do_not_start_and_keep_the_choices(int count)
    {
        await SeedRiceAndFishAsync(rice: count - 1);

        var response = await StartAsync("Anna", count, ("rice", "yes"), ("fish", "no"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains($"<strong>{count - 1}</strong> recipes match", page);
        Assert.Matches($"id=\"too-few\">\\s*You need at least <span id=\"needed\">{count}</span> to start", page);
        Assert.Equal($"{count}", ChosenCount(page));
        Assert.Matches("id=\"rice-yes\"[^>]*checked", page);
        Assert.Matches("id=\"fish-no\"[^>]*checked", page);
        Assert.Contains("value=\"Anna\"", page);
    }

    [Fact]
    public async Task Start_without_a_name_asks_for_it()
    {
        await SeedRiceAndFishAsync(rice: 30);

        var response = await StartAsync(" ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains("Write your name", page);
        Assert.Matches("id=\"too-few\"[^>]*hidden", page);
    }

    [Theory]
    [InlineData("", 12)]
    [InlineData("?include=rice", 10)]
    [InlineData("?include=rice&exclude=fish", 3)]
    [InlineData("?include=potatoes&include=fish", 9)]
    [InlineData("?exclude=rice&exclude=potatoes", 0)]
    [InlineData("?include=nosuch", 12)]
    public async Task Count_says_how_many_recipes_pass(string query, int expected)
    {
        await SeedRiceAndFishAsync(rice: 3);

        var answer = await _browser.GetFromJsonAsync<Dictionary<string, int>>($"/pick/count{query}");

        Assert.Equal(new Dictionary<string, int> { ["count"] = expected }, answer);
    }

    public void Dispose() => _site.Dispose();

    /// <summary>The given number of chicken with rice, 7 cod with rice and 2 chicken with potatoes.</summary>
    private Task SeedRiceAndFishAsync(int rice) => _site.SeedAsync(
    [
        .. PickRecipes.Many(rice, "Kylling med ris", "280 g Kyllingebryst", "150 g Jasminris"),
        .. PickRecipes.Many(7, "Torsk med ris", "250 g Torsk", "150 g Jasminris"),
        .. PickRecipes.Many(2, "Kylling med kartofler", "280 g Kyllingebryst", "500 g Kartofler"),
    ]);

    private Task<HttpResponseMessage> StartAsync(string name, params (string Type, string Choice)[] food) =>
        StartAsync(name, 25, food);

    private async Task<HttpResponseMessage> StartAsync(string name, int count, params (string Type, string Choice)[] food)
    {
        var token = AntiforgeryToken().Match(await _browser.GetStringAsync("/pick")).Groups[1].Value;
        return await _browser.PostAsync("/pick", new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", token),
            new("DisplayName", name),
            new("RecipeCount", $"{count}"),
            .. food.Select(f => KeyValuePair.Create($"Food[{f.Type}]", f.Choice)),
        ]));
    }

    private async Task<PickSessionDetails> SessionAsync(HttpResponseMessage redirect)
    {
        var path = redirect.Headers.Location!.ToString();
        Assert.Matches("^/pick/[a-z0-9]{8}$", path);
        using var scope = _site.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<PickSessionService>().GetAsync(path["/pick/".Length..]))!;
    }

    private static string ChosenCount(string page) =>
        Assert.Single(CountChoices().Matches(page), m => m.Value.Contains("checked")).Groups[1].Value;

    [GeneratedRegex("<input[^>]*name=\"RecipeCount\" value=\"([0-9]+)\"[^>]*>")]
    private static partial Regex CountChoices();

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
