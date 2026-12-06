using System.Text.Json;
using System.Text.Json.Nodes;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Common.Models.Designs;

/// <summary>
/// Translates between the canonical snake_case <see cref="GarmentSpec"/> wire form
/// and the JSON text stored in the <c>jsonb</c> revision column.
/// </summary>
public static class DesignSpec
{
    public static string Serialize(GarmentSpec spec) => AiJson.SerializeToAi(spec);

    public static GarmentSpec Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new GarmentSpec();

        try
        {
            return JsonSerializer.Deserialize<GarmentSpec>(json, AiJson.SnakeCase) ?? new GarmentSpec();
        }
        catch (JsonException)
        {
            // A malformed stored spec should not take the whole design endpoint down.
            return new GarmentSpec();
        }
    }
}

/// <summary>Reads a value from an upstream JSON object by any of its aliases.</summary>
public static class DesignJson
{
    public static string? String(JsonObject source, params string[] names) =>
        Find(source, names) is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : null;

    public static double? Double(JsonObject source, params string[] names)
    {
        if (Find(source, names) is not JsonValue value)
            return null;

        if (value.TryGetValue<double>(out var number))
            return number;

        if (value.TryGetValue<int>(out var integer))
            return integer;

        if (value.TryGetValue<long>(out var longInteger))
            return longInteger;

        if (value.TryGetValue<decimal>(out var decimalNumber))
            return (double)decimalNumber;

        if (value.TryGetValue<string>(out var text) &&
            double.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out number))
            return number;

        // JsonValue created from a plain CLR number may still be JsonElement-backed.
        try
        {
            using var document = JsonDocument.Parse(value.ToJsonString());
            if (document.RootElement.ValueKind == JsonValueKind.Number &&
                document.RootElement.TryGetDouble(out number))
                return number;
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public static JsonObject ParseObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new JsonObject();

        try
        {
            return JsonNode.Parse(json) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }

    private static JsonNode? Find(JsonObject source, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var match = source.FirstOrDefault(property =>
                string.Equals(property.Key, name, StringComparison.OrdinalIgnoreCase));
            if (match.Value is not null)
                return match.Value;
        }

        return null;
    }
}
