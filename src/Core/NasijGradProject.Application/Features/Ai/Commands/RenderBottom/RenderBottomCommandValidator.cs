using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Ai.Validators;

namespace NasijGradProject.Application.Features.Ai.Commands.RenderBottom;

public sealed class RenderBottomCommandValidator : AbstractValidator<RenderBottomCommand>
{
    public RenderBottomCommandValidator(NasijAiOptions options)
    {
        RuleFor(x => x.BottomSpecJson)
            .NotEmpty()
            .WithMessage("Send the bottom_spec_json field as JSON text: the Stage 01 bottom_spec object.");

        RuleFor(x => x.Image).SetValidator(new AiFileValidator(options));
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
