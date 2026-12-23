using System.Text.Json;
using System.Text.Json.Nodes;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Import;

namespace DinnerPicker.Tests;

public class RecipeRecordTests
{
    [Fact]
    public void HelloFresh_record_maps_to_the_schema()
    {
        var recipe = Map(RecipeFixtures.HelloFresh());

        Assert.Equal("hellofresh", recipe.Source);
        Assert.Equal("5f44a9fc58af250044308b8f", recipe.SourceId);
        Assert.Equal("basilikumkylling-5f44a9fc58af250044308b8f", recipe.Slug);
        Assert.Equal("Basilikumkylling med gulerodsmos & æblesalat", recipe.Title);
        Assert.Empty(recipe.Intro);
        Assert.Empty(recipe.Categories);
        Assert.Equal(["Svensk"], recipe.Keywords);
        Assert.Equal(["Svensk"], recipe.Cuisine);
        Assert.Equal(new DateTimeOffset(2020, 8, 25, 6, 4, 44, TimeSpan.Zero), recipe.PublishedAt);
        Assert.Equal(("2 personer", 2m, "personer"), (recipe.YieldText, recipe.YieldAmount, recipe.YieldUnit));
        Assert.Equal(("45 min.", 45), (recipe.TotalTimeText, recipe.TotalTimeMinutes));
        Assert.Null(recipe.WorkTimeText);
        Assert.Null(recipe.WorkTimeMinutes);
        Assert.Null(recipe.ShelfLife);
        Assert.Equal("29.2 kcal", recipe.Nutrition!.RootElement.GetProperty("calories").GetString());
        Assert.Equal("1815", recipe.SourceRating!.RootElement.GetProperty("count").GetString());
        Assert.Null(recipe.SchemaTimes);
        Assert.Equal("12.5 g Honning\n150 g Crème fraiche\n25 ml Sojasauce", recipe.IngredientsText);
        Assert.Equal([(0, "12.5 g Honning"), (1, "150 g Crème fraiche"), (2, "25 ml Sojasauce")],
            recipe.Ingredients.Select(i => (i.Position, i.Text)));
        Assert.All(recipe.Ingredients, i => Assert.Null(i.GroupName));
        Assert.Equal([0, 1], recipe.Steps.Select(s => s.Position));

        var variant = Assert.Single(recipe.Variants);
        Assert.Equal(("622f6ff5bf59786901171112", "sv"), (variant.SourceId, variant.Lang));
    }

    [Fact]
    public void Valdemarsro_record_maps_to_the_schema()
    {
        var recipe = Map(RecipeFixtures.Valdemarsro());

        Assert.Equal("valdemarsro", recipe.Source);
        Assert.Equal("72708", recipe.SourceId); // an integer in the file
        Assert.Equal(2, recipe.Intro.Length);
        Assert.Equal(["Aftensmad"], recipe.Categories);
        Assert.Equal(6, recipe.Keywords.Length);
        Assert.Empty(recipe.Cuisine);
        Assert.Equal(("30 min.", 30), (recipe.WorkTimeText, recipe.WorkTimeMinutes));
        Assert.Null(recipe.Nutrition);
        Assert.Null(recipe.SourceRating);
        Assert.Equal("PT45M", recipe.SchemaTimes!.RootElement.GetProperty("cookTime").GetString());
        Assert.Equal(
            [(0, null), (1, null), (2, "Til servering"), (3, "Til servering")],
            recipe.Ingredients.Select(i => (i.Position, i.GroupName)));
        Assert.Equal("72749", Assert.Single(recipe.Variants).SourceId); // an integer too
    }

    [Theory]
    [InlineData("2022-05-30", "2022-05-30T00:00:00Z")]
    [InlineData("2022-05-30T10:43:56.000Z", "2022-05-30T10:43:56Z")]
    [InlineData("2022-05-30T10:43:56+02:00", "2022-05-30T08:43:56Z")]
    public void Dates_become_UTC(string inFile, string expected)
    {
        var record = RecipeFixtures.HelloFresh();
        record["modified_at"] = inFile;

        var modifiedAt = Map(record).ModifiedAt!.Value;

        Assert.Equal(DateTimeOffset.Parse(expected), modifiedAt);
        Assert.Equal(TimeSpan.Zero, modifiedAt.Offset);
    }

    [Fact]
    public void Nulls_and_empty_lists_are_accepted()
    {
        var record = RecipeFixtures.HelloFresh();
        foreach (var name in (string[])["description", "image", "modified_at", "shelf_life", "nutrition", "rating", "schema_times"])
        {
            record[name] = null;
        }

        foreach (var name in (string[])["keywords", "cuisine", "ingredients", "ingredients_flat", "instructions", "variants"])
        {
            record[name] = new JsonArray();
        }

        record["yield"]!["amount"] = null;
        record["total_time"]!["text"] = null;
        record["total_time"]!["minutes"] = null;

        var recipe = Map(record);

        Assert.Null(recipe.ModifiedAt);
        Assert.Null(recipe.Nutrition);
        Assert.Null(recipe.SourceRating);
        Assert.Null(recipe.YieldAmount);
        Assert.Null(recipe.TotalTimeMinutes);
        Assert.Empty(recipe.Ingredients);
        Assert.Equal("", recipe.IngredientsText);
    }

    [Fact]
    public void Missing_key_null_title_wrong_id_and_bad_date_are_refused()
    {
        AssertRefused(r => r.Remove("ingredients"), "ingredients");
        AssertRefused(r => r["title"] = null, "title");
        AssertRefused(r => r["id"] = "hellofresh:other", "does not match");
        AssertRefused(r => r["modified_at"] = "in May", "in May");
        AssertRefused(r => r["ingredients"]![0]!.AsObject().Remove("text"), "text");
    }

    [Theory]
    [InlineData("intro")]
    [InlineData("categories")]
    [InlineData("keywords")]
    [InlineData("cuisine")]
    [InlineData("ingredients")]
    [InlineData("ingredients_flat")]
    [InlineData("instructions")]
    [InlineData("variants")]
    public void Null_entry_in_a_list_is_refused(string list)
    {
        AssertRefused(r => r[list]!.AsArray().Add(null), $"\"{list}\"");
    }

    [Fact]
    public void Broken_text_in_a_json_column_is_refused()
    {
        // Half of a surrogate pair, which no string can hold.
        var line = RecipeFixtures.HelloFresh().ToJsonString().Replace("29.2 kcal", @"\ud800");

        Assert.Throws<JsonException>(() => RecipeRecord.Parse(line));
    }

    private static void AssertRefused(Action<JsonObject> spoil, string reason)
    {
        var record = RecipeFixtures.HelloFresh();
        spoil(record);

        var error = Assert.Throws<JsonException>(() => RecipeRecord.Parse(record.ToJsonString()));
        Assert.Contains(reason, error.Message);
    }

    private static Recipe Map(JsonObject record) => RecipeRecord.Parse(record.ToJsonString()).ToRecipe();
}
