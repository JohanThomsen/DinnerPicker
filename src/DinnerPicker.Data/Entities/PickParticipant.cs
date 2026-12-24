namespace DinnerPicker.Data.Entities;

/// <summary>Someone taking part in a session: a logged-in user or a guest, never both.</summary>
public class PickParticipant
{
    public const int DisplayNameMaxLength = 40;

    public long Id { get; set; }
    public long SessionId { get; set; }
    public required string DisplayName { get; set; }

    public string? UserId { get; set; }

    /// <summary>The guest's cookie. Whoever has it is this participant, so never show it to others.</summary>
    public string? GuestToken { get; set; }

    /// <summary>Started the session, so makes the final selection.</summary>
    public bool IsCreator { get; set; }

    /// <summary>Set by the database on insert.</summary>
    public DateTimeOffset JoinedAt { get; set; }

    public PickSession? Session { get; set; }
    public ApplicationUser? User { get; set; }
    public List<PickSwipe> Swipes { get; } = [];
}
