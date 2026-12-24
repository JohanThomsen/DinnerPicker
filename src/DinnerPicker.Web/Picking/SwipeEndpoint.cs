using System.Text.Json.Serialization;
using DinnerPicker.Data.Picking;

namespace DinnerPicker.Web.Picking;

public record SwipeRequest([property: JsonRequired] long RecipeId, [property: JsonRequired] bool Liked);

public static class SwipeEndpoint
{
    /// <summary>
    /// POST /pick/{code}/swipes with { recipeId, liked }. Answers 204 when saved, 400 for a recipe that is not in the
    /// session, 403 for someone who has not joined and 404 for an unknown session.
    /// </summary>
    /// <remarks>
    /// Needs no anti-forgery token: another site cannot send JSON here without asking first, and the cookies that say
    /// who is swiping are not sent along from other sites.
    /// </remarks>
    public static void MapSwipes(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/pick/{code}/swipes", async (
            string code, SwipeRequest swipe, PickSessionService sessions, HttpContext context) =>
            await sessions.SwipeAsync(
                code, PickIdentity.Current(context), swipe.RecipeId, swipe.Liked, context.RequestAborted) switch
            {
                PickOutcome.Done => Results.NoContent(),
                PickOutcome.NoSuchSession => Results.NotFound(),
                PickOutcome.NotAllowed => Results.StatusCode(StatusCodes.Status403Forbidden),
                _ => Results.BadRequest(),
            });
}
