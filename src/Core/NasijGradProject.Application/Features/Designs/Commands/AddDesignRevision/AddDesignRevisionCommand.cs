using MediatR;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Commands.AddDesignRevision;

public sealed record AddDesignRevisionCommand(
    Guid DesignerId,
    Guid DesignId,
    GarmentSpec Spec,
    string? Notes,
    string? Instruction,
    string? EngineUsed,
    string? FrontPngUrl,
    string? FrontSvgUrl,
    string? BackPngUrl,
    string? BackSvgUrl,
    string? FrontEditorialFlatUrl,
    string? BackEditorialFlatUrl) : IRequest<DesignRevisionResponse>;
