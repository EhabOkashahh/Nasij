using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;

public sealed class ExportCadSvgCommandValidator : AbstractValidator<ExportCadSvgCommand>
{
    private static readonly string[] Views = ["front", "back", "combined"];
    private static readonly string[] OutputStyles = ["auto", "colored", "line_art"];

    // Data URIs and raw base64 images are valid input, so the URL cap is only a guard.
    private const int MaxImageValueLength = 8_000_000;

    public ExportCadSvgCommandValidator()
    {
        RuleFor(x => x.View)
            .NotEmpty()
            .Must(view => Views.Contains(view.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("View must be 'front', 'back' or 'combined'.");

        RuleFor(x => x.OutputStyle)
            .Must(style => OutputStyles.Contains(style!.Trim(), StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.OutputStyle))
            .WithMessage("outputStyle must be 'auto', 'colored' or 'line_art'.");

        RuleFor(x => x.FrontImageUrl)
            .Must((command, front) =>
                !string.IsNullOrWhiteSpace(front) ||
                !string.IsNullOrWhiteSpace(command.ImageUrl) ||
                !string.IsNullOrWhiteSpace(command.CombinedImageUrl))
            .When(x => string.Equals(x.View?.Trim(), "front", StringComparison.OrdinalIgnoreCase))
            .WithMessage("frontImageUrl (or imageUrl) is required when view is 'front'.");

        RuleFor(x => x.BackImageUrl)
            .Must((command, back) =>
                !string.IsNullOrWhiteSpace(back) ||
                !string.IsNullOrWhiteSpace(command.ImageUrl) ||
                !string.IsNullOrWhiteSpace(command.CombinedImageUrl))
            .When(x => string.Equals(x.View?.Trim(), "back", StringComparison.OrdinalIgnoreCase))
            .WithMessage("backImageUrl (or imageUrl) is required when view is 'back'.");

        RuleFor(x => x.ImageUrl)
            .Must((command, image) =>
                !string.IsNullOrWhiteSpace(image) ||
                !string.IsNullOrWhiteSpace(command.CombinedImageUrl) ||
                (!string.IsNullOrWhiteSpace(command.FrontImageUrl) &&
                 !string.IsNullOrWhiteSpace(command.BackImageUrl)))
            .When(x => string.Equals(x.View?.Trim(), "combined", StringComparison.OrdinalIgnoreCase))
            .WithMessage(
                "imageUrl, or both frontImageUrl and backImageUrl, is required when view is 'combined'.");

        RuleFor(x => x.FrontImageUrl).MaximumLength(MaxImageValueLength);
        RuleFor(x => x.BackImageUrl).MaximumLength(MaxImageValueLength);
        RuleFor(x => x.ImageUrl).MaximumLength(MaxImageValueLength);
        RuleFor(x => x.CombinedImageUrl).MaximumLength(MaxImageValueLength);
        RuleFor(x => x.JobId).MaximumLength(200);
    }
}
