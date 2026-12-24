using System.Text.Json;
using DinnerPicker.Data.Picking;

namespace DinnerPicker.Tests;

public class PickCardTests
{
    /// <summary>All lines are from the real set.</summary>
    [Theory]
    [InlineData("500 g kartofler, i tern", "Kartofler")]
    [InlineData("2 fed hvidløg", "Hvidløg")]
    [InlineData("1 dåse hakkede tomater", "Hakkede tomater")]
    [InlineData("800 g hakkede tomater på dåse", "Hakkede tomater")]
    [InlineData("12.5 g Honning", "Honning")]
    [InlineData("½ stk Agurk", "Agurk")]
    [InlineData("1½ kg kalvebov, med ben", "Kalvebov")]
    [InlineData("1 håndfuld frisk koriander, eller bredbladet persille", "Koriander")]
    [InlineData("2 øko lime, finterevet skal og saft", "Lime")]
    [InlineData("1 dl cremefraiche 18 %", "Cremefraiche")]
    [InlineData("4 kyllingebryst med skind", "Kyllingebryst")]
    [InlineData("50 g soltørrede tomater i olie, finthakkede", "Soltørrede tomater")]
    [InlineData("1 stk Æg til panering", "Æg")]
    [InlineData("1 spsk Ketchup (step 5)", "Ketchup")]
    [InlineData("1.5 efter behov Smør (trin 1)", "Smør")]
    [InlineData("g Hakket oksekød", "Hakket oksekød")] // no amount in the source
    [InlineData("grillspyd af træ, til kyllingebollerne, kan undlades", "Grillspyd af træ")]
    public void Name_leaves_out_amount_and_notes(string line, string expected)
    {
        Assert.Equal(expected, MainIngredients.Name(line));
    }

    [Fact]
    public void Main_ingredients_are_the_first_six_without_duplicates_and_basics()
    {
        string[] lines =
        [
            "250 g Laksefilet", "150 g Basmatiris", "1 stk Løg", "3 dl Vand til ris", "½ tsk Salt til ris",
            "1 spsk Olivenolie (trin 3)", "salt og friskkværnet peber", "½ løg, i ringe", "1 stk Æble", "20 g Valnødder",
            "75 g Yoghurt", "6 ml Balsamico",
        ];

        Assert.Equal(["Laksefilet", "Basmatiris", "Løg", "Æble", "Valnødder", "Yoghurt"], MainIngredients.From(lines));
    }

    [Fact]
    public void Calories_of_a_real_hellofresh_record_are_read()
    {
        using var nutrition = JsonDocument.Parse(RecipeFixtures.HelloFresh()["nutrition"]!.ToJsonString());

        Assert.Equal(29, PickCard.ReadCalories(nutrition)); // "29.2 kcal"
    }

    [Theory]
    [InlineData("""{"calories": "1207 kcal"}""", 1207)]
    [InlineData("""{"fatContent": "9 g"}""", null)]
    [InlineData("""{"calories": "a lot"}""", null)]
    [InlineData("null", null)]
    [InlineData(null, null)]
    public void Calories_are_null_when_the_source_has_none(string? json, int? expected)
    {
        using var nutrition = json is null ? null : JsonDocument.Parse(json);

        Assert.Equal(expected, PickCard.ReadCalories(nutrition));
    }
}
