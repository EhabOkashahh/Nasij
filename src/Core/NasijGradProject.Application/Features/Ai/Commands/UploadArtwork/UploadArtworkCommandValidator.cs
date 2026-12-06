using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.Ai.Validators;

namespace NasijGradProject.Application.Features.Ai.Commands.UploadArtwork;

public sealed class UploadArtworkCommandValidator : AbstractValidator<UploadArtworkCommand>
{
    private static readonly string[] Zones =
    [
        "left_chest", "right_chest", "center_chest", "full_back",
        "nape_neck", "left_sleeve", "right_sleeve", "hem_label"
    ];

    private static readonly string[] Techniques =
    [
        "screen_print", "embroidery", "dtg_digital",
        "heat_transfer", "woven_patch", "puff_print"
    ];

    public UploadArtworkCommandValidator(NasijAiOptions options)
    {
        RuleFor(x => x.Image)
            .NotNull().WithMessage("The artwork image file is required.")
            .SetValidator(new AiFileValidator(options, allowSvg: true));

        RuleFor(x => x.Name).MaximumLength(200);

        RuleFor(x => x.Zone)
            .Must(zone => Zones.Contains(zone, StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.Zone))
            .WithMessage("Zone must be one of: left_chest, right_chest, center_chest, full_back, " +
                         "nape_neck, left_sleeve, right_sleeve, hem_label.");

        RuleFor(x => x.Technique)
            .Must(technique => Techniques.Contains(technique, StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.Technique))
            .WithMessage("Technique must be one of: screen_print, embroidery, dtg_digital, " +
                         "heat_transfer, woven_patch, puff_print.");

        RuleFor(x => x.WidthCm).InclusiveBetween(2, 42).When(x => x.WidthCm.HasValue);
        RuleFor(x => x.HeightCm).InclusiveBetween(2, 50).When(x => x.HeightCm.HasValue);
        RuleFor(x => x.OffsetFromNeckCm).InclusiveBetween(2, 65).When(x => x.OffsetFromNeckCm.HasValue);
        RuleFor(x => x.ColorCount).InclusiveBetween(1, 12).When(x => x.ColorCount.HasValue);
    }
}
