using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Infrastructure.Services;

public sealed class OtpService(
    IApplicationDbContext db,
    OtpOptions options,
    IDateTime clock,
    ILogger<OtpService> logger) : IOtpService
{
    public async Task<OtpIssueResult?> IssueAsync(string email, OtpPurpose purpose, CancellationToken ct)
    {
        var now = clock.UtcNow;

        var expired = await db.OneTimePasswords
            .Where(x => x.ExpiresAtUtc <= now)
            .ToListAsync(ct);

        if (expired.Count > 0)
        {
            db.OneTimePasswords.RemoveRange(expired);
            await db.SaveChangesAsync(ct);
        }

        var normalizedEmail = email.Trim().ToUpperInvariant();

        if (await db.OneTimePasswords.AnyAsync(
                x => x.NormalizedEmail == normalizedEmail && x.Purpose == purpose, ct))
            return null;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var expiresAtUtc = now.AddMinutes(options.TtlMinutes);

        db.OneTimePasswords.Add(new OneTimePassword
        {
            NormalizedEmail = normalizedEmail,
            Purpose = purpose,
            CodeHash = Hash(code, options.Secret),
            ExpiresAtUtc = expiresAtUtc
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // A concurrent request may have inserted the unique (email, purpose) row first.
            logger.LogWarning(ex, "OTP already exists for {Email} and purpose {Purpose}", email, purpose);
            return null;
        }

        if (string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                "Development",
                StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation(
                "DEV ONLY - OTP for {Email} ({Purpose}): {Code}",
                email,
                purpose,
                code);
        }

        return new OtpIssueResult(code, expiresAtUtc);
    }

    public async Task VerifyAsync(string email, OtpPurpose purpose, string code, CancellationToken ct)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var otp = await db.OneTimePasswords
            .FirstOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail && x.Purpose == purpose, ct)
            ?? throw new BadRequestException(ErrorCodes.OtpInvalid);

        var now = clock.UtcNow;

        if (otp.ExpiresAtUtc <= now)
        {
            db.OneTimePasswords.Remove(otp);
            await db.SaveChangesAsync(ct);
            throw new BadRequestException(ErrorCodes.OtpExpired);
        }

        var providedHash = Hash(code.Trim(), options.Secret);
        var storedHash = Convert.FromBase64String(otp.CodeHash);

        if (!CryptographicOperations.FixedTimeEquals(storedHash, Convert.FromBase64String(providedHash)))
        {
            otp.Attempts++;

            if (otp.Attempts >= options.MaxAttempts)
            {
                db.OneTimePasswords.Remove(otp);
                await db.SaveChangesAsync(ct);
                throw new BadRequestException(ErrorCodes.OtpInvalid);
            }

            await db.SaveChangesAsync(ct);
            throw new BadRequestException(ErrorCodes.OtpInvalid);
        }

        db.OneTimePasswords.Remove(otp);
        await db.SaveChangesAsync(ct);
    }

    private static string Hash(string code, string secret)
    {
        var bytes = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes(code));

        return Convert.ToBase64String(bytes);
    }
}
