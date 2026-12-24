using System.Globalization;
using System.Security.Claims;
using DinnerPicker.Data;
using DinnerPicker.Web.Pages.Recipes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Web.Pages.Profile;

/// <param name="Others">Names of the others in the session, in the order they joined.</param>
/// <param name="ChangedTo">The dinner that stands now, when this one was changed. Null for that dinner itself.</param>
public record PickedItem(
    RecipeListItem Recipe,
    string SessionCode,
    DateTimeOffset PickedAt,
    IReadOnlyList<string> Others,
    string? ChangedTo,
    string? ChangedToLang)
{
    /// <summary>The server's clock is UTC, where a late dinner can be on another day or in another month.</summary>
    private static readonly TimeZoneInfo Denmark = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public DateTime Date => TimeZoneInfo.ConvertTime(PickedAt, Denmark).Date;
    public string DateText => Date.ToString("d MMMM", CultureInfo.InvariantCulture);
    public string Month => Date.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    public string Company => Others switch
    {
        [] => "on your own",
        [var one] => $"with {one}",
        _ => $"with {string.Join(", ", Others.SkipLast(1))} and {Others[^1]}",
    };
}

[Authorize]
public class PickedModel(DinnerPickerDbContext db) : PageModel
{
    /// <summary>By month, newest first.</summary>
    public IReadOnlyList<IGrouping<string, PickedItem>> Months { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var picks = await db.PickedRecipes
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.PickedAt)
            .ThenByDescending(p => p.SessionId)
            .Select(p => new PickedItem(
                new RecipeListItem(
                    p.RecipeId,
                    p.Recipe!.Title,
                    p.Recipe.Source,
                    p.Recipe.Url,
                    p.Recipe.Image,
                    p.Recipe.TotalTimeMinutes,
                    p.Recipe.Lang),
                p.Session!.Code,
                p.PickedAt,
                p.Session.Participants
                    .Where(other => other.UserId != userId)
                    .OrderBy(other => other.Id)
                    .Select(other => other.DisplayName)
                    .ToList(),
                p.ReplacedAt == null ? null : p.Session.ChosenRecipe!.Title,
                p.ReplacedAt == null ? null : p.Session.ChosenRecipe!.Lang))
            .ToListAsync(cancellationToken);
        Months = [.. picks.GroupBy(pick => pick.Month)];
    }
}
