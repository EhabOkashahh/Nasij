using FluentValidation;

namespace NasijGradProject.Application.Features.Ai.Commands.UpdateArtworkPosition;

public sealed class UpdateArtworkPositionCommandValidator : AbstractValidator<UpdateArtworkPositionCommand>
{
    public UpdateArtworkPositionCommandValidator()
    {
        RuleFor(x => x.Spec).NotNull();

        RuleFor(x => x.ArtworkId)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.XPct).InclusiveBetween(0, 100);
        RuleFor(x => x.YPct).InclusiveBetween(0, 100);

        RuleFor(x => x.WidthCm).InclusiveBetween(2, 42).When(x => x.WidthCm.HasValue);
        RuleFor(x => x.HeightCm).InclusiveBetween(2, 50).When(x => x.HeightCm.HasValue);
        RuleFor(x => x.OffsetFromNeckCm).InclusiveBetween(2, 65).When(x => x.OffsetFromNeckCm.HasValue);
    }
}
