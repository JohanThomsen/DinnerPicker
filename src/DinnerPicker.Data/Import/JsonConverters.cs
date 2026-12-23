using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DinnerPicker.Data.Import;

/// <summary>Reads ids, which are strings from HelloFresh and integers from Valdemarsro.</summary>
internal class TextOrNumberConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number
            ? reader.GetInt64().ToString(CultureInfo.InvariantCulture)
            : reader.GetString()!;

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

/// <summary>
/// Reads dates as UTC, the only offset Npgsql accepts. The built-in converter would take a date without a time as
/// midnight in this machine's time zone.
/// </summary>
internal class UtcDateConverter : JsonConverter<DateTimeOffset>
{
    // At most microseconds, as in PostgreSQL. Anything finer would come back different and look like a change.
    private static readonly string[] Formats = ["yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFK"];

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        return DateTimeOffset.TryParseExact(
            text,
            Formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var date)
            ? date
            : throw new JsonException($"\"{text}\" is not a date.");
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

/// <summary>
/// Reads what goes in a JSON column. Writing it out once reads every string in it, so a broken one is refused with its
/// line. The built-in converter would leave that to the moment it is saved.
/// </summary>
internal class JsonColumnConverter : JsonConverter<JsonDocument>
{
    public override JsonDocument Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var raw = JsonDocument.ParseValue(ref reader);
        return JsonSerializer.SerializeToDocument(raw.RootElement);
    }

    public override void Write(Utf8JsonWriter writer, JsonDocument value, JsonSerializerOptions options) =>
        value.WriteTo(writer);
}
