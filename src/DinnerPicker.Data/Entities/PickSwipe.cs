namespace DinnerPicker.Data.Entities;

/// <summary>What a participant thought of a recipe. Swiping it again replaces the answer.</summary>
public class PickSwipe
{
    public long ParticipantId { get; set; }
    public long RecipeId { get; set; }
    public bool Liked { get; set; }
    public DateTimeOffset SwipedAt { get; set; }

    public PickParticipant? Participant { get; set; }
    public Recipe? Recipe { get; set; }
}
