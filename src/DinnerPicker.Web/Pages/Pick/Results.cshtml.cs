using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Favourites;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Pages.Pick;

public class ResultsModel(PickSessionService sessions, DinnerPickerDbContext db) : PageModel
{
    public int NameMaxLength => PickParticipant.DisplayNameMaxLength;

    public PickResults Results { get; private set; } = null!;

    public ResultsState State { get; private set; } = null!;

    /// <summary>By recipe id, how the liked recipes did in all sessions together.</summary>
    public IReadOnlyDictionary<long, RecipeSwipeStats> SwipeStats { get; private set; } =
        new Dictionary<long, RecipeSwipeStats>();

    /// <summary>Ids of the recipes on this page that are the visitor's favourites.</summary>
    public IReadOnlySet<long> Favourites { get; private set; } = new HashSet<long>();

    /// <summary>The final selection, null until it is made.</summary>
    public PickCard? Chosen { get; private set; }

    /// <summary>The visitor in this session, who may choose when they are its creator. Null until they join.</summary>
    public PickPerson? Me { get; private set; }

    /// <summary>The link to send: it opens the recipes, not these results.</summary>
    public string ShareLink => Url.PageLink("/Pick/Session", values: new { code = RouteData.Values["code"] })!;

    public async Task<IActionResult> OnGetAsync(string code, CancellationToken cancellationToken)
    {
        if (await sessions.ResultsAsync(code, cancellationToken) is not { } results)
        {
            return NotFound();
        }

        Results = results;
        State = ResultsState.From(results);
        Me = await sessions.FindPersonAsync(code, PickIdentity.Current(HttpContext), cancellationToken);
        if (Me is not null)
        {
            SwipeStats = await sessions.SwipeStatsAsync(
                results.People.SelectMany(person => person.Liked).Select(card => card.RecipeId), cancellationToken);
        }

        if (results.ChosenRecipeId is { } chosenId)
        {
            // The one who liked it may have changed their mind since, and then it is only among all the cards.
            Chosen = results.People.SelectMany(person => person.Liked).FirstOrDefault(card => card.RecipeId == chosenId)
                ?? (await sessions.GetAsync(code, cancellationToken))!.Cards.First(card => card.RecipeId == chosenId);
        }

        Favourites = await db.FavouritesAmongAsync(
            User,
            results.People.SelectMany(person => person.Liked).Append(Chosen).OfType<PickCard>().Select(card => card.RecipeId),
            cancellationToken);
        return Page();
    }

    /// <summary>Joins under the given name and goes on to the recipes.</summary>
    public async Task<IActionResult> OnPostJoinAsync(string code, string? name, CancellationToken cancellationToken) =>
        await sessions.JoinAsync(code, PickIdentity.Current(HttpContext), name ?? "", cancellationToken) is null
            ? NotFound()
            : RedirectToPage("/Pick/Session", new { code });

    public async Task<IActionResult> OnPostChooseAsync(string code, long recipeId, CancellationToken cancellationToken) =>
        await sessions.ChooseAsync(code, recipeId, PickIdentity.Current(HttpContext), cancellationToken) switch
        {
            PickOutcome.Done => RedirectToPage(new { code }),
            PickOutcome.NoSuchSession => NotFound(),
            // Not Forbid(), which sends guests to the login page.
            PickOutcome.NotAllowed => StatusCode(StatusCodes.Status403Forbidden),
            _ => BadRequest(),
        };
}
