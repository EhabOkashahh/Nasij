using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.RecalculateSize;

public sealed class RecalculateSizeCommandValidator : AbstractValidator<RecalculateSizeCommand>
{
    private static readonly string[] Sizes = ["XXS", "XS", "S", "M", "L", "XL", "2XL", "3XL", "CUSTOM"];
    private static readonly string[] SizeSystems = ["ALPHA", "US", "EU", "CUSTOM"];

    public RecalculateSizeCommandValidator()
    {
        RuleFor(x => x.Spec).NotNull();

        RuleFor(x => x.GlobalSize)
            .NotEmpty()
            .Must(size => Sizes.Contains(size, StringComparer.OrdinalIgnoreCase))
            .WithMessage("GlobalSize must be one of: XXS, XS, S, M, L, XL, 2XL, 3XL, CUSTOM.");

        RuleFor(x => x.SizeSystem!)
            .Must(system => SizeSystems.Contains(system, StringComparer.OrdinalIgnoreCase))
            .WithMessage("SizeSystem must be one of: ALPHA, US, EU, CUSTOM.")
            .When(x => !string.IsNullOrWhiteSpace(x.SizeSystem));
    }
}
