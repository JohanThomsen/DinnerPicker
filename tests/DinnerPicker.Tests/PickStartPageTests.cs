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
        Assert.Contains("1 recipe matches", page);
        Assert.Equal(HttpStatusCode.OK, (await _browser.GetAsync("/js/pick-start.js")).StatusCode);
    }

    [Fact]
    public async Task Start_draws_recipes_that_pass_the_filter()
    {
        await SeedRiceAndFishAsync(rice: 30);

        var response = await StartAsync("Anna", ("rice", "yes"), ("fish", "no"), ("pasta", ""));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var session = await SessionAsync(response);
        Assert.InRange(session.Cards.Count, PickSessionService.MinCards, PickSessionService.MaxCards);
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
    public async Task Fewer_than_twenty_matches_do_not_start_and_keep_the_choices()
    {
        await SeedRiceAndFishAsync(rice: 19);

        var response = await StartAsync("Anna", ("rice", "yes"), ("fish", "no"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains("19 recipes match", page);
        Assert.Matches("id=\"too-few\" data-min=\"20\">\\s*You need at least 20 to start", page);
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

    private async Task<HttpResponseMessage> StartAsync(string name, params (string Type, string Choice)[] food)
    {
        var token = AntiforgeryToken().Match(await _browser.GetStringAsync("/pick")).Groups[1].Value;
        return await _browser.PostAsync("/pick", new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", token),
            new("DisplayName", name),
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

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
