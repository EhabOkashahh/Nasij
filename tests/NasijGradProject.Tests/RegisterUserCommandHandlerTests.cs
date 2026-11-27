using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Features.Auth.Commands.RegisterUser;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NSubstitute;

namespace NasijGradProject.Tests;

public class RegisterUserCommandHandlerTests
{
    private const string Password = "Str0ng!Pass";

    [Fact]
    public async Task Handle_Customer_CreatesCustomerAndReadSummary()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var handler = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(CustomerCommand(), CancellationToken.None);

        response.Role.Should().Be(Role.Customer);

        var user = await writeDb.Users.SingleAsync();
        user.Should().BeOfType<Customer>();
        ((Customer)user).CustomerType.Should().Be(CustomerType.Business);

        var summary = await readDb.UserSummaries.SingleAsync();
        summary.Id.Should().Be(response.Id);
        summary.CustomerType.Should().Be(CustomerType.Business);
        summary.Preferences.Should().Be("Prefers linen");
    }

    [Fact]
    public async Task Handle_Designer_CreatesDesignerAndReadSummary()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();
        await TestDb.SeedRolesAsync(writeDb);

        var handler = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(DesignerCommand(), CancellationToken.None);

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

        var handler = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(FactoryCommand(), CancellationToken.None);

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

        var handler = CreateHandler(writeDb, readDb);
        await handler.Handle(CustomerCommand(), CancellationToken.None);

        var act = () => handler.Handle(CustomerCommand(), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    private static RegisterUserCommandHandler CreateHandler(
        Infrastructure.Persistence.Write.WriteDbContext writeDb,
        Infrastructure.Persistence.Read.ReadDbContext readDb)
    {
        return new RegisterUserCommandHandler(
            writeDb,
            readDb,
            new PasswordHasher<UserAccount>(),
            Substitute.For<ILogger<RegisterUserCommandHandler>>());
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
