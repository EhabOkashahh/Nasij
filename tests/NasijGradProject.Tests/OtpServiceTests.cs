using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Infrastructure.Services;
using NSubstitute;

namespace NasijGradProject.Tests;

public class OtpServiceTests
{
    private const string Email = "otp@nasij.local";
    private static readonly DateTime Start = new(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task IssueAsync_CreatesHashedRowOnly()
    {
        await using var db = TestDb.CreateWriteDb();
        var now = Start;
        var service = CreateService(db, () => now);

        var issued = await service.IssueAsync(Email, OtpPurpose.EmailVerification, CancellationToken.None);

        issued.Should().NotBeNull();
        issued!.Code.Should().MatchRegex("^[0-9]{6}$");
        issued.ExpiresAtUtc.Should().Be(Start.AddMinutes(10));

        var otp = await db.OneTimePasswords.SingleAsync();
        otp.NormalizedEmail.Should().Be(Email.ToUpperInvariant());
        otp.Purpose.Should().Be(OtpPurpose.EmailVerification);
        otp.CodeHash.Should().NotBe(issued.Code);
        otp.Attempts.Should().Be(0);
    }

    [Fact]
    public async Task IssueAsync_WhileActiveCodeExists_DoesNotCreateAnother()
    {
        await using var db = TestDb.CreateWriteDb();
        var now = Start;
        var service = CreateService(db, () => now);

        var first = await service.IssueAsync(Email, OtpPurpose.PasswordReset, CancellationToken.None);
        var second = await service.IssueAsync(Email, OtpPurpose.PasswordReset, CancellationToken.None);

        first.Should().NotBeNull();
        second.Should().BeNull();
        (await db.OneTimePasswords.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task IssueAsync_AfterExpiry_DeletesExpiredRowAndCreatesNewOne()
    {
        await using var db = TestDb.CreateWriteDb();
        var now = Start;
        var service = CreateService(db, () => now);

        await service.IssueAsync(Email, OtpPurpose.EmailVerification, CancellationToken.None);
        now = Start.AddMinutes(11);

        var issued = await service.IssueAsync(Email, OtpPurpose.EmailVerification, CancellationToken.None);

        issued.Should().NotBeNull();
        (await db.OneTimePasswords.CountAsync()).Should().Be(1);
        (await db.OneTimePasswords.SingleAsync()).ExpiresAtUtc.Should().Be(now.AddMinutes(10));
    }

    [Fact]
    public async Task VerifyAsync_ValidCode_ConsumesRow()
    {
        await using var db = TestDb.CreateWriteDb();
        var now = Start;
        var service = CreateService(db, () => now);

        var issued = await service.IssueAsync(Email, OtpPurpose.EmailVerification, CancellationToken.None);

        await service.Invoking(x => x.VerifyAsync(
                Email,
                OtpPurpose.EmailVerification,
                issued!.Code,
                CancellationToken.None))
            .Should().NotThrowAsync();

        (await db.OneTimePasswords.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task VerifyAsync_WrongCode_IncrementsAttemptsThenDeletesRow()
    {
        await using var db = TestDb.CreateWriteDb();
        var now = Start;
        var service = CreateService(db, () => now);

        await service.IssueAsync(Email, OtpPurpose.PasswordReset, CancellationToken.None);

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            await service.Invoking(x => x.VerifyAsync(
                    Email,
                    OtpPurpose.PasswordReset,
                    "000000",
                    CancellationToken.None))
                .Should().ThrowAsync<BadRequestException>()
                .WithMessage("*incorrect*");

            (await db.OneTimePasswords.SingleAsync()).Attempts.Should().Be(attempt);
        }

        await service.Invoking(x => x.VerifyAsync(
                Email,
                OtpPurpose.PasswordReset,
                "000000",
                CancellationToken.None))
            .Should().ThrowAsync<BadRequestException>();

        (await db.OneTimePasswords.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task VerifyAsync_ExpiredCode_DeletesRowAndThrows()
    {
        await using var db = TestDb.CreateWriteDb();
        var now = Start;
        var service = CreateService(db, () => now);

        var issued = await service.IssueAsync(Email, OtpPurpose.EmailVerification, CancellationToken.None);
        now = Start.AddMinutes(11);

        await service.Invoking(x => x.VerifyAsync(
                Email,
                OtpPurpose.EmailVerification,
                issued!.Code,
                CancellationToken.None))
            .Should().ThrowAsync<BadRequestException>()
            .WithMessage("*expired*");

        (await db.OneTimePasswords.CountAsync()).Should().Be(0);
    }

    private static OtpService CreateService(
        NasijGradProject.Infrastructure.Persistence.Write.WriteDbContext db,
        Func<DateTime> now)
    {
        var clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(_ => now());

        return new OtpService(
            db,
            new OtpOptions
            {
                Secret = "test-only-otp-secret-0123456789abcdef",
                TtlMinutes = 10,
                MaxAttempts = 3
            },
            clock,
            Substitute.For<ILogger<OtpService>>());
    }
}
