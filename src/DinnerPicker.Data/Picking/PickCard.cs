using System.Globalization;
using System.Text.Json;

namespace DinnerPicker.Data.Picking;

/// <summary>What people see of a recipe while picking.</summary>
/// <param name="Calories">In kcal per serving, as the source says. Null when it does not say.</param>
/// <param name="SourceUrl">The recipe on the site it comes from.</param>
public record PickCard(
    long RecipeId,
    string Title,
    string? Image,
    IReadOnlyList<string> MainIngredients,
    int? Calories,
    int? TotalMinutes,
    string SourceUrl)
{
    /// <summary>Reads {"calories": "473 kcal"}, the way HelloFresh writes it.</summary>
    public static int? ReadCalories(JsonDocument? nutrition) =>
        nutrition?.RootElement is { ValueKind: JsonValueKind.Object } values
        && values.TryGetProperty("calories", out var calories)
        && calories.ValueKind == JsonValueKind.String
        && calories.GetString()!.Split(' ') is [var amount, "kcal"]
        && decimal.TryParse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var kcal)
            ? (int)Math.Round(kcal, MidpointRounding.AwayFromZero)
            : null;
}
