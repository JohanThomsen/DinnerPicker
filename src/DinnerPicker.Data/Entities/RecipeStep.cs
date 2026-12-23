namespace DinnerPicker.Data.Entities;

public class RecipeStep
{
    public long RecipeId { get; set; }

    /// <summary>0-based.</summary>
    public int Position { get; set; }
    public required string Text { get; set; }

    public Recipe? Recipe { get; set; }
}
