using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;

public sealed record ExportCadSvgCommand(
    string? FrontImageUrl,
    string? BackImageUrl,
    string View,
    string? JobId) : IRequest<AiBinaryResponse>;
