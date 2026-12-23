using System.Text.Json;
using System.Text.Json.Serialization;
using DinnerPicker.Data.Entities;

namespace DinnerPicker.Data.Import;

/// <summary>
/// One line of recipes-dinner.jsonl. Every record has every key, so a missing one is an error: a renamed key must not
/// quietly empty a column. Properties that are not nullable here are never null in the file.
/// </summary>
public class RecipeRecord
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new UtcDateConverter() },
    };

    public required string Id { get; init; }
    public required string Source { get; init; }

    [JsonConverter(typeof(TextOrNumberConverter))]
    public required string SourceId { get; init; }

    public required string Slug { get; init; }
    public required string Url { get; init; }
    public required string Title { get; init; }
    public required string? Description { get; init; }
    public required string[] Intro { get; init; }
    public required string? Image { get; init; }
    public required DateTimeOffset? PublishedAt { get; init; }
    public required DateTimeOffset? ModifiedAt { get; init; }
    public required DateTimeOffset? ScrapedAt { get; init; }
    public required string[] Categories { get; init; }
    public required string[] Keywords { get; init; }
    public required string[] Cuisine { get; init; }
    public required YieldRecord? Yield { get; init; }
    public required TimeRecord? TotalTime { get; init; }
    public required TimeRecord? WorkTime { get; init; }
    public required string? ShelfLife { get; init; }
    public required IngredientRecord[] Ingredients { get; init; }
    public required string[] IngredientsFlat { get; init; }
    public required string[] Instructions { get; init; }
    public required JsonElement? Nutrition { get; init; }
    public required JsonElement? Rating { get; init; }
    public required JsonElement? SchemaTimes { get; init; }
    public required string Lang { get; init; }
    public required VariantRecord[] Variants { get; init; }
    public required string Kind { get; init; }
    public required string? KindReason { get; init; }
    public required string SearchText { get; init; }

    public record YieldRecord(string? Text, decimal? Amount, string? Unit);

    public record TimeRecord(string? Text, int? Minutes);

    public record IngredientRecord(string? Group, string Text);

    public record VariantRecord(
        [property: JsonConverter(typeof(TextOrNumberConverter))] string Id,
        string Title,
        string Url,
        string Lang,
        string? Reason);

    /// <exception cref="JsonException">The line is not a valid record.</exception>
    public static RecipeRecord Parse(string line)
    {
        var record = JsonSerializer.Deserialize<RecipeRecord>(line, JsonOptions)
            ?? throw new JsonException("The line is null, not a record.");

        // The serializer checks properties for null, but not what is inside a list.
        RefuseNullEntries(record.Intro, "intro");
        RefuseNullEntries(record.Categories, "categories");
        RefuseNullEntries(record.Keywords, "keywords");
        RefuseNullEntries(record.Cuisine, "cuisine");
        RefuseNullEntries(record.Ingredients, "ingredients");
        RefuseNullEntries(record.IngredientsFlat, "ingredients_flat");
        RefuseNullEntries(record.Instructions, "instructions");
        RefuseNullEntries(record.Variants, "variants");

        // The JSON columns are only read when they are mapped. Map once here, so a broken one is refused with its line.
        _ = record.ToRecipe();

        // The id is not stored, so the two fields that replace it have to add up to it.
        return record.Id == $"{record.Source}:{record.SourceId}"
            ? record
            : throw new JsonException(
                $"The id \"{record.Id}\" does not match source \"{record.Source}\" and source_id \"{record.SourceId}\".");
    }

    /// <summary>A new, untracked entity with its child rows. docs/schema.md has the mapping.</summary>
    public Recipe ToRecipe()
    {
        var recipe = new Recipe
        {
            Source = Source,
            SourceId = SourceId,
            Slug = Slug,
            Url = Url,
            Title = Title,
            Description = Description,
            Intro = Intro,
            Image = Image,
            PublishedAt = PublishedAt,
            ModifiedAt = ModifiedAt,
            ScrapedAt = ScrapedAt,
            Categories = Categories,
            Keywords = Keywords,
            Cuisine = Cuisine,
            YieldText = Yield?.Text,
            YieldAmount = Yield?.Amount,
            YieldUnit = Yield?.Unit,
            TotalTimeText = TotalTime?.Text,
            TotalTimeMinutes = TotalTime?.Minutes,
            WorkTimeText = WorkTime?.Text,
            WorkTimeMinutes = WorkTime?.Minutes,
            ShelfLife = ShelfLife,
            Nutrition = ToDocument(Nutrition),
            SourceRating = ToDocument(Rating),
            SchemaTimes = ToDocument(SchemaTimes),
            Lang = Lang,
            Kind = Kind,
            KindReason = KindReason,
            IngredientsText = string.Join('\n', IngredientsFlat),
            SearchText = SearchText,
        };
        recipe.Ingredients.AddRange(Ingredients.Select((ingredient, position) => new RecipeIngredient
        {
            Position = position,
            GroupName = ingredient.Group,
            Text = ingredient.Text,
        }));
        recipe.Steps.AddRange(Instructions.Select((text, position) => new RecipeStep { Position = position, Text = text }));
        recipe.Variants.AddRange(Variants.Select((variant, position) => new RecipeVariant
        {
            Position = position,
            SourceId = variant.Id,
            Title = variant.Title,
            Url = variant.Url,
            Lang = variant.Lang,
            Reason = variant.Reason,
        }));
        return recipe;
    }

    private static void RefuseNullEntries(object?[] list, string name)
    {
        if (list.Contains(null))
        {
            throw new JsonException($"The list \"{name}\" has an entry that is null.");
        }
    }

    private static JsonDocument? ToDocument(JsonElement? element) =>
        element is { } value ? JsonSerializer.SerializeToDocument(value) : null;
}
