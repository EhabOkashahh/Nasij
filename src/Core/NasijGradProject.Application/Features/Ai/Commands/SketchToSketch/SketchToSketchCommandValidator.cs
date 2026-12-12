using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Ai.Validators;

namespace NasijGradProject.Application.Features.Ai.Commands.SketchToSketch;

public sealed class SketchToSketchCommandValidator : AbstractValidator<SketchToSketchCommand>
{
    private static readonly string[] Views = ["front_and_back", "front", "back"];

    public SketchToSketchCommandValidator(NasijAiOptions options)
    {
        var fileValidator = new AiFileValidator(options);

        RuleFor(x => x.SpecJson)
            .Must(spec => !string.IsNullOrWhiteSpace(spec))
            .When(x => !IsDirectUpload(x))
            .WithMessage(
                "Send the 'spec' field as JSON text: the .spec object, or the whole image-to-sketch response. " +
                "For a direct rough-sketch upload send a 'file' instead.");

        RuleFor(x => x.Instruction)
            .Must(instruction => !string.IsNullOrWhiteSpace(instruction))
            .When(x => !IsDirectUpload(x))
            .WithMessage("An edit instruction is required unless a sketch file is uploaded.");

        RuleFor(x => x.Instruction)
            .MaximumLength(4000)
            .When(x => !string.IsNullOrWhiteSpace(x.Instruction));

        RuleFor(x => x.FrontFile).SetValidator(fileValidator);
        RuleFor(x => x.BackFile).SetValidator(fileValidator);
        RuleFor(x => x.CurrentFrontPng).SetValidator(fileValidator);
        RuleFor(x => x.CurrentBackPng).SetValidator(fileValidator);
        RuleFor(x => x.RefImage).SetValidator(fileValidator);
        RuleFor(x => x.Overlay).SetValidator(fileValidator);

        RuleFor(x => x.SourceFrontUrl).MaximumLength(2048);
        RuleFor(x => x.SourceBackUrl).MaximumLength(2048);

        RuleFor(x => x.Views)
            .Must(views => Views.Contains(views!.Trim(), StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.Views))
            .WithMessage("views must be one of: front_and_back, front, back.");
    }

    private static bool IsDirectUpload(SketchToSketchCommand command) =>
        command.FrontFile is not null ||
        command.CurrentFrontPng is not null ||
        !string.IsNullOrWhiteSpace(command.SourceFrontUrl);
}
