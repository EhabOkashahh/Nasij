using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Commands.ArchiveDesign;

public sealed class ArchiveDesignCommandValidator : AbstractValidator<ArchiveDesignCommand>
{
    public ArchiveDesignCommandValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
    }
}
