using FluentValidation;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Auth.Commands.RegisterUser;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
            .Equal(x => x.Password).WithMessage("Passwords do not match.");

        RuleFor(x => x.Role)
            .IsInEnum()
            .Must(role => role is Role.Customer or Role.Designer or Role.Factory)
            .WithMessage("Role must be Customer, Designer, or Factory.");

        When(x => x.Role == Role.Customer, () =>
        {
            RuleFor(x => x.CustomerType)
                .NotNull()
                .IsInEnum();
        });

        When(x => x.Role == Role.Designer, () =>
        {
            RuleFor(x => x.Specialization)
                .NotEmpty()
                .MaximumLength(150);

            RuleFor(x => x.Bio)
                .MaximumLength(2000)
                .When(x => !string.IsNullOrWhiteSpace(x.Bio));

            RuleFor(x => x.ExperienceYears)
                .NotNull()
                .GreaterThanOrEqualTo(0);
        });

        When(x => x.Role == Role.Factory, () =>
        {
            RuleFor(x => x.FactoryName)
                .NotEmpty()
                .MaximumLength(150);

            RuleFor(x => x.Country)
                .NotEmpty()
                .MaximumLength(100);

            RuleFor(x => x.City)
                .NotEmpty()
                .MaximumLength(100);

            RuleFor(x => x.Address)
                .MaximumLength(300)
                .When(x => !string.IsNullOrWhiteSpace(x.Address));

            RuleFor(x => x.ProductionCapacityPerMonth)
                .NotNull()
                .GreaterThanOrEqualTo(0);
        });
    }
}
