using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.GeneratePattern;

public sealed class GeneratePatternCommandValidator : AbstractValidator<GeneratePatternCommand>
{
    public GeneratePatternCommandValidator()
    {
        RuleFor(x => x.BaseSize)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.SeamAllowanceCm)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(20);

        RuleFor(x => x.HemAllowanceCm)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(20);

        RuleFor(x => x.FabricWidthCm)
            .GreaterThan(0)
            .LessThanOrEqualTo(300);

        RuleFor(x => x.Sizes)
            .Must(sizes => sizes.Count <= 20)
            .WithMessage("Send at most 20 sizes.")
            .Must(sizes => sizes.All(size => !string.IsNullOrWhiteSpace(size) && size.Length <= 20))
            .WithMessage("Each size must be a short, non-empty label.");

        RuleFor(x => x.StyleName)
            .MaximumLength(200);
    }
}
