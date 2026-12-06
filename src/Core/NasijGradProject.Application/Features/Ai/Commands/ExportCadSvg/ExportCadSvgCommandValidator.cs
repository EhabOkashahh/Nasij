using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;

public sealed class ExportCadSvgCommandValidator : AbstractValidator<ExportCadSvgCommand>
{
    private static readonly string[] Views = ["front", "back"];

    public ExportCadSvgCommandValidator()
    {
        RuleFor(x => x.View)
            .NotEmpty()
            .Must(view => Views.Contains(view.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("View must be 'front' or 'back'.");

        RuleFor(x => x.FrontImageUrl)
            .NotEmpty()
            .When(x => string.Equals(x.View?.Trim(), "front", StringComparison.OrdinalIgnoreCase))
            .WithMessage("frontImageUrl is required when view is 'front'.");

        RuleFor(x => x.BackImageUrl)
            .NotEmpty()
            .When(x => string.Equals(x.View?.Trim(), "back", StringComparison.OrdinalIgnoreCase))
            .WithMessage("backImageUrl is required when view is 'back'.");

        RuleFor(x => x.FrontImageUrl).MaximumLength(2048);
        RuleFor(x => x.BackImageUrl).MaximumLength(2048);
        RuleFor(x => x.JobId).MaximumLength(200);
    }
}
