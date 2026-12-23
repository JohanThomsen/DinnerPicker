namespace DinnerPicker.Data.Entities;

/// <summary>A near-duplicate that was folded into the recipe. It is not a recipe in this database, only a link out.</summary>
public class RecipeVariant
{
    public long RecipeId { get; set; }

    /// <summary>0-based.</summary>
    public int Position { get; set; }

    /// <summary>The variant's id at the recipe's source.</summary>
    public required string SourceId { get; set; }
    public required string Title { get; set; }
    public required string Url { get; set; }
    public required string Lang { get; set; }
    public string? Reason { get; set; }

    public Recipe? Recipe { get; set; }
}
