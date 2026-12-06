using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.EditorialFlat;

public sealed class EditorialFlatCommandValidator : AbstractValidator<EditorialFlatCommand>
{
    public EditorialFlatCommandValidator()
    {
        RuleFor(x => x.Spec).NotNull();
        RuleFor(x => x.Instruction).MaximumLength(4000);
        RuleFor(x => x.BaseImageUrl).MaximumLength(2048);
    }
}
