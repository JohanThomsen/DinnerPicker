using System.ComponentModel.DataAnnotations;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Pages.Recipes;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Pages.Pick;

/// <summary>A card as the page shows it. pick-swipe.js fills the next ones in, so the wording is made here, once.</summary>
/// <param name="Position">Its place in the session, from 1.</param>
/// <param name="Image">Null without a picture, which HelloFresh also says with an address that has no file name.</param>
/// <param name="ImageSet">The picture in several widths, for srcset. Null when there is only the one.</param>
/// <param name="Facts">Such as "35 min · ~650 kcal · HelloFresh", without what is not known.</param>
public record SwipeCard(
    long RecipeId, int Position, string Title, string? Image, string? ImageSet, string Ingredients, string Facts)
{
    /// <summary>
    /// How wide the picture is on the page, for the browser to choose from <see cref="ImageSet"/>. It follows the widths in
    /// the "swipe" section of pick.css.
    /// </summary>
    public const string ImageSizes =
        "(min-width: 56rem) min(64rem, 100vw - 24rem, (max(42.5rem, 100vh) - 16rem) * 1.5), min(27rem, 100vw - 24px)";

    public static SwipeCard From(PickCard card, int position) => new(
        card.RecipeId,
        position,
        card.Title,
        RecipeListItem.ThumbnailOf(card.Image, 1200),
        RecipeListItem.SourceSetOf(card.Image),
        string.Join(", ", card.MainIngredients),
        string.Join(" · ", new[]
        {
            card.TotalMinutes is { } minutes ? $"{minutes} min" : null,
            card.Calories is { } calories ? $"~{calories} kcal" : null,
            SourceName(card.SourceUrl),
        }.OfType<string>()));

    private static string? SourceName(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var site = uri.Host.StartsWith("www.", StringComparison.Ordinal) ? uri.Host[4..] : uri.Host;
        return site switch
        {
            "hellofresh.dk" => "HelloFresh",
            "valdemarsro.dk" => "Valdemarsro",
            _ => site,
        };
    }
}

public class SessionModel(PickSessionService sessions) : PageModel
{
    public PickSessionDetails Session { get; private set; } = null!;

    /// <summary>The visitor in this session, with their swipes so far. Null until they join.</summary>
    public PickPerson? Me { get; private set; }

    /// <summary>What the visitor has yet to swipe, in the session's order. The page is only shown to them with some left.</summary>
    public IReadOnlyList<SwipeCard> Remaining { get; private set; } = [];

    /// <summary>What the others see. Asked of accounts too, because their user name is their email.</summary>
    [BindProperty]
    [Required(ErrorMessage = "Enter a name.")]
    public string DisplayName { get; set; } = "";

    /// <summary>The next card, or the name form for someone new. With nothing left to swipe, on to the results.</summary>
    public async Task<IActionResult> OnGetAsync(string code, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(code, cancellationToken))
        {
            return NotFound();
        }

        return Me is not null && Remaining.Count == 0
            ? RedirectToPage("/Pick/Results", new { code = Session.Code })
            : Page();
    }

    /// <summary>Joins the session under the name from the form.</summary>
    public async Task<IActionResult> OnPostAsync(string code, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(code, cancellationToken))
        {
            return NotFound();
        }

        if (Me is null)
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            await sessions.JoinAsync(code, PickIdentity.Current(HttpContext), DisplayName, cancellationToken);
        }

        return RedirectToPage(new { code = Session.Code });
    }

    private async Task<bool> LoadAsync(string code, CancellationToken cancellationToken)
    {
        if (await sessions.GetAsync(code, cancellationToken) is not { } session)
        {
            return false;
        }

        Session = session;
        Me = await sessions.FindPersonAsync(code, PickIdentity.Current(HttpContext), cancellationToken);
        if (Me is { } me)
        {
            Remaining = [.. session.Cards
                .Select((card, index) => SwipeCard.From(card, index + 1))
                .Where(card => !me.Swipes.ContainsKey(card.RecipeId))];
        }

        return true;
    }
}
