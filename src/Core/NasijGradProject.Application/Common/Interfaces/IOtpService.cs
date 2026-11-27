using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Common.Interfaces;

public sealed record OtpIssueResult(string Code, DateTime ExpiresAtUtc);

public interface IOtpService
{
    // Returns null when an unused, unexpired code already exists for this email and purpose.
    Task<OtpIssueResult?> IssueAsync(string email, OtpPurpose purpose, CancellationToken ct);

    // Throws BadRequestException with otp_invalid / otp_expired. Consumes the code on success.
    Task VerifyAsync(string email, OtpPurpose purpose, string code, CancellationToken ct);
}
