namespace DinnerPicker.Data.Entities;

public class RecipeIngredient
{
    public long RecipeId { get; set; }

    /// <summary>0-based place in the recipe's whole ingredient list, across groups.</summary>
    public int Position { get; set; }

    /// <summary>Heading the line belongs under ("Til servering"), or null.</summary>
    public string? GroupName { get; set; }
    public required string Text { get; set; }

    public Recipe? Recipe { get; set; }
}
