namespace DinnerPicker.Data.Entities;

/// <summary>How a recipe does with everyone who ever swiped it. A view over <see cref="SwipeEvent"/>.</summary>
public class RecipeSwipeStats
{
    public long RecipeId { get; private set; }

    /// <summary>Never 0: a recipe that nobody swiped has no row.</summary>
    public int TimesSwiped { get; private set; }
    public int Likes { get; private set; }
    public int Passes { get; private set; }
    public DateTimeOffset LastSwipedAt { get; private set; }
}
