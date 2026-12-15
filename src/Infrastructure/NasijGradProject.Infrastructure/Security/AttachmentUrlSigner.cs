using System.Security.Cryptography;
using System.Text;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Interfaces;

namespace NasijGradProject.Infrastructure.Security;

/// <summary>HMAC-signed, short-lived attachment URLs.</summary>
public sealed class AttachmentUrlSigner(AttachmentStorageOptions options, IDateTime clock) : IAttachmentUrlSigner
{
    public string CreateUrl(Guid attachmentId, out DateTime expiresAtUtc)
    {
        var ttl = Math.Max(1, options.UrlTtlSeconds);
        var expiresAt = clock.UtcNow.AddSeconds(ttl);
        expiresAtUtc = expiresAt;
        var expUnix = new DateTimeOffset(expiresAt).ToUnixTimeSeconds();
        var signature = Sign(attachmentId, expUnix);
        return $"/api/v1/attachments/{attachmentId}/content?exp={expUnix}&sig={signature}";
    }

    public bool Verify(Guid attachmentId, long expUnixSeconds, string? signature)
    {
        if (string.IsNullOrWhiteSpace(signature)) return false;
        var nowUnix = new DateTimeOffset(clock.UtcNow).ToUnixTimeSeconds();
        if (expUnixSeconds < nowUnix) return false;

        var expected = Sign(attachmentId, expUnixSeconds);
        var expectedBytes = Encoding.ASCII.GetBytes(expected);
        var actualBytes = Encoding.ASCII.GetBytes(signature);
        return expectedBytes.Length == actualBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private string Sign(Guid attachmentId, long expUnix)
    {
        var key = options.UrlSigningKey;
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "Attachment URL signing key is not configured. Set Attachments:UrlSigningKey or JWT_SECRET_KEY.");

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{attachmentId:N}:{expUnix}"));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
