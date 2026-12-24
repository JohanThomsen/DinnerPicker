using System.Security.Claims;
using DinnerPicker.Data;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Web.Favourites;

/// <summary>What the heart on a recipe needs, see _Favourite.cshtml.</summary>
/// <param name="ElementId">Unique on the page, where the same recipe can be there more than once.</param>
public record FavouriteButton(long RecipeId, string Title, bool IsFavourite, string ElementId);

public static class FavouriteQueries
{
    /// <summary>Which of these recipes the visitor has as a favourite. None for a guest.</summary>
    public static async Task<IReadOnlySet<long>> FavouritesAmongAsync(
        this DinnerPickerDbContext db, ClaimsPrincipal user, IEnumerable<long> recipeIds, CancellationToken cancellationToken)
    {
        if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } userId)
        {
            return new HashSet<long>();
        }

        var ids = recipeIds.Distinct().ToArray();
        return await db.Favourites
            .Where(f => f.UserId == userId && ids.Contains(f.RecipeId))
            .Select(f => f.RecipeId)
            .ToHashSetAsync(cancellationToken);
    }
}
