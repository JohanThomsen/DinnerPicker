using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class PickSessionServiceTests : IDisposable
{
    private static readonly PickFilter Anything = new([], []);
    private static readonly PickerKey Anna = PickerKey.Guest("anna");
    private static readonly PickerKey Bo = PickerKey.Guest("bo");

    private readonly WebApplicationFactory<Program> _site;
    private readonly IServiceScope _scope;
    private readonly DinnerPickerDbContext _db;
    private readonly PickSessionService _sessions;

    public PickSessionServiceTests(DatabaseFixture database)
    {
        _site = PickRecipes.CreateSite(database);
        _scope = _site.Services.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>();
        _sessions = _scope.ServiceProvider.GetRequiredService<PickSessionService>();
    }

    [Fact]
    public async Task Draw_has_only_recipes_with_an_included_type_and_no_excluded_one()
    {
        await _site.SeedAsync(
        [
            .. PickRecipes.Many(30, "Kylling med ris", "280 g Kyllingebryst", "150 g Jasminris"),
            .. PickRecipes.Many(30, "Torsk med ris", "250 g Torsk", "150 g Jasminris"),
            .. PickRecipes.Many(30, "Karry", "150 g Basmatiris", "1 spsk fishsauce"),
            .. PickRecipes.Many(30, "Kylling med kartofler", "280 g Kyllingebryst", "salt og friskkværnet peber"),
        ]);

        var code = await _sessions.CreateAsync(new PickFilter(["rice"], ["fish"]), 25, Anna, "Anna");
        var session = await _sessions.GetAsync(code!);

        Assert.Equal(25, session!.Cards.Count);
        Assert.All(session.Cards, card => Assert.StartsWith("Kylling med ris", card.Title));
        Assert.Equal(session.Cards.Count, session.Cards.Select(card => card.RecipeId).Distinct().Count());
        Assert.Equal(["rice"], session.Filter.Include);
        Assert.Equal(["fish"], session.Filter.Exclude);
    }

    [Theory]
    [InlineData(10, 60, 10)]
    [InlineData(50, 60, 50)]
    [InlineData(50, 50, 50)]
    [InlineData(50, 49, 49)]
    public async Task Draw_takes_as_many_as_asked_for_or_all_there_are(int asked, int passing, int drawn)
    {
        await _site.SeedAsync(PickRecipes.Many(passing, "Ret", "1 porre"));

        var code = (await _sessions.CreateAsync(Anything, asked, Anna, "Anna"))!;

        Assert.Equal(drawn, (await _sessions.GetAsync(code))!.Cards.Count);
        Assert.Equal(drawn, (await _sessions.ResultsAsync(code))!.CardCount);
        Assert.Equal(asked, (await _db.PickSessions.AsNoTracking().SingleAsync()).RecipeCount);
    }

    [Fact]
    public async Task Draw_takes_recipes_without_an_image_only_to_reach_the_count()
    {
        var plain = PickRecipes.Many(30, "Uden billede", "1 porre").ToList();
        plain.ForEach(recipe => recipe.Image = null);
        await _site.SeedAsync([.. plain, .. PickRecipes.Many(12, "Med billede", "1 porre")]);

        var cards = (await _sessions.GetAsync((await _sessions.CreateAsync(Anything, 25, Anna, "Anna"))!))!.Cards;

        Assert.Equal(25, cards.Count);
        Assert.Equal(12, cards.Count(card => card.Image != null));
    }

    [Theory]
    [InlineData("eggs", "50 g Mayonnaise")]
    [InlineData("shellfish", "50 g Østerssauce")]
    [InlineData("fish", "30 g Fish sauce")]
    [InlineData("chicken", "4 g Kyllingebouillon")]
    [InlineData("cheese", "30 g Grøn pesto")]
    public async Task Exclude_also_minds_stock_and_sauces(string excluded, string ingredient)
    {
        await _site.SeedAsync([PickRecipes.New("Med", "1 porre", ingredient), PickRecipes.New("Uden", "1 porre")]);

        var code = await _sessions.CreateAsync(new PickFilter([], [excluded]), 25, Anna, "Anna");

        Assert.Equal("Uden", Assert.Single((await _sessions.GetAsync(code!))!.Cards).Title);
    }

    [Fact]
    public async Task Draw_skips_recipes_that_came_without_their_ingredients()
    {
        await _site.SeedAsync([PickRecipes.New("Ramen med flæskesteg"), PickRecipes.New("Carne asada bowl", "3 dl Vand", "½ tsk Salt")]);

        Assert.Null(await _sessions.CreateAsync(new PickFilter(["vegetarian"], []), 25, Anna, "Anna"));
    }

    [Fact]
    public async Task Draw_is_null_when_no_dinner_passes()
    {
        var cake = PickRecipes.New("Kage", "3 æg");
        cake.Kind = "dessert";
        await _site.SeedAsync([cake, PickRecipes.New("Suppe", "1 porre")]);

        Assert.Null(await _sessions.CreateAsync(new PickFilter(["eggs"], []), 25, Anna, "Anna"));
        Assert.Empty(_db.PickSessions);
    }

    [Fact]
    public async Task Session_is_the_same_for_everyone_with_the_link()
    {
        var code = await StartAsync();

        Assert.Matches("^[a-z2-9]{8}$", code);
        var first = await _sessions.GetAsync(code);
        var second = await _sessions.GetAsync(code.ToUpperInvariant());
        Assert.Equal(first!.Cards.Select(card => card.RecipeId), second!.Cards.Select(card => card.RecipeId));
        Assert.Null(await _sessions.GetAsync("nosuch22"));
    }

    [Fact]
    public async Task Card_has_what_the_swipe_page_shows()
    {
        var recipe = PickRecipes.New("Laks med ris", "250 g Laksefilet", "150 g Basmatiris", "3 dl Vand til ris");
        recipe.TotalTimeMinutes = 25;
        recipe.Nutrition = System.Text.Json.JsonDocument.Parse("""{"calories": "693 kcal"}""");
        await _site.SeedAsync([recipe]);

        var code = await _sessions.CreateAsync(Anything, 25, Anna, "Anna");
        var card = Assert.Single((await _sessions.GetAsync(code!))!.Cards);

        Assert.Equal(recipe.Id, card.RecipeId);
        Assert.Equal(("Laks med ris", recipe.Image, 693, 25, recipe.Url),
            (card.Title, card.Image, card.Calories, card.TotalMinutes, card.SourceUrl));
        Assert.Equal(["Laksefilet", "Basmatiris"], card.MainIngredients);
    }

    [Fact]
    public async Task User_and_guest_join_once_each()
    {
        var code = await StartAsync();
        var user = new ApplicationUser { UserName = "bo@example.com" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var asUser = await _sessions.JoinAsync(code, PickerKey.User(user.Id), "Bo");
        var asGuest = await _sessions.JoinAsync(code, PickerKey.Guest("carla"), "  Carla\0 ");
        var again = await _sessions.JoinAsync(code, PickerKey.User(user.Id), "Another name");

        Assert.Equal(asUser!.Id, again!.Id);
        Assert.Equal("Bo", again.DisplayName);
        Assert.False(asGuest!.IsCreator);
        var people = (await _sessions.GetAsync(code))!.Participants;
        Assert.Equal([("Anna", true), ("Bo", false), ("Carla", false)], people.Select(p => (p.DisplayName, p.IsCreator)));
        Assert.Null(await _sessions.JoinAsync("nosuch22", Bo, "Bo"));
    }

    [Fact]
    public async Task Names_are_cut_and_never_empty()
    {
        var code = await StartAsync();

        Assert.Equal(new string('b', 40), (await _sessions.JoinAsync(code, Bo, new string('b', 200)))!.DisplayName);
        var emojiAtTheCut = new string('d', 39) + "😀";
        Assert.Equal(new string('d', 39), (await _sessions.JoinAsync(code, PickerKey.Guest("dan"), emojiAtTheCut))!.DisplayName);
        Assert.Equal("Guest", (await _sessions.JoinAsync(code, PickerKey.Guest("carla"), " "))!.DisplayName);
    }

    [Fact]
    public async Task Swiping_again_replaces_the_answer()
    {
        var code = await StartAsync();
        var recipe = (await _sessions.GetAsync(code))!.Cards[0].RecipeId;

        Assert.Equal(PickOutcome.Done, await _sessions.SwipeAsync(code, Anna, recipe, liked: true));
        Assert.Equal(PickOutcome.Done, await _sessions.SwipeAsync(code, Anna, recipe, liked: false));

        var swipe = Assert.Single((await _sessions.FindPersonAsync(code, Anna))!.Swipes);
        Assert.Equal((recipe, false), (swipe.Key, swipe.Value));
    }

    /// <summary>Undo on the swipe page brings the card back, and the server hears of it as another swipe.</summary>
    [Fact]
    public async Task Every_swipe_is_kept_also_after_undo_and_swiping_again()
    {
        var code = await StartAsync();
        var anna = (await _sessions.FindPersonAsync(code, Anna))!.Id;
        var bo = (await _sessions.JoinAsync(code, Bo, "Bo"))!.Id;
        var ids = (await _sessions.GetAsync(code))!.Cards.Select(card => card.RecipeId).ToArray();

        await _sessions.SwipeAsync(code, Anna, ids[0], liked: true);
        await _sessions.SwipeAsync(code, Anna, ids[0], liked: false);
        await _sessions.SwipeAsync(code, Anna, ids[0], liked: false);
        await _sessions.SwipeAsync(code, Bo, ids[0], liked: true);
        await _sessions.SwipeAsync(code, Bo, ids[1], liked: false);

        var events = await _db.SwipeEvents.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        Assert.Equal(
            [(ids[0], anna, true), (ids[0], anna, false), (ids[0], anna, false), (ids[0], bo, true), (ids[1], bo, false)],
            events.Select(e => (e.RecipeId, e.ParticipantId!.Value, e.Liked)));
        var session = await _db.PickSessions.SingleAsync();
        Assert.All(events, e => Assert.Equal(session.Id, e.SessionId));

        var stats = await _sessions.SwipeStatsAsync(ids);
        Assert.Equal(new HashSet<long> { ids[0], ids[1] }, stats.Keys.ToHashSet());
        Assert.Equal((4, 2, 2, events[3].SwipedAt), Summary(stats[ids[0]]));
        Assert.Equal((1, 0, 1, events[4].SwipedAt), Summary(stats[ids[1]]));
        Assert.Equal([ids[1]], (await _sessions.SwipeStatsAsync([ids[1], ids[2]])).Keys);

        static (int, int, int, DateTimeOffset) Summary(RecipeSwipeStats s) =>
            (s.TimesSwiped, s.Likes, s.Passes, s.LastSwipedAt);
    }

    [Fact]
    public async Task Refused_swipe_leaves_no_event()
    {
        var code = await StartAsync();
        var recipe = (await _sessions.GetAsync(code))!.Cards[0].RecipeId;

        await _sessions.SwipeAsync(code, Bo, recipe, true);
        await _sessions.SwipeAsync(code, Anna, long.MaxValue, true);

        Assert.Empty(_db.SwipeEvents);
    }

    [Fact]
    public async Task Swipe_events_outlive_the_account_and_the_session()
    {
        var code = await StartAsync();
        var user = new ApplicationUser { UserName = "bo@example.com" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        await _sessions.JoinAsync(code, PickerKey.User(user.Id), "Bo");
        var recipe = (await _sessions.GetAsync(code))!.Cards[0].RecipeId;
        await _sessions.SwipeAsync(code, PickerKey.User(user.Id), recipe, true);

        await _db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();
        await _db.PickSessions.ExecuteDeleteAsync();

        var kept = await _db.SwipeEvents.AsNoTracking().SingleAsync();
        Assert.Equal((recipe, null, null, true), (kept.RecipeId, kept.SessionId, kept.ParticipantId, kept.Liked));
        Assert.Equal(1, (await _sessions.SwipeStatsAsync([recipe]))[recipe].Likes);
    }

    [Fact]
    public async Task Swipe_is_refused_outside_the_session()
    {
        var code = await StartAsync();
        var recipe = (await _sessions.GetAsync(code))!.Cards[0].RecipeId;

        Assert.Equal(PickOutcome.NoSuchSession, await _sessions.SwipeAsync("nosuch22", Anna, recipe, true));
        Assert.Equal(PickOutcome.NotAllowed, await _sessions.SwipeAsync(code, Bo, recipe, true));
        Assert.Equal(PickOutcome.NoSuchRecipe, await _sessions.SwipeAsync(code, Anna, long.MaxValue, true));
    }

    [Fact]
    public async Task Results_show_what_each_liked_and_what_only_one_did()
    {
        var code = await StartAsync();
        await _sessions.JoinAsync(code, Bo, "Bo");
        var ids = (await _sessions.GetAsync(code))!.Cards.Select(card => card.RecipeId).ToArray();
        await _sessions.SwipeAsync(code, Anna, ids[2], true);
        await _sessions.SwipeAsync(code, Anna, ids[0], true);
        await _sessions.SwipeAsync(code, Anna, ids[1], false);
        await _sessions.SwipeAsync(code, Bo, ids[0], true);
        await _sessions.SwipeAsync(code, Bo, ids[1], true);

        var results = await _sessions.ResultsAsync(code);

        Assert.Equal(["Anna", "Bo"], results!.People.Select(p => p.Person.DisplayName));
        Assert.Equal([ids[0], ids[2]], results.People[0].Liked.Select(card => card.RecipeId));
        Assert.Equal([ids[0], ids[1]], results.People[1].Liked.Select(card => card.RecipeId));
        Assert.Equal(new HashSet<long> { ids[1], ids[2] }, results.OnlyOneLiker);
        Assert.Equal(ids.Length, results.CardCount);
        Assert.Null(await _sessions.ResultsAsync("nosuch22"));
    }

    [Fact]
    public async Task Only_the_creator_chooses()
    {
        var code = await StartAsync();
        await _sessions.JoinAsync(code, Bo, "Bo");
        var recipe = (await _sessions.GetAsync(code))!.Cards[3].RecipeId;

        Assert.Equal(PickOutcome.NotAllowed, await _sessions.ChooseAsync(code, recipe, Bo));
        Assert.Null((await _sessions.ResultsAsync(code))!.ChosenRecipeId);
        Assert.Equal(PickOutcome.NoSuchRecipe, await _sessions.ChooseAsync(code, long.MaxValue, Anna));
        Assert.Equal(PickOutcome.NoSuchSession, await _sessions.ChooseAsync("nosuch22", recipe, Anna));

        Assert.Equal(PickOutcome.Done, await _sessions.ChooseAsync(code, recipe, Anna));
        Assert.Equal(recipe, (await _sessions.ResultsAsync(code))!.ChosenRecipeId);
    }

    [Fact]
    public async Task Session_outlives_the_account_that_started_it()
    {
        await _site.SeedAsync(PickRecipes.Many(5, "Ret", "1 porre"));
        var user = new ApplicationUser { UserName = "anna@example.com" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        var code = (await _sessions.CreateAsync(Anything, 25, PickerKey.User(user.Id), "Anna"))!;
        await _sessions.JoinAsync(code, Bo, "Bo");

        await _db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();

        var person = Assert.Single((await _sessions.GetAsync(code))!.Participants);
        Assert.Equal(("Bo", false), (person.DisplayName, person.IsCreator));
    }

    public void Dispose()
    {
        _scope.Dispose();
        _site.Dispose();
    }

    /// <summary>A session that Anna started.</summary>
    private async Task<string> StartAsync()
    {
        await _site.SeedAsync(PickRecipes.Many(22, "Ret", "500 g kartofler, i tern"));
        return (await _sessions.CreateAsync(Anything, 25, Anna, "Anna"))!;
    }
}
