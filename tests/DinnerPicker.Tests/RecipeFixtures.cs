using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace DinnerPicker.Tests;

/// <summary>Two records of the real recipe set, trimmed.</summary>
internal static class RecipeFixtures
{
    public static JsonObject HelloFresh() => Load("hellofresh.json");

    public static JsonObject Valdemarsro() => Load("valdemarsro.json");

    /// <summary>Gives the record an id of its own, since the tests share one database.</summary>
    public static JsonObject WithNewId(this JsonObject record)
    {
        var sourceId = Guid.NewGuid().ToString("N");
        record["source_id"] = sourceId;
        record["id"] = $"{record["source"]}:{sourceId}";
        return record;
    }

    public static async IAsyncEnumerable<string> ToLines(this IEnumerable<JsonObject> records)
    {
        await Task.CompletedTask;
        foreach (var record in records)
        {
            yield return record.ToJsonString();
        }
    }

    private static JsonObject Load(string name, [CallerFilePath] string thisFile = "") =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile)!, "Fixtures", name)))!.AsObject();
}
