using System.ComponentModel.DataAnnotations;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Pages.Pick;

public class IndexModel(PickSessionService sessions) : PageModel
{
    public const string Yes = "yes";
    public const string No = "no";

    public IReadOnlyList<FoodType> FoodTypes => Data.Picking.FoodTypes.All;

    /// <summary>Food type id to <see cref="Yes"/> or <see cref="No"/>. Anything else means either way.</summary>
    [BindProperty]
    public Dictionary<string, string?> Food { get; set; } = [];

    [BindProperty]
    [Required(ErrorMessage = "Write your name, so the others can see who liked what.")]
    public string? DisplayName { get; set; }

    /// <summary>How many recipes to swipe through, one of <see cref="PickSessionService.RecipeCounts"/>.</summary>
    [BindProperty]
    public int RecipeCount { get; set; } = PickSession.DefaultRecipeCount;

    /// <summary>How many recipes match the filter as the page shows it.</summary>
    public int Count { get; private set; }

    public bool TooFew => Count < RecipeCount;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        DisplayName = await sessions.LastNameAsync(PickIdentity.Current(HttpContext), cancellationToken);
        Count = await sessions.CountAsync(Filter(), cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!PickSessionService.RecipeCounts.Contains(RecipeCount))
        {
            return BadRequest();
        }

        var filter = Filter();
        Count = await sessions.CountAsync(filter, cancellationToken);
        if (TooFew || !ModelState.IsValid)
        {
            return Page();
        }

        var code = await sessions.CreateAsync(
            filter, RecipeCount, PickIdentity.Current(HttpContext), DisplayName!, cancellationToken);
        return code is null ? Page() : RedirectToPage("/Pick/Session", new { code });
    }

    public string? Choice(FoodType type) => Food.GetValueOrDefault(type.Id);

    private PickFilter Filter() => new(Chosen(Yes), Chosen(No));

    private string[] Chosen(string choice) =>
        [.. FoodTypes.Where(type => Choice(type) == choice).Select(type => type.Id)];
}
