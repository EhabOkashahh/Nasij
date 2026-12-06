using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Commands.UpdateDesign;

public sealed class UpdateDesignCommandValidator : AbstractValidator<UpdateDesignCommand>
{
    public UpdateDesignCommandValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
        RuleFor(x => x.Title).MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status is not null);
    }
}
