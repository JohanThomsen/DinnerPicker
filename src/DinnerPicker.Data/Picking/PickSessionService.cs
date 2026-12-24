using System.Security.Cryptography;
using DinnerPicker.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Data.Picking;

/// <summary>Everything the pick pages do with a session. Lives beside the data because it needs nothing of the web.</summary>
public class PickSessionService(DinnerPickerDbContext db)
{
    /// <summary>How many recipes someone can ask for, fewest first.</summary>
    public static readonly IReadOnlyList<int> RecipeCounts = [10, 15, 20, 25, 30, 40, 50];

    /// <summary>No 0, 1, i, l or o, which look alike when someone types the link.</summary>
    private const string CodeAlphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    /// <summary>
    /// Draws <paramref name="recipeCount"/> recipes that pass the filter, or all of them when there are fewer, and
    /// starts a session with the creator as its first participant.
    /// Returns its code, or null when no recipe passes. Unknown food types are ignored.
    /// </summary>
    public async Task<string?> CreateAsync(
        PickFilter filter,
        int recipeCount,
        PickerKey creator,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var included = KnownTypes(filter.Include);
        var excluded = KnownTypes(filter.Exclude);
        var recipeIds = await DrawAsync(included, excluded, recipeCount, cancellationToken);
        if (recipeIds.Count == 0)
        {
            return null;
        }

        var session = new PickSession
        {
            Code = RandomNumberGenerator.GetString(CodeAlphabet, PickSession.CodeLength),
            CreatedByUserId = creator.UserId,
            IncludedTypes = [.. included.Select(type => type.Id)],
            ExcludedTypes = [.. excluded.Select(type => type.Id)],
            RecipeCount = recipeCount,
        };
        session.Recipes.AddRange(recipeIds.Select((id, position) =>
            new PickSessionRecipe { Position = position, RecipeId = id }));
        session.Participants.Add(new PickParticipant
        {
            DisplayName = CleanName(displayName),
            UserId = creator.UserId,
            GuestToken = creator.GuestToken,
            IsCreator = true,
        });
        db.PickSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return session.Code;
    }

    /// <summary>How many recipes pass the filter, so could be drawn. Unknown food types are ignored.</summary>
    public async Task<int> CountAsync(PickFilter filter, CancellationToken cancellationToken = default) =>
        (await PassingAsync(KnownTypes(filter.Include), KnownTypes(filter.Exclude), cancellationToken)).Length;

    /// <summary>The name this person used in the latest session they joined, or null when they never did.</summary>
    public Task<string?> LastNameAsync(PickerKey picker, CancellationToken cancellationToken = default) =>
        db.PickParticipants
            .Where(p => picker.UserId != null ? p.UserId == picker.UserId : p.GuestToken == picker.GuestToken)
            .OrderByDescending(p => p.Id)
            .Select(p => p.DisplayName)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>The session with its cards and participants, or null when there is none with this code.</summary>
    public async Task<PickSessionDetails?> GetAsync(string code, CancellationToken cancellationToken = default)
    {
        if (await FindSessionAsync(code, cancellationToken) is not { } session)
        {
            return null;
        }

        return new PickSessionDetails(
            session.Code,
            session.CreatedAt,
            new PickFilter(session.IncludedTypes, session.ExcludedTypes),
            await CardsAsync(session.Id, cancellationToken),
            await PeopleAsync(db.PickParticipants.Where(p => p.SessionId == session.Id), cancellationToken),
            session.ChosenRecipeId);
    }

    /// <summary>Who this is in the session, with their swipes so far. Null when they have not joined.</summary>
    public async Task<PickPerson?> FindPersonAsync(
        string code, PickerKey picker, CancellationToken cancellationToken = default) =>
        (await PeopleAsync(Participant(Normalize(code), picker), cancellationToken)).SingleOrDefault();

    /// <summary>
    /// Adds the person to the session. Someone who is already in it stays as they are, name included.
    /// Null when there is no such session.
    /// </summary>
    public async Task<PickPerson?> JoinAsync(
        string code, PickerKey picker, string displayName, CancellationToken cancellationToken = default)
    {
        if (await FindSessionAsync(code, cancellationToken) is not { } session)
        {
            return null;
        }

        // One statement, so that a double click cannot join twice or fail.
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO pick_participants (session_id, display_name, user_id, guest_token, is_creator)
            VALUES ({session.Id}, {CleanName(displayName)}, {picker.UserId}, {picker.GuestToken}, false)
            ON CONFLICT DO NOTHING
            """,
            cancellationToken);
        return await FindPersonAsync(code, picker, cancellationToken);
    }

    /// <summary>
    /// Saves what a participant thinks of a recipe, replacing what they said before. Every call is also kept in
    /// swipe_events.
    /// </summary>
    public async Task<PickOutcome> SwipeAsync(
        string code, PickerKey picker, long recipeId, bool liked, CancellationToken cancellationToken = default)
    {
        if (await FindSessionAsync(code, cancellationToken) is not { } session)
        {
            return PickOutcome.NoSuchSession;
        }

        var participantId = await Participant(session.Code, picker)
            .Select(p => (long?)p.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (participantId is null)
        {
            return PickOutcome.NotAllowed;
        }

        if (!await HasRecipeAsync(session.Id, recipeId, cancellationToken))
        {
            return PickOutcome.NoSuchRecipe;
        }

        // One statement, so that the answer and its place in the history are saved together or not at all.
        await db.Database.ExecuteSqlAsync(
            $"""
            WITH answer AS (
                INSERT INTO pick_swipes (participant_id, recipe_id, liked, swiped_at)
                VALUES ({participantId}, {recipeId}, {liked}, now())
                ON CONFLICT (participant_id, recipe_id) DO UPDATE SET liked = excluded.liked, swiped_at = excluded.swiped_at
                RETURNING participant_id, recipe_id, liked, swiped_at
            )
            INSERT INTO swipe_events (recipe_id, session_id, participant_id, liked, swiped_at)
            SELECT recipe_id, {session.Id}, participant_id, liked, swiped_at FROM answer
            """,
            cancellationToken);
        return PickOutcome.Done;
    }

    /// <summary>
    /// How these recipes did in all sessions together, by recipe id. One that was never swiped is not in it.
    /// </summary>
    public Task<Dictionary<long, RecipeSwipeStats>> SwipeStatsAsync(
        IEnumerable<long> recipeIds, CancellationToken cancellationToken = default)
    {
        // By id and not as a join: then PostgreSQL only counts the swipes of these recipes.
        var ids = recipeIds.Distinct().ToArray();
        return db.RecipeSwipeStats
            .AsNoTracking()
            .Where(s => ids.Contains(s.RecipeId))
            .ToDictionaryAsync(s => s.RecipeId, cancellationToken);
    }

    /// <summary>What each participant liked, or null when there is no such session.</summary>
    public async Task<PickResults?> ResultsAsync(string code, CancellationToken cancellationToken = default)
    {
        if (await GetAsync(code, cancellationToken) is not { } session)
        {
            return null;
        }

        var people = session.Participants
            .Select(person => new PersonLikes(
                person,
                [.. session.Cards.Where(card => person.Swipes.GetValueOrDefault(card.RecipeId))]))
            .ToList();
        var onlyOneLiker = people
            .SelectMany(person => person.Liked)
            .CountBy(card => card.RecipeId)
            .Where(likes => likes.Value == 1)
            .Select(likes => likes.Key)
            .ToHashSet();
        return new PickResults(people, onlyOneLiker, session.Cards.Count, session.ChosenRecipeId);
    }

    /// <summary>
    /// Makes the final selection, or changes it. Only the creator may. Every logged-in participant gets it in
    /// picked_recipes, where an earlier choice stays, marked as replaced.
    /// </summary>
    public async Task<PickOutcome> ChooseAsync(
        string code, long recipeId, PickerKey picker, CancellationToken cancellationToken = default)
    {
        if (await FindSessionAsync(code, cancellationToken) is not { } session)
        {
            return PickOutcome.NoSuchSession;
        }

        if (!await Participant(session.Code, picker).AnyAsync(p => p.IsCreator, cancellationToken))
        {
            return PickOutcome.NotAllowed;
        }

        if (!await HasRecipeAsync(session.Id, recipeId, cancellationToken))
        {
            return PickOutcome.NoSuchRecipe;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // First, because it locks the session: of two choices at once, the second waits here and then sees the first.
        await db.PickSessions
            .Where(s => s.Id == session.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.ChosenRecipeId, recipeId), cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"""
            UPDATE picked_recipes SET replaced_at = now()
            WHERE session_id = {session.Id} AND recipe_id <> {recipeId} AND replaced_at IS NULL
            """,
            cancellationToken);
        // A recipe that is chosen again after another one stands again, as of now.
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO picked_recipes (user_id, session_id, recipe_id, picked_at)
            SELECT user_id, session_id, {recipeId}, now() FROM pick_participants
            WHERE session_id = {session.Id} AND user_id IS NOT NULL
            ON CONFLICT (user_id, session_id, recipe_id) DO UPDATE SET picked_at = excluded.picked_at, replaced_at = NULL
            WHERE picked_recipes.replaced_at IS NOT NULL
            """,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return PickOutcome.Done;
    }

    /// <summary>Random dinners. Ones without an image only come in when those with one do not reach the count.</summary>
    private async Task<List<long>> DrawAsync(
        IReadOnlyCollection<FoodType> included,
        IReadOnlyCollection<FoodType> excluded,
        int count,
        CancellationToken cancellationToken)
    {
        var passing = await PassingAsync(included, excluded, cancellationToken);
        Random.Shared.Shuffle(passing);
        return [.. passing.OrderByDescending(r => r.HasImage).Take(count).Select(r => r.Id)];
    }

    /// <summary>
    /// The dinners that pass. The word lists live in code, so this reads all few thousand recipes and filters here.
    /// </summary>
    private async Task<(long Id, bool HasImage)[]> PassingAsync(
        IReadOnlyCollection<FoodType> included,
        IReadOnlyCollection<FoodType> excluded,
        CancellationToken cancellationToken)
    {
        var dinners = await db.Recipes
            .Where(r => r.Kind == "dinner")
            .Select(r => new { r.Id, HasImage = r.Image != null, r.IngredientsText, r.Keywords })
            .ToListAsync(cancellationToken);
        return [.. dinners
            .Select(r => new { r.Id, r.HasImage, r.Keywords, Ingredients = r.IngredientsText.Split('\n') })
            // A few recipes came without their ingredients, so there is no telling what is in them.
            .Where(r => r.Ingredients.Any(MainIngredients.IsMain))
            .Where(r => FoodTypes.Pass(included, excluded, r.Ingredients, r.Keywords))
            .Select(r => (r.Id, r.HasImage))];
    }

    private Task<PickSession?> FindSessionAsync(string code, CancellationToken cancellationToken)
    {
        var normalized = Normalize(code);
        return db.PickSessions.AsNoTracking().SingleOrDefaultAsync(s => s.Code == normalized, cancellationToken);
    }

    private IQueryable<PickParticipant> Participant(string code, PickerKey picker) =>
        db.PickParticipants.Where(p => p.Session!.Code == code
            && (picker.UserId != null ? p.UserId == picker.UserId : p.GuestToken == picker.GuestToken));

    private Task<bool> HasRecipeAsync(long sessionId, long recipeId, CancellationToken cancellationToken) =>
        db.PickSessions.AnyAsync(
            s => s.Id == sessionId && s.Recipes.Any(r => r.RecipeId == recipeId), cancellationToken);

    private async Task<List<PickCard>> CardsAsync(long sessionId, CancellationToken cancellationToken)
    {
        var recipes = await db.PickSessions
            .Where(s => s.Id == sessionId)
            .SelectMany(s => s.Recipes)
            .OrderBy(r => r.Position)
            .Select(r => new
            {
                r.RecipeId,
                r.Recipe!.Title,
                r.Recipe.Image,
                r.Recipe.IngredientsText,
                r.Recipe.Nutrition,
                r.Recipe.TotalTimeMinutes,
                r.Recipe.Url,
            })
            .ToListAsync(cancellationToken);
        return [.. recipes.Select(r => new PickCard(
            r.RecipeId,
            r.Title,
            r.Image,
            MainIngredients.From(r.IngredientsText.Split('\n')),
            PickCard.ReadCalories(r.Nutrition),
            r.TotalTimeMinutes,
            r.Url))];
    }

    private static async Task<List<PickPerson>> PeopleAsync(
        IQueryable<PickParticipant> participants, CancellationToken cancellationToken)
    {
        var people = await participants
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.DisplayName,
                p.IsCreator,
                Swipes = p.Swipes.Select(s => new { s.RecipeId, s.Liked }).ToList(),
            })
            .ToListAsync(cancellationToken);
        return [.. people.Select(p => new PickPerson(
            p.Id, p.DisplayName, p.IsCreator, p.Swipes.ToDictionary(s => s.RecipeId, s => s.Liked)))];
    }

    private static FoodType[] KnownTypes(IEnumerable<string> ids) =>
        [.. ids.Distinct().Select(FoodTypes.Find).OfType<FoodType>()];

    // Phones like to start with a capital.
    private static string Normalize(string code) => code.ToLowerInvariant();

    private static string CleanName(string name)
    {
        var clean = string.Concat(name.Where(c => !char.IsControl(c))).Trim();
        if (clean.Length > PickParticipant.DisplayNameMaxLength)
        {
            // Not in the middle of an emoji, which is two characters here.
            var length = PickParticipant.DisplayNameMaxLength;
            clean = clean[..(char.IsHighSurrogate(clean[length - 1]) ? length - 1 : length)].Trim();
        }

        return clean.Length == 0 ? "Guest" : clean;
    }
}
