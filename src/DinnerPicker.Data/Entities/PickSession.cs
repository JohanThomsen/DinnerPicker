namespace DinnerPicker.Data.Entities;

/// <summary>One round of picking dinner. Everyone who opens its link swipes through the same recipes in the same order.</summary>
public class PickSession
{
    public const int CodeLength = 8;
    public const int DefaultRecipeCount = 25;

    public long Id { get; set; }

    /// <summary>The unguessable part of the link: /pick/{code}.</summary>
    public required string Code { get; set; }

    /// <summary>Set by the database on insert.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Null when a guest started it. Who may choose is <see cref="PickParticipant.IsCreator"/>.</summary>
    public string? CreatedByUserId { get; set; }

    /// <summary>Ids of <see cref="Picking.FoodTypes"/>, as they were chosen.</summary>
    public string[] IncludedTypes { get; set; } = [];
    public string[] ExcludedTypes { get; set; } = [];

    /// <summary>How many recipes were asked for. <see cref="Recipes"/> has fewer when not that many passed.</summary>
    public int RecipeCount { get; set; } = DefaultRecipeCount;

    /// <summary>The final selection, null until the creator makes it.</summary>
    public long? ChosenRecipeId { get; set; }

    public ApplicationUser? CreatedByUser { get; set; }
    public Recipe? ChosenRecipe { get; set; }
    public List<PickSessionRecipe> Recipes { get; } = [];
    public List<PickParticipant> Participants { get; } = [];
}
