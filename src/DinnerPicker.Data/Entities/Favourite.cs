namespace DinnerPicker.Data.Entities;

public class Favourite
{
    public required string UserId { get; set; }
    public long RecipeId { get; set; }

    /// <summary>Set by the database on insert.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    public ApplicationUser? User { get; set; }
    public Recipe? Recipe { get; set; }
}
