using System.Text.Json.Nodes;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Import;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public class RecipeImporterTests(DatabaseFixture database)
{
    [Fact]
    public async Task Rerun_changes_nothing()
    {
        JsonObject[] records = [RecipeFixtures.HelloFresh().WithNewId(), RecipeFixtures.Valdemarsro().WithNewId()];

        AssertCounts(await ImportAsync(records), inserted: 2);
        AssertCounts(await ImportAsync(records), unchanged: 2);

        var recipe = await LoadAsync(records[1]);
        Assert.Equal(4, recipe.Ingredients.Count);
        Assert.Equal(2, recipe.Steps.Count);
        Assert.Single(recipe.Variants);
    }

    [Fact]
    public async Task Changed_record_updates_its_row_and_replaces_its_children()
    {
        var record = RecipeFixtures.Valdemarsro().WithNewId();
        await ImportAsync([record]);
        var before = await LoadAsync(record);
        await using (var db = database.CreateContext())
        {
            var user = new ApplicationUser { UserName = Guid.NewGuid().ToString() };
            db.Favourites.Add(new Favourite { UserId = user.Id, User = user, RecipeId = before.Id });
            await db.SaveChangesAsync();
        }

        record["title"] = "Ny titel";
        record["keywords"] = new JsonArray("Ny");
        record["schema_times"]!["cookTime"] = "PT1H";
        record["ingredients"] = new JsonArray(
            new JsonObject { ["group"] = "Ny gruppe", ["text"] = "1 gulerod" },
            new JsonObject { ["group"] = null, ["text"] = "3 fed hvidløg, finthakket" });
        record["ingredients_flat"] = new JsonArray("1 gulerod", "3 fed hvidløg, finthakket");
        record["instructions"]!.AsArray().Add("Et trin mere.");
        record["variants"] = new JsonArray();
        AssertCounts(await ImportAsync([record]), updated: 1);

        var after = await LoadAsync(record);
        Assert.Equal(before.Id, after.Id);
        Assert.Single(after.Favourites);
        Assert.Equal("Ny titel", after.Title);
        Assert.Equal(["Ny"], after.Keywords);
        Assert.Equal("PT1H", after.SchemaTimes!.RootElement.GetProperty("cookTime").GetString());
        Assert.Equal(
            [("Ny gruppe", "1 gulerod"), (null, "3 fed hvidløg, finthakket")],
            after.Ingredients.OrderBy(i => i.Position).Select(i => (i.GroupName, i.Text)));
        Assert.Equal("Et trin mere.", after.Steps.OrderBy(s => s.Position).Last().Text);
        Assert.Equal(3, after.Steps.Count);
        Assert.Empty(after.Variants);

        AssertCounts(await ImportAsync([record]), unchanged: 1);
    }

    [Fact]
    public async Task Change_in_one_child_row_alone_is_an_update()
    {
        var record = RecipeFixtures.HelloFresh().WithNewId();
        await ImportAsync([record]);

        record["instructions"]![1] = "Noget andet.";

        AssertCounts(await ImportAsync([record]), updated: 1);
        Assert.Equal("Noget andet.", (await LoadAsync(record)).Steps.Single(s => s.Position == 1).Text);
    }

    [Fact]
    public async Task Key_order_in_a_json_column_is_not_a_change()
    {
        var record = RecipeFixtures.HelloFresh().WithNewId();
        await ImportAsync([record]);

        record["rating"] = new JsonObject { ["count"] = "1815", ["value"] = "4.406336133342144" };

        AssertCounts(await ImportAsync([record]), unchanged: 1);
    }

    [Fact]
    public async Task Bad_records_fail_alone_and_say_why()
    {
        var good = RecipeFixtures.HelloFresh().WithNewId();
        var unreadable = RecipeFixtures.HelloFresh().WithNewId();
        unreadable["title"] = null;
        var refusedByPostgres = RecipeFixtures.HelloFresh().WithNewId();
        refusedByPostgres["title"] = "nul \0 character";
        var alsoGood = RecipeFixtures.Valdemarsro().WithNewId();

        var summary = await ImportAsync([good, unreadable, refusedByPostgres, good, alsoGood]);

        AssertCounts(summary, inserted: 2, failed: 3);
        Assert.Contains(summary.FailureReasons, r => r.StartsWith("line 2:") && r.Contains("title"));
        Assert.Contains(summary.FailureReasons, r => r.StartsWith("line 3:") && r.Contains("0x00"));
        Assert.Contains(summary.FailureReasons, r => r.StartsWith("line 4:") && r.Contains("already in the file"));
        await LoadAsync(good);
        await LoadAsync(alsoGood);
    }

    [Fact]
    public async Task Dry_run_counts_but_writes_nothing()
    {
        var known = RecipeFixtures.HelloFresh().WithNewId();
        await ImportAsync([known]);
        known["title"] = "Ny titel";
        var unknown = RecipeFixtures.Valdemarsro().WithNewId();

        AssertCounts(await ImportAsync([known, unknown], dryRun: true), inserted: 1, updated: 1);

        Assert.NotEqual("Ny titel", (await LoadAsync(known)).Title);
        AssertCounts(await ImportAsync([known, unknown]), inserted: 1, updated: 1);
    }

    [Fact]
    public async Task More_than_one_batch_is_imported_in_full()
    {
        var records = Enumerable.Range(0, RecipeImporter.BatchSize + 1)
            .Select(_ => RecipeFixtures.HelloFresh().WithNewId())
            .ToArray();
        var progress = new List<int>();

        var summary = await new RecipeImporter(database.CreateContext)
            .ImportAsync(records.ToLines(), s => progress.Add(s.Inserted));

        AssertCounts(summary, inserted: records.Length);
        Assert.Equal([RecipeImporter.BatchSize, records.Length], progress);
    }

    private Task<ImportSummary> ImportAsync(JsonObject[] records, bool dryRun = false) =>
        new RecipeImporter(database.CreateContext, dryRun).ImportAsync(records.ToLines());

    private async Task<Recipe> LoadAsync(JsonObject record)
    {
        await using var db = database.CreateContext();
        return await db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.Steps)
            .Include(r => r.Variants)
            .Include(r => r.Favourites)
            .AsSplitQuery()
            .SingleAsync(r => r.Source == (string)record["source"]! && r.SourceId == (string)record["source_id"]!);
    }

    private static void AssertCounts(
        ImportSummary summary, int inserted = 0, int updated = 0, int unchanged = 0, int failed = 0) =>
        Assert.Equal(
            (inserted + updated + unchanged + failed, inserted, updated, unchanged, failed),
            (summary.Read, summary.Inserted, summary.Updated, summary.Unchanged, summary.Failed));
}
