using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// Serializer configurations used on the two edges of the proxy:
/// <list type="bullet">
/// <item><see cref="SnakeCase"/> — talking to the FastAPI AI service.</item>
/// <item><see cref="Frontend"/> — parsing raw JSON submitted by the frontend.</item>
/// </list>
/// MVC itself continues to serialize responses as camelCase.
/// </summary>
public static class AiJson
{
    private const string MissingSpecMessage =
        "Send the 'spec' field as JSON text: the .spec object, or the whole image-to-sketch response.";

    public static readonly JsonSerializerOptions SnakeCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static readonly JsonSerializerOptions Frontend = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string SerializeToAi<T>(T value) => JsonSerializer.Serialize(value, SnakeCase);

    /// <summary>Serializes a value to a snake_case JSON node, for composing request envelopes.</summary>
    public static JsonNode? ToAiNode<T>(T value) => JsonSerializer.SerializeToNode(value, SnakeCase);

    /// <summary>
    /// Parses the value of the sketch-to-sketch <c>spec</c> field. Accepts either a
    /// bare garment spec or a whole image-to-sketch envelope, in which case the
    /// nested <c>spec</c> (falling back to <c>garmentSpec</c>/<c>primarySpec</c>) is used.
    /// </summary>
    public static bool TryParseSpec(string json, out GarmentSpec? spec, out string? error)
    {
        spec = null;
        error = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = MissingSpecMessage;
            return false;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            error = "The design specification is not valid JSON. " + ex.Message;
            return false;
        }

        if (node is JsonObject envelope)
        {
            if (TryGetEnvelopeSpec(envelope, out var nestedSpec))
            {
                node = nestedSpec;
            }
            else if (LooksLikeEnvelope(envelope))
            {
                error = "The image-to-sketch response does not contain a 'spec' object. " +
                        "Send the .spec object as JSON text.";
                return false;
            }
        }

        if (node is null)
        {
            error = MissingSpecMessage;
            return false;
        }

        var primary = LooksSnakeCase(node) ? SnakeCase : Frontend;
        try
        {
            spec = node.Deserialize<GarmentSpec>(primary);
        }
        catch (JsonException)
        {
            // Unknown naming convention: try the other shape before giving up.
            var fallback = ReferenceEquals(primary, SnakeCase) ? Frontend : SnakeCase;
            try
            {
                spec = node.Deserialize<GarmentSpec>(fallback);
            }
            catch (JsonException ex)
            {
                error = "The design specification is not valid JSON. " + ex.Message;
                return false;
            }
        }

        if (spec is null)
        {
            error = MissingSpecMessage;
            return false;
        }

        return true;
    }

    private static bool TryGetEnvelopeSpec(JsonObject root, out JsonNode? spec)
    {
        // image-to-sketch returns the parsed spec three times; "spec" is the canonical one.
        foreach (var name in new[] { "spec", "garmentSpec", "garment_spec", "primarySpec", "primary_spec" })
        {
            var match = root.FirstOrDefault(property =>
                string.Equals(property.Key, name, StringComparison.OrdinalIgnoreCase));

            if (match.Value is JsonObject nested)
            {
                spec = nested;
                return true;
            }
        }

        spec = null;
        return false;
    }

    private static bool LooksLikeEnvelope(JsonObject root)
    {
        foreach (var name in new[]
                 {
                     "status", "svgUrl", "svg_url", "poms", "bom",
                     "garmentSpec", "garment_spec", "primarySpec", "primary_spec",
                     "engineUsed", "engine_used"
                 })
        {
            if (root.Any(property => string.Equals(property.Key, name, StringComparison.OrdinalIgnoreCase)))
                return true;
        }

        return false;
    }

    private static bool LooksSnakeCase(JsonNode node) =>
        node is JsonObject obj &&
        obj.Any(property => string.Equals(property.Key, "garment_category", StringComparison.OrdinalIgnoreCase));
}
