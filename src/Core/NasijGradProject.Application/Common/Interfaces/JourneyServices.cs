namespace NasijGradProject.Application.Common.Interfaces;

/// <summary>Attachment storage settings. Limits, TTL and the storage root come from configuration.</summary>
public sealed class AttachmentStorageOptions
{
    public string? Root { get; set; }
    public string? UrlSigningKey { get; set; }
    public int UrlTtlSeconds { get; set; } = 300;
    public long MaxImageBytes { get; set; } = 5 * 1024 * 1024;
    public long MaxAudioBytes { get; set; } = 10 * 1024 * 1024;
    public string AudioConsentText { get; set; } =
        "I agree that my voice recording is used to understand my design idea.";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Root);
}

/// <summary>Storage abstraction for customer attachments. No vendor is integrated.</summary>
public interface IAttachmentStorage
{
    bool IsConfigured { get; }
    Task WriteAsync(string key, Stream content, CancellationToken ct);
    Task<Stream?> OpenReadAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
}

/// <summary>Creates and checks short-lived signed URLs for attachment content.</summary>
public interface IAttachmentUrlSigner
{
    string CreateUrl(Guid attachmentId, out DateTime expiresAtUtc);
    bool Verify(Guid attachmentId, long expUnixSeconds, string? signature);
}

public sealed class RateLimitWindowOptions
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; } = 60;
}

public sealed class JourneyRateLimitOptions
{
    public RateLimitWindowOptions Attachments { get; set; } = new();
    public RateLimitWindowOptions DraftWrites { get; set; } = new();
    public RateLimitWindowOptions DraftSubmit { get; set; } = new();
}

public static class JourneyRateLimitPolicies
{
    public const string Attachments = "journey-attachments";
    public const string DraftWrites = "journey-draft-writes";
    public const string DraftSubmit = "journey-draft-submit";
}
