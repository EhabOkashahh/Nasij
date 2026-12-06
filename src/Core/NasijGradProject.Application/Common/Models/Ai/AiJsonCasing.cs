using System.Text;
using System.Text.Json.Nodes;

namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// The AI service speaks snake_case. The frontend contract is camelCase, so
/// pass-through JSON responses are recursively renamed before they leave the API.
/// Keys without an underscore are data, not field names (size labels such as
/// <c>XS</c> or <c>2XL</c>), so they are preserved verbatim.
/// </summary>
public static class AiJsonCasing
{
    public static JsonObject ToCamelCase(JsonObject source) => CamelizeObject(source);

    public static JsonArray ToCamelCase(JsonArray source) =>
        new(source.Select(CamelizeNode).ToArray());

    public static JsonNode? ToCamelCase(JsonNode? node) => CamelizeNode(node);

    /// <summary>
    /// Camelizes the values of a map while preserving its top-level keys. Use this
    /// for dictionary-shaped responses such as fabric presets, where the keys are
    /// data (e.g. <c>linen_slub</c>) and must not be renamed.
    /// </summary>
    public static JsonObject CamelizeValues(JsonObject source)
    {
        var result = new JsonObject();
        foreach (var (key, value) in source)
            result[key] = CamelizeNode(value);

        return result;
    }

    public static string ToCamelCase(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;

        // No underscore means this is already a field name (status, spec, poms)
        // or a data key (XS, M, US). Leave it untouched.
        if (!name.Contains('_'))
            return name;

        var builder = new StringBuilder(name.Length);
        var upperNext = false;

        foreach (var ch in name)
        {
            if (ch == '_')
            {
                upperNext = true;
                continue;
            }

            builder.Append(upperNext ? char.ToUpperInvariant(ch) : ch);
            upperNext = false;
        }

        return builder.ToString();
    }

    private static JsonObject CamelizeObject(JsonObject source)
    {
        var result = new JsonObject();
        foreach (var (key, value) in source)
            result[ToCamelCase(key)] = CamelizeNode(value);

        return result;
    }

    private static JsonNode? CamelizeNode(JsonNode? node) => node switch
    {
        JsonObject obj => CamelizeObject(obj),
        JsonArray arr => ToCamelCase(arr),
        null => null,
        _ => node.DeepClone()
    };
}
