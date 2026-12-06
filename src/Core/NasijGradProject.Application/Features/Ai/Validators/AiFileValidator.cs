using FluentValidation;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Validators;

public sealed class AiFileValidator : AbstractValidator<AiFile?>
{
    private readonly string[] _allowedExtensions;

    public AiFileValidator(NasijAiOptions options, bool allowSvg = false)
    {
        _allowedExtensions = allowSvg
            ? [".jpg", ".jpeg", ".png", ".webp", ".svg"]
            : [".jpg", ".jpeg", ".png", ".webp"];

        var maxMb = options.MaxImageBytes / (1024d * 1024d);
        var allowed = string.Join(", ", _allowedExtensions.Select(extension => extension.TrimStart('.')));

        When(x => x is not null, () =>
        {
            RuleFor(x => x!.Length)
                .GreaterThan(0).WithMessage("The uploaded image is empty.")
                .LessThanOrEqualTo(options.MaxImageBytes)
                .WithMessage($"The uploaded image must be at most {maxMb:0.#} MB.");

            RuleFor(x => x!.FileName)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("The uploaded image must have a file name.")
                .Must(HaveSupportedExtension)
                .WithMessage($"Unsupported image format. Allowed formats: {allowed}.");

            RuleFor(x => x!.ContentType)
                .Must(type => string.IsNullOrWhiteSpace(type) ||
                              type.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                .WithMessage("The uploaded file is not an image.");
        });
    }

    private bool HaveSupportedExtension(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) &&
        _allowedExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant());
}
