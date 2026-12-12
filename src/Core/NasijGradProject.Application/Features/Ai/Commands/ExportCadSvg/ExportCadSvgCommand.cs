using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;

public sealed record ExportCadSvgCommand(
    string? FrontImageUrl,
    string? BackImageUrl,
    string? ImageUrl,
    string? CombinedImageUrl,
    string View,
    string? OutputStyle,
    string? JobId) : IRequest<AiBinaryResponse>;
