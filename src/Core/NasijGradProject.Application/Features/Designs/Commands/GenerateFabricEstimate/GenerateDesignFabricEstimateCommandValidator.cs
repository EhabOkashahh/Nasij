using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateFabricEstimate;

public sealed class GenerateDesignFabricEstimateCommandValidator : AbstractValidator<GenerateDesignFabricEstimateCommand>
{
    public GenerateDesignFabricEstimateCommandValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
        RuleFor(x => x.RevisionId).NotEmpty();
    }
}
