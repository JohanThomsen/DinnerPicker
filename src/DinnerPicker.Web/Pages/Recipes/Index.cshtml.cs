using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Favourites;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Web.Pages.Recipes;

public record RecipeListItem(
    long Id, string Title, string Source, string Url, string? Image, int? TotalTimeMinutes, string Lang)
{
    public string SourceName => Source switch
    {
        "hellofresh" => "HelloFresh",
        "valdemarsro" => "Valdemarsro",
        _ => Source,
    };

    /// <summary>Wide enough for a tile on a sharp screen.</summary>
    public string? Thumbnail => ThumbnailOf(Image, 600);

    /// <summary>
    /// HelloFresh resizes by URL: 600 px wide is 45 kB instead of 160 kB. Without a height it keeps the picture's own
    /// proportions. Other images stay as they are. Null without a picture, which HelloFresh also says with an address that
    /// has no file name.
    /// </summary>
    public static string? ThumbnailOf(string? image, int width = 480) =>
        image is null || image.EndsWith('/')
            ? null
            : image.Replace("/f_auto,fl_lossy,h_640,q_auto,w_1200/", $"/f_auto,fl_lossy,q_auto,w_{width}/");

    /// <summary>The picture in several widths, for srcset. Null when its source has only the one.</summary>
    public static string? SourceSetOf(string? image) =>
        ThumbnailOf(image) is { } thumbnail && thumbnail != image
            ? string.Join(", ", new[] { 800, 1200, 1600, 2000 }.Select(width => $"{ThumbnailOf(image, width)} {width}w"))
            : null;
}

/// <summary>A recipe with what _RecipeTile shows around it.</summary>
public record RecipeTile(RecipeListItem Recipe, bool IsFavourite, RecipeSwipeStats? SwipeStats);

public class IndexModel(DinnerPickerDbContext db, PickSessionService sessions) : PageModel
{
    public const int PageSize = 30;

    /// <summary>Danish alphabetical order, with æ, ø and å last. PostgreSQL's official images are built with it.</summary>
    private const string TitleOrder = "da-x-icu";

    [BindProperty(Name = "q", SupportsGet = true)]
    public string? Search { get; set; }

    /// <summary>1-based. Bound to "p", because "page" is Razor Pages' own route value.</summary>
    [BindProperty(Name = "p", SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public IReadOnlyList<RecipeListItem> Recipes { get; private set; } = [];

    /// <summary>By recipe id, for the recipes on this page that were ever swiped.</summary>
    public IReadOnlyDictionary<long, RecipeSwipeStats> SwipeStats { get; private set; } =
        new Dictionary<long, RecipeSwipeStats>();

    /// <summary>Ids of the recipes on this page that are the visitor's favourites.</summary>
    public IReadOnlySet<long> Favourites { get; private set; } = new HashSet<long>();

    public int Total { get; private set; }
    public int PageCount => Math.Max(1, (Total + PageSize - 1) / PageSize);

    /// <summary>Nothing has been imported, as opposed to a search that found nothing.</summary>
    public bool NothingImported { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // PostgreSQL refuses text with a NUL character in it.
        Search = Search?.Replace("\0", "").Trim();
        var recipes = db.Recipes.AsNoTracking();

        if (string.IsNullOrEmpty(Search))
        {
            recipes = recipes.OrderBy(r => EF.Functions.Collate(r.Title, TitleOrder)).ThenBy(r => r.Id);
        }
        else
        {
            // The search column knows word endings and ingredients, but only whole words. The title match adds parts
            // of words, which Danish compounds need: "kylling" should find "Kyllingesuppe".
            var titlePattern = $"%{EscapeLike(Search)}%";
            recipes = recipes
                .Where(r => r.SearchVector.Matches(EF.Functions.WebSearchToTsQuery(DinnerPickerDbContext.SearchConfig, Search))
                    || EF.Functions.ILike(r.Title, titlePattern, @"\"))
                .OrderByDescending(r => EF.Functions.ILike(r.Title, titlePattern, @"\"))
                .ThenByDescending(r => r.SearchVector.Rank(
                    EF.Functions.WebSearchToTsQuery(DinnerPickerDbContext.SearchConfig, Search)))
                .ThenBy(r => EF.Functions.Collate(r.Title, TitleOrder))
                .ThenBy(r => r.Id);
        }

        Total = await recipes.CountAsync(cancellationToken);
        NothingImported = Total == 0 && !await db.Recipes.AnyAsync(cancellationToken);
        PageNumber = Math.Clamp(PageNumber, 1, PageCount);

        Recipes = await recipes
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(r => new RecipeListItem(r.Id, r.Title, r.Source, r.Url, r.Image, r.TotalTimeMinutes, r.Lang))
            .ToListAsync(cancellationToken);
        SwipeStats = await sessions.SwipeStatsAsync(Recipes.Select(r => r.Id), cancellationToken);
        Favourites = await db.FavouritesAmongAsync(User, Recipes.Select(r => r.Id), cancellationToken);
    }

    private static string EscapeLike(string text) =>
        text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
