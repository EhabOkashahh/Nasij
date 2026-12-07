using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Auth.Commands.RegisterUser;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;
using NasijGradProject.Infrastructure.Persistence;
using NSubstitute;

namespace NasijGradProject.Tests;

public class RegisterUserCommandHandlerTests
{
    private const string Password = "Str0ng!Pass";

    [Fact]
    public async Task Handle_Customer_CreatesPendingCustomerAndSendsVerificationEmail()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var (handler, otpService, emailSender) = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(CustomerCommand(), CancellationToken.None);

        response.Role.Should().Be(Role.Customer);
        response.AccountStatus.Should().Be(AccountStatus.PendingVerification);

        var user = await writeDb.Users.SingleAsync();
        user.Should().BeOfType<Customer>();
        ((Customer)user).CustomerType.Should().Be(CustomerType.Business);

        var summary = await readDb.UserSummaries.SingleAsync();
        summary.Id.Should().Be(response.Id);
        summary.AccountStatus.Should().Be(AccountStatus.PendingVerification);
        summary.CustomerType.Should().Be(CustomerType.Business);
        summary.Preferences.Should().Be("Prefers linen");

        _ = otpService.Received(1).IssueAsync(
            user.Email,
            OtpPurpose.EmailVerification,
            Arg.Any<CancellationToken>());
        await emailSender.Received(1).SendAsync(
            user.Email,
            Arg.Is<string>(subject => subject.Contains("verification", StringComparison.OrdinalIgnoreCase)),
            Arg.Is<string>(body => body.Contains("123456")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Designer_CreatesDesignerAndReadSummary()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var (handler, _, _) = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(DesignerCommand(), CancellationToken.None);

        response.AccountStatus.Should().Be(AccountStatus.PendingVerification);

        var user = await writeDb.Users.SingleAsync();
        user.Should().BeOfType<Designer>();
        ((Designer)user).Specialization.Should().Be("Embroidery");

        var summary = await readDb.UserSummaries.SingleAsync();
        summary.Role.Should().Be(Role.Designer);
        summary.Specialization.Should().Be("Embroidery");
        summary.ExperienceYears.Should().Be(4);
    }

    [Fact]
    public async Task Handle_Factory_CreatesFactoryAndReadSummary()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var (handler, _, _) = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(FactoryCommand(), CancellationToken.None);

        response.AccountStatus.Should().Be(AccountStatus.PendingVerification);

        var user = await writeDb.Users.SingleAsync();
        user.Should().BeOfType<Factory>();
        ((Factory)user).FactoryName.Should().Be("Cairo Textiles");

        var summary = await readDb.UserSummaries.SingleAsync();
        summary.Role.Should().Be(Role.Factory);
        summary.FactoryName.Should().Be("Cairo Textiles");
        summary.Country.Should().Be("Egypt");
        summary.City.Should().Be("Cairo");
        summary.ProductionCapacityPerMonth.Should().Be(500);
    }

    [Fact]
    public async Task Handle_DuplicateEmail_ThrowsConflict()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var (handler, _, _) = CreateHandler(writeDb, readDb);
        await handler.Handle(CustomerCommand(), CancellationToken.None);

        var act = () => handler.Handle(CustomerCommand(), CancellationToken.None);

        var exception = await act.Should().ThrowAsync<ConflictException>();
        exception.And.Code.Should().Be(ErrorCodes.EmailTaken);
    }

    [Fact]
    public async Task Handle_DuplicatePhone_ThrowsConflictWithPhoneTakenCode()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var (handler, _, _) = CreateHandler(writeDb, readDb);
        await handler.Handle(CustomerCommand(), CancellationToken.None);

        var duplicatePhone = CustomerCommand() with { Email = "customer2@nasij.local" };
        var act = () => handler.Handle(duplicatePhone, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<ConflictException>();
        exception.And.Code.Should().Be(ErrorCodes.PhoneTaken);
        (await writeDb.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Handle_PhoneWithWhitespace_DoesNotCreateDuplicate()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var (handler, _, _) = CreateHandler(writeDb, readDb);
        await handler.Handle(CustomerCommand(), CancellationToken.None);

        var padded = CustomerCommand() with { Email = "customer3@nasij.local", PhoneNumber = "  +1000000001  " };
        var act = () => handler.Handle(padded, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<ConflictException>();
        exception.And.Code.Should().Be(ErrorCodes.PhoneTaken);
    }

    private static (
        RegisterUserCommandHandler Handler,
        IOtpService OtpService,
        IEmailSender EmailSender) CreateHandler(
            Infrastructure.Persistence.Write.WriteDbContext writeDb,
            Infrastructure.Persistence.Read.ReadDbContext readDb)
    {
        var otpService = Substitute.For<IOtpService>();
        otpService.IssueAsync(
                Arg.Any<string>(),
                Arg.Any<OtpPurpose>(),
                Arg.Any<CancellationToken>())
            .Returns(new OtpIssueResult("123456", DateTime.UtcNow.AddMinutes(10)));

        var emailSender = Substitute.For<IEmailSender>();

        var handler = new RegisterUserCommandHandler(
            new UnitOfWork(writeDb),
            writeDb,
            readDb,
            new PasswordHasher<UserAccount>(),
            otpService,
            emailSender,
            new OtpOptions { Secret = "test-otp-secret", TtlMinutes = 10, MaxAttempts = 5 },
            Substitute.For<ILogger<RegisterUserCommandHandler>>());

        return (handler, otpService, emailSender);
    }

    private static RegisterUserCommand CustomerCommand() => new(
        "Ehab Okashah",
        "customer@nasij.local",
        "+1000000001",
        Password,
        Password,
        Role.Customer,
        CustomerType.Business,
        "Prefers linen",
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null);

    private static RegisterUserCommand DesignerCommand() => new(
        "Designer One",
        "designer@nasij.local",
        "+1000000002",
        Password,
        Password,
        Role.Designer,
        null,
        null,
        "Embroidery",
        "Handmade specialist",
        4,
        null,
        null,
        null,
        null,
        null);

    private static RegisterUserCommand FactoryCommand() => new(
        "Factory One",
        "factory@nasij.local",
        "+1000000003",
        Password,
        Password,
        Role.Factory,
        null,
        null,
        null,
        null,
        null,
        "Cairo Textiles",
        "Egypt",
        "Cairo",
        "15 Industrial Street",
        500);
}
