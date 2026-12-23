namespace DinnerPicker.Data.Entities;

/// <summary>A DinnerPicker user's rating. The score from the source site is <see cref="Recipe.SourceRating"/>.</summary>
public class Rating
{
    public const short MinStars = 1;
    public const short MaxStars = 5;

    public required string UserId { get; set; }
    public long RecipeId { get; set; }
    public short Stars { get; set; }

    /// <summary>Set by the database on insert.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set by the database on insert; whoever changes the stars sets it again.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser? User { get; set; }
    public Recipe? Recipe { get; set; }
}
