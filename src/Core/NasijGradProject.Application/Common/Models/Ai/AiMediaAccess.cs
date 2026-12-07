using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Exceptions;

namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// The single place where a generated asset is fetched from the AI host and
/// validated. Both the public inline media proxy and the Designer-only download
/// endpoint run through here, so the <c>outputs/</c> path allowlist, the size cap
/// and the content-type allowlist cannot drift apart.
/// </summary>
public static class AiMediaAccess
{
    public const long MaxMediaBytes = 32L * 1024 * 1024;

    public static readonly IReadOnlyCollection<string> AllowedContentTypes =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "image/png",
            "image/jpeg",
            "image/webp",
            "image/svg+xml",
            "text/html",
            "application/pdf"
        };

    /// <param name="operation">Past-tense verb used in error text, e.g. "proxied" or "downloaded".</param>
    public static async Task<AiMediaContent> GetAsync(
        INasijAiClient client,
        string path,
        string? query,
        string operation,
        CancellationToken cancellationToken)
    {
        if (!AiMediaUrls.IsAllowedMediaPath(path))
            throw new AiBadRequestException($"Only generated assets under 'outputs/' can be {operation}.");

        var media = await client.GetMediaAsync(path, query, cancellationToken);

        if (media.Content.LongLength > MaxMediaBytes)
            throw new AiServiceUnavailableException($"upstream asset is larger than the 32 MB {operation} limit");

        if (!AllowedContentTypes.Contains(media.ContentType))
            throw new AiServiceUnavailableException(
                $"upstream returned an unsupported media type '{media.ContentType}'");

        return media;
    }
}
