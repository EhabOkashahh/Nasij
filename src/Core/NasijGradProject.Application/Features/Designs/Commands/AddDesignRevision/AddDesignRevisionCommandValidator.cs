using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Commands.AddDesignRevision;

public sealed class AddDesignRevisionCommandValidator : AbstractValidator<AddDesignRevisionCommand>
{
    public AddDesignRevisionCommandValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
        RuleFor(x => x.Spec).NotNull();
        RuleFor(x => x.Notes).MaximumLength(4000);
        RuleFor(x => x.Instruction).MaximumLength(4000);
        RuleFor(x => x.EngineUsed).MaximumLength(64);

        RuleFor(x => x.FrontPngUrl).MaximumLength(2048);
        RuleFor(x => x.FrontSvgUrl).MaximumLength(2048);
        RuleFor(x => x.BackPngUrl).MaximumLength(2048);
        RuleFor(x => x.BackSvgUrl).MaximumLength(2048);
        RuleFor(x => x.FrontEditorialFlatUrl).MaximumLength(2048);
        RuleFor(x => x.BackEditorialFlatUrl).MaximumLength(2048);
    }
}
