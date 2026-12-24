namespace DinnerPicker.Data.Entities;

/// <summary>A recipe drawn for a session.</summary>
public class PickSessionRecipe
{
    public long SessionId { get; set; }

    /// <summary>0-based place in the session's order.</summary>
    public int Position { get; set; }
    public long RecipeId { get; set; }

    public PickSession? Session { get; set; }
    public Recipe? Recipe { get; set; }
}
