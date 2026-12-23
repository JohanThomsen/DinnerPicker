using System.Text.Json;
using DinnerPicker.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DinnerPicker.Data.Import;

/// <summary>
/// Upserts records by (source, source_id). An existing row keeps its id, because favourites and ratings point at it.
/// Recipes that are no longer in the file are left alone.
/// </summary>
/// <param name="createContext">Called once per batch.</param>
/// <param name="dryRun">Read and compare, but save nothing.</param>
public class RecipeImporter(Func<DinnerPickerDbContext> createContext, bool dryRun = false)
{
    /// <summary>Recipes per transaction.</summary>
    public const int BatchSize = 250;

    private enum Outcome { Inserted, Updated, Unchanged }

    private readonly record struct Line(int Number, RecipeRecord Record);

    /// <param name="lines">One JSON record per line. Blank lines are skipped.</param>
    /// <param name="onProgress">Called after each batch with the counts so far.</param>
    public async Task<ImportSummary> ImportAsync(IAsyncEnumerable<string> lines, Action<ImportSummary>? onProgress = null)
    {
        var summary = new ImportSummary();
        var seen = new HashSet<string>();
        var batch = new List<Line>(BatchSize);
        var lineNumber = 0;

        await foreach (var line in lines)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            summary.Read++;
            try
            {
                var record = RecipeRecord.Parse(line);
                if (seen.Add(record.Id))
                {
                    batch.Add(new Line(lineNumber, record));
                }
                else
                {
                    summary.AddFailure(lineNumber, $"{record.Id} is already in the file.");
                }
            }
            catch (JsonException error)
            {
                summary.AddFailure(lineNumber, error.Message);
            }

            if (batch.Count == BatchSize)
            {
                await SaveBatchAsync(batch, summary);
                batch.Clear();
                onProgress?.Invoke(summary);
            }
        }

        if (batch.Count > 0)
        {
            await SaveBatchAsync(batch, summary);
            onProgress?.Invoke(summary);
        }

        return summary;
    }

    private async Task SaveBatchAsync(IReadOnlyCollection<Line> batch, ImportSummary summary)
    {
        List<Outcome> outcomes;
        try
        {
            outcomes = await UpsertAsync(batch);
        }
        catch (DbUpdateException) when (batch.Count > 1)
        {
            // The whole batch was rolled back. Save its recipes one by one, so only the bad ones fail.
            foreach (var line in batch)
            {
                await SaveBatchAsync([line], summary);
            }

            return;
        }
        catch (DbUpdateException error)
        {
            var line = batch.Single();
            summary.AddFailure(line.Number, $"{line.Record.Id}: {(error.InnerException ?? error).Message}");
            return;
        }

        summary.Inserted += outcomes.Count(o => o == Outcome.Inserted);
        summary.Updated += outcomes.Count(o => o == Outcome.Updated);
        summary.Unchanged += outcomes.Count(o => o == Outcome.Unchanged);
    }

    /// <summary>One SaveChanges, so one transaction.</summary>
    private async Task<List<Outcome>> UpsertAsync(IReadOnlyCollection<Line> batch)
    {
        await using var db = createContext();

        var sources = batch.Select(l => l.Record.Source).Distinct().ToArray();
        var sourceIds = batch.Select(l => l.Record.SourceId).ToArray();
        var existing = await db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.Steps)
            .Include(r => r.Variants)
            .AsSplitQuery()
            .Where(r => sources.Contains(r.Source) && sourceIds.Contains(r.SourceId))
            .ToDictionaryAsync(r => (r.Source, r.SourceId));

        var outcomes = new List<Outcome>(batch.Count);
        foreach (var (_, record) in batch)
        {
            var incoming = record.ToRecipe();
            if (!existing.TryGetValue((record.Source, record.SourceId), out var recipe))
            {
                db.Recipes.Add(incoming);
                outcomes.Add(Outcome.Inserted);
            }
            else
            {
                outcomes.Add(Update(db, recipe, incoming) ? Outcome.Updated : Outcome.Unchanged);
            }
        }

        if (!dryRun)
        {
            await db.SaveChangesAsync();
        }

        return outcomes;
    }

    /// <returns>Whether anything was different.</returns>
    private static bool Update(DinnerPickerDbContext db, Recipe recipe, Recipe incoming)
    {
        var changed = false;

        // Every column except the generated ones (id and search_vector).
        foreach (var property in db.Entry(recipe).Properties
            .Where(p => p.Metadata.ValueGenerated == ValueGenerated.Never))
        {
            var value = property.Metadata.PropertyInfo!.GetValue(incoming);
            if (!SameValue(property.CurrentValue, value))
            {
                property.CurrentValue = value;
                changed = true;
            }
        }

        changed |= ReplaceIfChanged(db, recipe.Ingredients, incoming.Ingredients, i => (i.Position, i.GroupName, i.Text));
        changed |= ReplaceIfChanged(db, recipe.Steps, incoming.Steps, s => (s.Position, s.Text));
        changed |= ReplaceIfChanged(
            db, recipe.Variants, incoming.Variants, v => (v.Position, v.SourceId, v.Title, v.Url, v.Lang, v.Reason));
        return changed;
    }

    private static bool SameValue(object? current, object? incoming) => (current, incoming) switch
    {
        // jsonb does not keep the file's key order or spacing.
        (JsonDocument a, JsonDocument b) => JsonElement.DeepEquals(a.RootElement, b.RootElement),
        (string[] a, string[] b) => a.SequenceEqual(b),
        _ => Equals(current, incoming),
    };

    private static bool ReplaceIfChanged<TRow, TContent>(
        DinnerPickerDbContext db, List<TRow> rows, List<TRow> incoming, Func<TRow, TContent> content)
        where TRow : class
    {
        // The database returns rows in any order; the content includes the position.
        if (rows.Count == incoming.Count && rows.Select(content).ToHashSet().SetEquals(incoming.Select(content)))
        {
            return false;
        }

        db.RemoveRange(rows.ToArray());
        rows.Clear();
        rows.AddRange(incoming);
        return true;
    }
}
