using System.Security.Claims;
using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Pages.Recipes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Web.Pages.Profile;

[Authorize]
public class FavouritesModel(DinnerPickerDbContext db, PickSessionService sessions) : PageModel
{
    /// <summary>The visitor's favourites, the newest first.</summary>
    public IReadOnlyList<RecipeListItem> Recipes { get; private set; } = [];

    /// <summary>By recipe id, for those that were ever swiped.</summary>
    public IReadOnlyDictionary<long, RecipeSwipeStats> SwipeStats { get; private set; } =
        new Dictionary<long, RecipeSwipeStats>();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Recipes = await db.Favourites
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.RecipeId)
            .Select(f => f.Recipe!)
            .Select(r => new RecipeListItem(r.Id, r.Title, r.Source, r.Url, r.Image, r.TotalTimeMinutes, r.Lang))
            .ToListAsync(cancellationToken);
        SwipeStats = await sessions.SwipeStatsAsync(Recipes.Select(r => r.Id), cancellationToken);
    }
}
