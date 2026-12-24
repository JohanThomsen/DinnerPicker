namespace DinnerPicker.Data.Entities;

/// <summary>
/// A dinner that was chosen in a session this user took part in, whoever chose it. Kept when the choice changes.
/// </summary>
public class PickedRecipe
{
    public required string UserId { get; set; }
    public long SessionId { get; set; }
    public long RecipeId { get; set; }
    public DateTimeOffset PickedAt { get; set; }

    /// <summary>When another recipe was chosen instead. Null for the dinner that stands.</summary>
    public DateTimeOffset? ReplacedAt { get; set; }

    public ApplicationUser? User { get; set; }
    public PickSession? Session { get; set; }
    public Recipe? Recipe { get; set; }
}
