using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Commands.CreateDesign;

public sealed class CreateDesignCommandValidator : AbstractValidator<CreateDesignCommand>
{
    public CreateDesignCommandValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(4000);

        RuleFor(x => x.FrontPngUrl).MaximumLength(2048);
        RuleFor(x => x.FrontSvgUrl).MaximumLength(2048);
        RuleFor(x => x.BackPngUrl).MaximumLength(2048);
        RuleFor(x => x.BackSvgUrl).MaximumLength(2048);
        RuleFor(x => x.FrontEditorialFlatUrl).MaximumLength(2048);
        RuleFor(x => x.BackEditorialFlatUrl).MaximumLength(2048);
    }
}
