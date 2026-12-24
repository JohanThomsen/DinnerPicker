using DinnerPicker.Data.Picking;

namespace DinnerPicker.Web.Picking;

/// <summary>Where a session stands, for the results page to see whether anything changed.</summary>
/// <param name="EveryoneLiked">Ids of the recipes that all participants liked. Empty while there is only one.</param>
/// <param name="Settled">Everyone is done and dinner is chosen, so there is nothing left to wait for.</param>
public record ResultsState(
    int CardCount,
    long? ChosenRecipeId,
    IReadOnlyList<PersonState> People,
    IReadOnlySet<long> OnlyOneLiked,
    IReadOnlySet<long> EveryoneLiked,
    bool Settled)
{
    public static ResultsState From(PickResults results)
    {
        var people = results.People
            .Select(person => new PersonState(
                person.Person.Id,
                person.Person.DisplayName,
                person.Person.Swipes.Count,
                person.Person.Swipes.Count >= results.CardCount,
                [.. person.Liked.Select(card => card.RecipeId)]))
            .ToList();
        var everyoneLiked = people.Count < 2
            ? []
            : people.Select(person => person.Liked).Aggregate<IEnumerable<long>>(Enumerable.Intersect).ToHashSet();
        return new ResultsState(
            results.CardCount,
            results.ChosenRecipeId,
            people,
            results.OnlyOneLiker,
            everyoneLiked,
            results.ChosenRecipeId is not null && people.All(person => person.Done));
    }
}

/// <param name="Swiped">How many recipes this person has answered so far.</param>
/// <param name="Liked">Recipe ids, in the session's order.</param>
public record PersonState(long Id, string Name, int Swiped, bool Done, IReadOnlyList<long> Liked);

public static class ResultsEndpoint
{
    /// <summary>
    /// GET /pick/{code}/results.json. Answers 403 for someone who has not joined, who does not see the results on the
    /// page either, and 404 for an unknown session.
    /// </summary>
    public static void MapResults(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/pick/{code}/results.json", async (
            string code, PickSessionService sessions, HttpContext context) =>
        {
            if (await sessions.ResultsAsync(code, context.RequestAborted) is not { } results)
            {
                return Results.NotFound();
            }

            return await sessions.FindPersonAsync(code, PickIdentity.Current(context), context.RequestAborted) is null
                ? Results.StatusCode(StatusCodes.Status403Forbidden)
                : Results.Ok(ResultsState.From(results));
        });
}
