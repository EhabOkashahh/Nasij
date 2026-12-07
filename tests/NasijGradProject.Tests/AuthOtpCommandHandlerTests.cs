using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Auth;
using NasijGradProject.Application.Features.Auth.Commands.ForgotPassword;
using NasijGradProject.Application.Features.Auth.Commands.ResetPassword;
using NasijGradProject.Application.Features.Auth.Commands.ResendVerification;
using NasijGradProject.Application.Features.Auth.Commands.VerifyEmail;
using NasijGradProject.Application.Features.Auth.Commands.VerifyResetOtp;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Infrastructure.Persistence;
using NSubstitute;

namespace NasijGradProject.Tests;

public class AuthOtpCommandHandlerTests
{
    private const string OldPassword = "Str0ng!Pass";
    private const string NewPassword = "N3w!StrongPass";
    private const string Email = "otp-flow@nasij.local";
    private static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ExpiresAt = Now.AddDays(7);

    [Fact]
    public async Task VerifyEmail_ActivatesAccountSyncsReadModelAndReturnsJwt()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        var user = await CreateUserAsync(writeDb, readDb, AccountStatus.PendingVerification);
        var otpService = Substitute.For<IOtpService>();
        var tokenService = CreateTokenService();

        var handler = new VerifyEmailCommandHandler(
            new UnitOfWork(writeDb), readDb, otpService, tokenService, CreateClock(),
            Substitute.For<ILogger<VerifyEmailCommandHandler>>());

        var response = await handler.Handle(new VerifyEmailCommand(Email, "123456"), CancellationToken.None);

        await otpService.Received(1).VerifyAsync(
            Email, OtpPurpose.EmailVerification, "123456", Arg.Any<CancellationToken>());
        (await writeDb.Users.SingleAsync()).AccountStatus.Should().Be(AccountStatus.Active);
        (await readDb.UserSummaries.SingleAsync()).AccountStatus.Should().Be(AccountStatus.Active);
        response.AccessToken.Should().Be("jwt-token");
        response.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task ForgotPassword_UnknownEmail_ReturnsGenericResponseWithoutSending()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        var otpService = Substitute.For<IOtpService>();
        var emailSender = Substitute.For<IEmailSender>();

        var handler = new ForgotPasswordCommandHandler(
            new UnitOfWork(writeDb), otpService, emailSender, TestOtpOptions(),
            Substitute.For<ILogger<ForgotPasswordCommandHandler>>());

        var response = await handler.Handle(new ForgotPasswordCommand(Email), CancellationToken.None);

        response.Message.Should().NotBeNullOrWhiteSpace();
        _ = otpService.DidNotReceiveWithAnyArgs().IssueAsync(default!, default, default);
        _ = emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default!, default!, default);
    }

    [Fact]
    public async Task ForgotPassword_KnownEmail_IssuesAndEmailsCode()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await CreateUserAsync(writeDb, readDb, AccountStatus.Active);
        var otpService = CreateOtpService();
        var emailSender = Substitute.For<IEmailSender>();

        var handler = new ForgotPasswordCommandHandler(
            new UnitOfWork(writeDb), otpService, emailSender, TestOtpOptions(),
            Substitute.For<ILogger<ForgotPasswordCommandHandler>>());

        await handler.Handle(new ForgotPasswordCommand(Email), CancellationToken.None);

        await otpService.Received(1).IssueAsync(
            Email, OtpPurpose.PasswordReset, Arg.Any<CancellationToken>());
        await emailSender.Received(1).SendAsync(
            Email,
            Arg.Is<string>(subject => subject.Contains("reset", StringComparison.OrdinalIgnoreCase)),
            Arg.Is<string>(body => body.Contains("123456")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResendVerification_ActiveCodeExists_DoesNotSendAnotherEmail()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await CreateUserAsync(writeDb, readDb, AccountStatus.PendingVerification);
        var otpService = CreateOtpService();
        otpService.IssueAsync(Arg.Any<string>(), Arg.Any<OtpPurpose>(), Arg.Any<CancellationToken>())
            .Returns((OtpIssueResult?)null);
        var emailSender = Substitute.For<IEmailSender>();

        var handler = new ResendVerificationCommandHandler(
            new UnitOfWork(writeDb), otpService, emailSender, TestOtpOptions(),
            Substitute.For<ILogger<ResendVerificationCommandHandler>>());

        var response = await handler.Handle(new ResendVerificationCommand(Email), CancellationToken.None);

        response.Message.Should().NotBeNullOrWhiteSpace();
        _ = emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default!, default!, default);
    }

    [Fact]
    public async Task VerifyResetOtp_ConsumesCodeAndReturnsTicket()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        var otpService = Substitute.For<IOtpService>();
        otpService.IssueAsync(Arg.Any<string>(), Arg.Any<OtpPurpose>(), Arg.Any<CancellationToken>())
            .Returns(new OtpIssueResult("987654", Now.AddMinutes(10)));

        var handler = new VerifyResetOtpCommandHandler(
            new UnitOfWork(writeDb), otpService);

        var response = await handler.Handle(
            new VerifyResetOtpCommand(Email, "123456"),
            CancellationToken.None);

        await otpService.Received(1).VerifyAsync(
            Email, OtpPurpose.PasswordReset, "123456", Arg.Any<CancellationToken>());
        await otpService.Received(1).IssueAsync(
            Email, OtpPurpose.PasswordResetTicket, Arg.Any<CancellationToken>());
        response.Ticket.Should().Be("987654");
        response.TicketExpiresAtUtc.Should().Be(Now.AddMinutes(10));
    }

    [Fact]
    public async Task ResetPassword_ChangesPasswordSyncsReadModelAndReturnsJwt()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        var user = await CreateUserAsync(writeDb, readDb, AccountStatus.Active);
        var otpService = Substitute.For<IOtpService>();
        var hasher = new PasswordHasher<UserAccount>();
        var tokenService = CreateTokenService();

        var handler = new ResetPasswordCommandHandler(
            new UnitOfWork(writeDb), readDb, otpService, hasher, tokenService, CreateClock(),
            Substitute.For<ILogger<ResetPasswordCommandHandler>>());

        var response = await handler.Handle(
            new ResetPasswordCommand(Email, "654321", NewPassword, NewPassword),
            CancellationToken.None);

        await otpService.Received(1).VerifyAsync(
            Email, OtpPurpose.PasswordResetTicket, "654321", Arg.Any<CancellationToken>());

        var updated = await writeDb.Users.SingleAsync();
        hasher.VerifyHashedPassword(updated, updated.PasswordHash, OldPassword)
            .Should().Be(PasswordVerificationResult.Failed);
        hasher.VerifyHashedPassword(updated, updated.PasswordHash, NewPassword)
            .Should().Be(PasswordVerificationResult.Success);

        (await readDb.UserSummaries.SingleAsync()).LastLoginAtUtc.Should().Be(Now);
        response.AccessToken.Should().Be("jwt-token");
        response.UserId.Should().Be(user.Id);
    }

    private static async Task<UserAccount> CreateUserAsync(
        Infrastructure.Persistence.Write.WriteDbContext writeDb,
        Infrastructure.Persistence.Read.ReadDbContext readDb,
        AccountStatus status)
    {
        var user = new Customer
        {
            Name = "OTP User",
            Email = Email,
            NormalizedEmail = Email.ToUpperInvariant(),
            AccountStatus = status,
            Role = Role.Customer,
            CustomerType = CustomerType.Individual,
            PasswordHash = new PasswordHasher<UserAccount>().HashPassword(new Customer(), OldPassword)
        };

        writeDb.Users.Add(user);
        await writeDb.SaveChangesAsync();
        await UserSummarySync.UpsertAsync(readDb, user, CancellationToken.None);
        return user;
    }

    private static OtpOptions TestOtpOptions() => new()
    {
        Secret = "test-otp-secret",
        TtlMinutes = 10,
        MaxAttempts = 5
    };

    private static IOtpService CreateOtpService()
    {
        var otpService = Substitute.For<IOtpService>();
        otpService.IssueAsync(Arg.Any<string>(), Arg.Any<OtpPurpose>(), Arg.Any<CancellationToken>())
            .Returns(new OtpIssueResult("123456", Now.AddMinutes(10)));
        return otpService;
    }

    private static ITokenService CreateTokenService()
    {
        var tokenService = Substitute.For<ITokenService>();
        tokenService.GetExpiry().Returns(ExpiresAt);
        tokenService.GenerateAccessToken(Arg.Any<IEnumerable<Claim>>(), Arg.Any<DateTime?>())
            .Returns("jwt-token");
        return tokenService;
    }

    private static IDateTime CreateClock()
    {
        var clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        return clock;
    }
}
