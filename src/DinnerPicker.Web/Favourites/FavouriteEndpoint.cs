using System.Security.Claims;
using DinnerPicker.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Web.Favourites;

public static class FavouriteEndpoint
{
    /// <summary>
    /// POST /favourites/{recipeId}, a form with an anti-forgery token. Adds the recipe to the visitor's favourites or
    /// removes it. "favourite" (true or false) says which, so that a page that is behind never does the opposite of
    /// what its heart says; without it the favourite toggles.
    /// </summary>
    /// <remarks>
    /// Asked for JSON it answers { "favourite": true }, or 401 for a guest. Otherwise it goes back to "returnUrl", and
    /// sends a guest to log in first. 400 without a valid token, 404 for an unknown recipe.
    /// </remarks>
    public static void MapFavourites(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/favourites/{recipeId:long}", async (
            long recipeId, DinnerPickerDbContext db, IAntiforgery antiforgery, HttpContext context) =>
        {
            var cancellationToken = context.RequestAborted;
            var wantsJson = context.Request.Headers.Accept.ToString().Contains("application/json");
            var form = context.Request.HasFormContentType
                ? await context.Request.ReadFormAsync(cancellationToken)
                : FormCollection.Empty;
            var returnUrl = form["returnUrl"].ToString();
            if (!RedirectHttpResult.IsLocalUrl(returnUrl))
            {
                returnUrl = "/profile/favourites";
            }

            // Before the token, which stops being valid when its owner logs out.
            if (context.User.FindFirstValue(ClaimTypes.NameIdentifier) is not { } userId)
            {
                return wantsJson
                    ? Results.Unauthorized()
                    : Results.LocalRedirect($"/Identity/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}");
            }

            if (!await antiforgery.IsRequestValidAsync(context))
            {
                return Results.BadRequest();
            }

            if (!await db.Recipes.AnyAsync(r => r.Id == recipeId, cancellationToken))
            {
                return Results.NotFound();
            }

            var mine = db.Favourites.Where(f => f.UserId == userId && f.RecipeId == recipeId);
            var add = bool.TryParse(form["favourite"], out var wanted) ? wanted : !await mine.AnyAsync(cancellationToken);
            if (add)
            {
                // Two quick presses can both get here.
                await db.Database.ExecuteSqlAsync(
                    $"INSERT INTO favourites (user_id, recipe_id) VALUES ({userId}, {recipeId}) ON CONFLICT DO NOTHING",
                    cancellationToken);
            }
            else
            {
                await mine.ExecuteDeleteAsync(cancellationToken);
            }

            return wantsJson ? Results.Ok(new { favourite = add }) : Results.LocalRedirect(returnUrl);
        });
}
