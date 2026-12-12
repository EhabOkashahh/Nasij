using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Ai.Validators;

namespace NasijGradProject.Application.Features.Ai.Commands.ImageToSketch;

public sealed class ImageToSketchCommandValidator : AbstractValidator<ImageToSketchCommand>
{
    private static readonly string[] OutputStyles = ["colored", "line_art"];

    public ImageToSketchCommandValidator(NasijAiOptions options)
    {
        RuleFor(x => x.Image)
            .NotNull().WithMessage("The image file is required.")
            .SetValidator(new AiFileValidator(options));

        RuleFor(x => x.BackImage).SetValidator(new AiFileValidator(options));
        RuleFor(x => x.DetailImage).SetValidator(new AiFileValidator(options));
        RuleFor(x => x.Notes).MaximumLength(4000);
        RuleFor(x => x.Prompt).MaximumLength(4000);
        RuleFor(x => x.Style).MaximumLength(100);
        RuleFor(x => x.Mode).MaximumLength(100);
        RuleFor(x => x.AspectRatio).MaximumLength(16);

        RuleFor(x => x.OutputStyle)
            .Must(style => OutputStyles.Contains(style!.Trim(), StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.OutputStyle))
            .WithMessage("outputStyle must be 'colored' or 'line_art'.");
    }
}
