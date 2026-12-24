namespace DinnerPicker.Data.Picking;

/// <summary>Ids of <see cref="FoodTypes"/>. Nothing included means anything goes that is not excluded.</summary>
public record PickFilter(IReadOnlyList<string> Include, IReadOnlyList<string> Exclude);

/// <summary>Who someone is across requests: a logged-in user or a guest.</summary>
public record PickerKey
{
    private PickerKey()
    {
    }

    public string? UserId { get; private init; }
    public string? GuestToken { get; private init; }

    public static PickerKey User(string userId) => new() { UserId = userId };

    public static PickerKey Guest(string token) => new() { GuestToken = token };
}

/// <param name="Cards">In the order to swipe them.</param>
/// <param name="Participants">In the order they joined, the creator first.</param>
/// <param name="ChosenRecipeId">The final selection, null until it is made.</param>
public record PickSessionDetails(
    string Code,
    DateTimeOffset CreatedAt,
    PickFilter Filter,
    IReadOnlyList<PickCard> Cards,
    IReadOnlyList<PickPerson> Participants,
    long? ChosenRecipeId);

/// <param name="IsCreator">Makes the final selection.</param>
/// <param name="Swipes">Recipe id to liked, for the cards this person has swiped so far.</param>
public record PickPerson(long Id, string DisplayName, bool IsCreator, IReadOnlyDictionary<long, bool> Swipes);

/// <param name="People">In the order they joined, the creator first.</param>
/// <param name="OnlyOneLiker">Ids of the recipes that exactly one person liked.</param>
/// <param name="CardCount">How many recipes there are to swipe.</param>
public record PickResults(
    IReadOnlyList<PersonLikes> People,
    IReadOnlySet<long> OnlyOneLiker,
    int CardCount,
    long? ChosenRecipeId);

/// <param name="Liked">In the session's order.</param>
public record PersonLikes(PickPerson Person, IReadOnlyList<PickCard> Liked);

/// <summary>How a swipe or a final selection went.</summary>
public enum PickOutcome
{
    Done,
    NoSuchSession,

    /// <summary>To swipe, join first. To choose, be the creator.</summary>
    NotAllowed,

    /// <summary>The recipe is not one of the session's.</summary>
    NoSuchRecipe,
}
