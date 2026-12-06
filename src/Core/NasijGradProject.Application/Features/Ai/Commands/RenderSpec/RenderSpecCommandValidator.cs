using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.RenderSpec;

public sealed class RenderSpecCommandValidator : AbstractValidator<RenderSpecCommand>
{
    public RenderSpecCommandValidator()
    {
        RuleFor(x => x.Spec).NotNull();
    }
}
