using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using NasijGradProject.Application.Features.Auth.Queries.CheckEmail;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Tests;

public class CheckEmailQueryTests
{
    private const string Email = "check-email@nasij.local";

    [Fact]
    public async Task KnownEmail_ReturnsExistsWithMessage()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        writeDb.Users.Add(NewCustomer());
        await writeDb.SaveChangesAsync();

        var handler = new CheckEmailQueryHandler(writeDb);

        var response = await handler.Handle(new CheckEmailQuery("  " + Email.ToUpperInvariant() + " "), CancellationToken.None);

        response.Exists.Should().BeTrue();
        response.Email.Should().Be(Email);
        response.Message.Should().Be(ErrorMessages.Get(ErrorCodes.EmailRegistered, "en"));
    }

    [Fact]
    public async Task UnknownEmail_ThrowsNotFoundWithMessage()
    {
        await using var writeDb = TestDb.CreateWriteDb();
        var handler = new CheckEmailQueryHandler(writeDb);

        var act = () => handler.Handle(new CheckEmailQuery("nobody@nasij.local"), CancellationToken.None);

        var error = await act.Should().ThrowAsync<NotFoundException>();
        error.Which.Code.Should().Be(ErrorCodes.EmailNotFound);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Validator_RejectsMissingOrInvalidEmail(string? email)
    {
        var result = new CheckEmailQueryValidator().Validate(new CheckEmailQuery(email));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validator_AcceptsValidEmail()
    {
        var result = new CheckEmailQueryValidator().Validate(new CheckEmailQuery(Email));

        result.IsValid.Should().BeTrue();
    }

    private static Customer NewCustomer() => new()
    {
        Name = "Check Email User",
        Email = Email,
        NormalizedEmail = Email.ToUpperInvariant(),
        AccountStatus = AccountStatus.Active,
        Role = Role.Customer,
        CustomerType = CustomerType.Individual,
        PasswordHash = new PasswordHasher<UserAccount>().HashPassword(new Customer(), "Str0ng!Pass")
    };
}
