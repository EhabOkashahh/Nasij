using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Ai.Validators;

namespace NasijGradProject.Application.Features.Ai.Commands.MashupToSketch;

public sealed class MashupToSketchCommandValidator : AbstractValidator<MashupToSketchCommand>
{
    public MashupToSketchCommandValidator(NasijAiOptions options)
    {
        RuleFor(x => x.Images)
            .NotNull()
            .Must(images => images.Count is >= 1 and <= 4)
            .WithMessage("Upload between 1 and 4 inspiration images.");

        RuleForEach(x => x.Images).SetValidator(new AiFileValidator(options));

        RuleFor(x => x.DesignBrief).MaximumLength(4000);
    }
}
