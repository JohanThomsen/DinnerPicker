namespace DinnerPicker.Data.Entities;

/// <summary>
/// One swipe on a recipe, kept for good. <see cref="PickSwipe"/> has only the latest answer; this has them all, also
/// the ones that were undone and swiped again. Rows are only ever added.
/// </summary>
public class SwipeEvent
{
    public long Id { get; set; }
    public long RecipeId { get; set; }

    /// <summary>Null when the session is gone.</summary>
    public long? SessionId { get; set; }

    /// <summary>Null when the participant is gone, such as after deleting their account.</summary>
    public long? ParticipantId { get; set; }

    public bool Liked { get; set; }
    public DateTimeOffset SwipedAt { get; set; }

    public Recipe? Recipe { get; set; }
    public PickSession? Session { get; set; }
    public PickParticipant? Participant { get; set; }
}
