using System.Text.Json;
using System.Text.Json.Nodes;

namespace NasijGradProject.API.Contracts;

/// <summary>
/// Resolves JSON request fields that may arrive as camelCase or snake_case,
/// and may be a raw value or a nested object (for example a spec envelope).
/// </summary>
public static class AiJsonBody
{
    public static JsonNode? Find(JsonObject body, params string[] names)
    {
        foreach (var name in names)
        {
            var match = body.FirstOrDefault(property =>
                string.Equals(property.Key, name, StringComparison.OrdinalIgnoreCase));

            if (match.Value is not null)
                return match.Value;
        }

        return null;
    }

    /// <summary>Returns a string value, serializing an object/array when needed.</summary>
    public static string? String(JsonObject body, params string[] names) => AsString(Find(body, names));

    public static string? AsString(JsonNode? node) => node switch
    {
        null => null,
        JsonValue value when value.TryGetValue<string>(out var text) => text,
        _ => node.ToJsonString()
    };

    public static double? Double(JsonObject body, params string[] names)
    {
        var node = Find(body, names);
        if (node is not JsonValue value)
            return null;

        if (value.TryGetValue<double>(out var number))
            return number;

        return value.TryGetValue<string>(out var text) &&
               double.TryParse(text, System.Globalization.NumberStyles.Float,
                   System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    public static int? Int(JsonObject body, params string[] names)
    {
        var node = Find(body, names);
        if (node is not JsonValue value)
            return null;

        if (value.TryGetValue<int>(out var number))
            return number;

        return value.TryGetValue<string>(out var text) &&
               int.TryParse(text, out var parsed)
            ? parsed
            : null;
    }

    public static bool? Bool(JsonObject body, params string[] names)
    {
        var node = Find(body, names);
        if (node is not JsonValue value)
            return null;

        if (value.TryGetValue<bool>(out var flag))
            return flag;

        if (value.TryGetValue<string>(out var text) && bool.TryParse(text, out var parsed))
            return parsed;

        return null;
    }

    public static JsonObject? Object(JsonObject body, params string[] names) =>
        Find(body, names) as JsonObject;

    /// <summary>
    /// Returns a list of strings. Accepts a JSON array or a comma-separated string;
    /// blank items are dropped.
    /// </summary>
    public static IReadOnlyList<string> StringList(JsonElement? element)
    {
        var values = new List<string>();
        if (element is not { } node)
            return values;

        switch (node.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in node.EnumerateArray())
                {
                    var text = item.ValueKind == JsonValueKind.String
                        ? item.GetString()
                        : item.GetRawText();
                    if (!string.IsNullOrWhiteSpace(text))
                        values.Add(text.Trim());
                }

                break;
            case JsonValueKind.String:
                values.AddRange((node.GetString() ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(item => item.Length > 0));
                break;
            case JsonValueKind.Null or JsonValueKind.Undefined:
                break;
            default:
                values.Add(node.GetRawText().Trim());
                break;
        }

        return values;
    }

    /// <summary>
    /// Extracts a spec that may be a nested object, a JSON string, or the body itself.
    /// </summary>
    public static string? Spec(JsonObject body, params string[] names)
    {
        var node = Find(body, names);
        return node is null ? null : AsString(node);
    }
}
