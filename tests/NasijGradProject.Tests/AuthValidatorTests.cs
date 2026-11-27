using FluentAssertions;
using NasijGradProject.Application.Features.Auth.Commands.LoginUser;
using NasijGradProject.Application.Features.Auth.Commands.RegisterUser;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Tests;

public class AuthValidatorTests
{
    [Fact]
    public void RegisterValidator_AdminRole_IsInvalid()
    {
        var command = ValidCommand() with { Role = Role.Admin, CustomerType = null };

        var result = new RegisterUserCommandValidator().Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterUserCommand.Role));
    }

    [Fact]
    public void RegisterValidator_FactoryWithoutFactoryName_IsInvalid()
    {
        var command = ValidCommand() with
        {
            Role = Role.Factory,
            CustomerType = null,
            Country = "Egypt",
            City = "Cairo",
            ProductionCapacityPerMonth = 10
        };

        var result = new RegisterUserCommandValidator().Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterUserCommand.FactoryName));
    }

    [Fact]
    public void RegisterValidator_WeakPassword_IsInvalid()
    {
        var command = ValidCommand() with { Password = "password", ConfirmPassword = "password" };

        var result = new RegisterUserCommandValidator().Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void LoginValidator_EmptyEmail_IsInvalid()
    {
        var result = new LoginUserCommandValidator().Validate(new LoginUserCommand(string.Empty, "Password1!"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(LoginUserCommand.Email));
    }

    private static RegisterUserCommand ValidCommand() => new(
        "Test User",
        "test@nasij.local",
        null,
        "Str0ng!Pass",
        "Str0ng!Pass",
        Role.Customer,
        CustomerType.Individual,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null);
}
