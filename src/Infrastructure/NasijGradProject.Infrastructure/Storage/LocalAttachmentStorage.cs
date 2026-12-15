using NasijGradProject.Application.Common.Interfaces;

namespace NasijGradProject.Infrastructure.Storage;

/// <summary>Local disk storage rooted at the configured folder. Never serves files directly.</summary>
public sealed class LocalAttachmentStorage(AttachmentStorageOptions options) : IAttachmentStorage
{
    public bool IsConfigured => options.IsConfigured;

    public async Task WriteAsync(string key, Stream content, CancellationToken ct)
    {
        var path = ResolvePath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, ct);
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct)
    {
        if (!IsConfigured) return Task.FromResult<Stream?>(null);
        var path = ResolvePath(key);
        if (!File.Exists(path)) return Task.FromResult<Stream?>(null);
        return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        if (!IsConfigured) return Task.CompletedTask;
        var path = ResolvePath(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string ResolvePath(string key)
    {
        // Storage keys are server-generated relative keys with '/' separators. Reject everything else on every OS:
        // backslashes (literal on Linux), drive/URI prefixes, rooted paths and empty, '.' or '..' segments.
        if (string.IsNullOrWhiteSpace(key) || key.Contains('\\') || key.Contains(':') ||
            key.StartsWith('/') || Path.IsPathRooted(key))
            throw new InvalidOperationException("Invalid attachment storage key.");

        var segments = key.Split('/');
        if (segments.Any(segment => segment is "" or "." or ".."))
            throw new InvalidOperationException("Invalid attachment storage key.");

        var root = Path.GetFullPath(options.Root!);
        var combined = Path.GetFullPath(Path.Combine(root, string.Join(Path.DirectorySeparatorChar, segments)));
        if (!combined.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid attachment storage key.");
        return combined;
    }
}
