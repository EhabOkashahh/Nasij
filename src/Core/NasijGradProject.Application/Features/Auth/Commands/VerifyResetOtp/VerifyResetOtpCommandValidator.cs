using FluentValidation;

namespace NasijGradProject.Application.Features.Auth.Commands.VerifyResetOtp;

public sealed class VerifyResetOtpCommandValidator : AbstractValidator<VerifyResetOtpCommand>
{
    public VerifyResetOtpCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(x => x.Code)
            .NotEmpty()
            .Length(6)
            .Matches("^[0-9]{6}$").WithMessage("Code must be 6 digits.");
    }
}
