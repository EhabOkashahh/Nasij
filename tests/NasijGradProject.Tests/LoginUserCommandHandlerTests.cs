using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Features.Auth.Commands.LoginUser;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Infrastructure.Persistence;
using NSubstitute;

namespace NasijGradProject.Tests;

public class LoginUserCommandHandlerTests
{
    private const string Password = "Str0ng!Pass";
    private static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ExpiresAt = Now.AddDays(7);

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsTokenAndUpdatesLastLogin()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();

        var user = await CreateUserAsync(writeDb, AccountStatus.Active);
        var (handler, tokenService) = CreateHandler(writeDb, readDb);

        var response = await handler.Handle(new LoginUserCommand(user.Email, Password), CancellationToken.None);

        response.AccessToken.Should().Be("jwt-token");
        response.ExpiresAtUtc.Should().Be(ExpiresAt);
        response.UserId.Should().Be(user.Id);

        var updated = await writeDb.Users.SingleAsync();
        updated.LastLoginAtUtc.Should().Be(Now);

        var summary = await readDb.UserSummaries.SingleAsync();
        summary.LastLoginAtUtc.Should().Be(Now);

        tokenService.Received(1).GenerateAccessToken(
            Arg.Is<IEnumerable<Claim>>(claims => claims.Any(c => c.Type == ClaimTypes.Role && c.Value == Role.Customer.ToString())),
            ExpiresAt);
    }

    [Fact]
    public async Task Handle_WrongPassword_ThrowsUnauthorized()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();

        var user = await CreateUserAsync(writeDb, AccountStatus.Active);
        var (handler, _) = CreateHandler(writeDb, readDb);

        var act = () => handler.Handle(new LoginUserCommand(user.Email, "Wr0ng!Pass"), CancellationToken.None);

        await act.Should().ThrowAsync<UnAuthorizedException>();
    }

    [Fact]
    public async Task Handle_InactiveAccount_ThrowsUnauthorized()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();

        var user = await CreateUserAsync(writeDb, AccountStatus.Suspended);
        var (handler, _) = CreateHandler(writeDb, readDb);

        var act = () => handler.Handle(new LoginUserCommand(user.Email, Password), CancellationToken.None);

        await act.Should().ThrowAsync<UnAuthorizedException>();
    }

    [Fact]
    public async Task Handle_PendingVerification_ThrowsForbidden()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        await using var readDb = TestDb.CreateReadDb();

        var user = await CreateUserAsync(writeDb, AccountStatus.PendingVerification);
        var (handler, _) = CreateHandler(writeDb, readDb);

        var act = () => handler.Handle(new LoginUserCommand(user.Email, Password), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    private static async Task<UserAccount> CreateUserAsync(
        Infrastructure.Persistence.Write.WriteDbContext writeDb,
        AccountStatus status)
    {
        var user = new Customer
        {
            Name = "Customer One",
            Email = "customer@nasij.local",
            NormalizedEmail = "CUSTOMER@NASIJ.LOCAL",
            AccountStatus = status,
            Role = Role.Customer,
            CustomerType = CustomerType.Individual
        };

        user.PasswordHash = new PasswordHasher<UserAccount>().HashPassword(user, Password);

        writeDb.Users.Add(user);
        await writeDb.SaveChangesAsync();
        return user;
    }

    private static (LoginUserCommandHandler Handler, ITokenService TokenService) CreateHandler(
        Infrastructure.Persistence.Write.WriteDbContext writeDb,
        Infrastructure.Persistence.Read.ReadDbContext readDb)
    {
        var hasher = new PasswordHasher<UserAccount>();
        var tokenService = Substitute.For<ITokenService>();
        tokenService.GetExpiry().Returns(ExpiresAt);
        tokenService.GenerateAccessToken(Arg.Any<IEnumerable<Claim>>(), Arg.Any<DateTime?>()).Returns("jwt-token");

        var clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);

        var handler = new LoginUserCommandHandler(
            new UnitOfWork(writeDb),
            readDb,
            hasher,
            tokenService,
            clock,
            Substitute.For<ILogger<LoginUserCommandHandler>>());

        return (handler, tokenService);
    }
}
