using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateTechPack;

public sealed class GenerateDesignTechPackCommandValidator : AbstractValidator<GenerateDesignTechPackCommand>
{
    public GenerateDesignTechPackCommandValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
        RuleFor(x => x.RevisionId).NotEmpty();
        RuleFor(x => x.EditorialFlatUrl).MaximumLength(2048);
    }
}
