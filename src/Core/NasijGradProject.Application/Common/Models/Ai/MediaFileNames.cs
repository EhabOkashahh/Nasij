namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// Derives a safe download filename from an upstream <c>outputs/...</c> path and a
/// verified content type. The extension is forced to match the content type so the
/// saved file is consistent with the bytes even if the caller passed a misleading path.
/// </summary>
public static class MediaFileNames
{
    private const int MaxNameLength = 120;

    private static readonly Dictionary<string, string> ExtensionByContentType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["image/png"] = ".png",
            ["image/jpeg"] = ".jpg",
            ["image/webp"] = ".webp",
            ["image/svg+xml"] = ".svg",
            ["text/html"] = ".html",
            ["application/pdf"] = ".pdf"
        };

    public static string FromPath(string? path, string contentType)
    {
        var extension = ExtensionByContentType.TryGetValue(contentType, out var known)
            ? known
            : ".bin";

        var fallback = "download" + extension;
        if (string.IsNullOrWhiteSpace(path))
            return fallback;

        var segment = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        if (string.IsNullOrWhiteSpace(segment))
            return fallback;

        var queryIndex = segment.IndexOf('?');
        if (queryIndex >= 0)
            segment = segment[..queryIndex];

        segment = Uri.UnescapeDataString(segment);
        var name = Path.GetFileNameWithoutExtension(segment);
        var sanitized = Sanitize(name);

        if (string.IsNullOrWhiteSpace(sanitized))
            return fallback;

        if (sanitized.Length > MaxNameLength)
            sanitized = sanitized[..MaxNameLength];

        return sanitized + extension;
    }

    private static string Sanitize(string value)
    {
        Span<char> buffer = stackalloc char[value.Length];
        var length = 0;

        foreach (var ch in value)
        {
            if (char.IsControl(ch))
                continue;

            buffer[length++] = IsUnsafe(ch) ? '_' : ch;
        }

        return new string(buffer[..length]).Trim(' ', '.');
    }

    private static bool IsUnsafe(char ch) =>
        ch is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*';
}
