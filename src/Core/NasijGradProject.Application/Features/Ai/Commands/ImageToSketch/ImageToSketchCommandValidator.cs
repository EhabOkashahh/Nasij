using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Ai.Validators;

namespace NasijGradProject.Application.Features.Ai.Commands.ImageToSketch;

public sealed class ImageToSketchCommandValidator : AbstractValidator<ImageToSketchCommand>
{
    public ImageToSketchCommandValidator(NasijAiOptions options)
    {
        RuleFor(x => x.Image)
            .NotNull().WithMessage("The image file is required.")
            .SetValidator(new AiFileValidator(options));

        RuleFor(x => x.BackImage).SetValidator(new AiFileValidator(options));
        RuleFor(x => x.DetailImage).SetValidator(new AiFileValidator(options));
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
