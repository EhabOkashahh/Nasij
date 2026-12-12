using System.Text.Json.Nodes;

namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// Media links returned by the AI service are relative to the Render host
/// (<c>/outputs/...</c>) and the container disk is ephemeral. The API rewrites
/// them to its own Designer-only proxy and converts them back before forwarding
/// a request upstream.
/// </summary>
public static class AiMediaUrls
{
    public const string ProxyPathPrefix = "/api/v1/ai/media";

    private const string UpstreamPrefix = "/outputs/";

    public static JsonObject RewriteForFrontend(JsonObject source) => RewriteObject(source);

    /// <summary>
    /// Accepts an upstream path (<c>/outputs/...</c>), a path through this API
    /// (<c>/api/v1/ai/media/outputs/...</c>) or a full upstream URL, and returns
    /// the path FastAPI expects. Unrecognised values (including data URIs and
    /// third-party URLs) are returned unchanged.
    /// </summary>
    public static string? ToUpstream(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return url;

        var value = url.Trim();

        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return value;

        if (value.StartsWith(ProxyPathPrefix + "/", StringComparison.OrdinalIgnoreCase))
            value = value[ProxyPathPrefix.Length..];

        if (value.StartsWith(UpstreamPrefix, StringComparison.OrdinalIgnoreCase))
            return value;

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            var path = uri.AbsolutePath;

            // An absolute URL on this API host, for example
            // https://nasij.runasp.net/api/v1/ai/media/outputs/front.png.
            if (path.StartsWith(ProxyPathPrefix + "/", StringComparison.OrdinalIgnoreCase))
                path = path[ProxyPathPrefix.Length..];

            if (path.StartsWith(UpstreamPrefix, StringComparison.OrdinalIgnoreCase))
                return path + uri.Query;
        }

        return value;
    }

    /// <summary>Only generated assets under <c>outputs/</c> may be proxied.</summary>
    public static bool IsAllowedMediaPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var normalized = path.Replace('\\', '/').TrimStart('/');

        if (!normalized.StartsWith("outputs/", StringComparison.OrdinalIgnoreCase))
            return false;

        if (normalized.Contains("..", StringComparison.Ordinal) ||
            normalized.Contains("//", StringComparison.Ordinal) ||
            normalized.Contains(':'))
            return false;

        return normalized.All(ch => !char.IsControl(ch));
    }

    private static JsonObject RewriteObject(JsonObject source)
    {
        var result = new JsonObject();
        foreach (var (key, value) in source)
            result[key] = RewriteNode(key, value);

        return result;
    }

    private static JsonNode? RewriteNode(string key, JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                return RewriteObject(obj);
            case JsonArray arr:
                return new JsonArray(arr.Select(item => RewriteNode(key, item)).ToArray());
            case JsonValue value when key.EndsWith("url", StringComparison.OrdinalIgnoreCase) &&
                                      value.TryGetValue<string>(out var url) &&
                                      !string.IsNullOrWhiteSpace(url):
                var upstream = ToUpstream(url);
                if (upstream is not null &&
                    upstream.StartsWith(UpstreamPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return JsonValue.Create(ProxyPathPrefix + upstream);
                }

                return value.DeepClone();
            default:
                return node?.DeepClone();
        }
    }
}
