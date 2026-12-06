using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.GenerateTechPack;

public sealed class GenerateTechPackCommandValidator : AbstractValidator<GenerateTechPackCommand>
{
    public GenerateTechPackCommandValidator()
    {
        RuleFor(x => x.Spec).NotNull();
    }
}
