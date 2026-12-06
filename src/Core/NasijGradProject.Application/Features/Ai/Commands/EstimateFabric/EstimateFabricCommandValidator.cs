using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.EstimateFabric;

public sealed class EstimateFabricCommandValidator : AbstractValidator<EstimateFabricCommand>
{
    public EstimateFabricCommandValidator()
    {
        RuleFor(x => x.Spec).NotNull();
    }
}
