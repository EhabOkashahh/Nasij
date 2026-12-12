using FluentValidation;

namespace NasijGradProject.Application.Features.Auth.Queries.CheckEmail;

public sealed class CheckEmailQueryValidator : AbstractValidator<CheckEmailQuery>
{
    public CheckEmailQueryValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);
    }
}
