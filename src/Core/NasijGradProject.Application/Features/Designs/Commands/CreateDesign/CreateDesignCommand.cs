using MediatR;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Commands.CreateDesign;

public sealed record CreateDesignCommand(
    Guid DesignerId,
    string Title,
    string? Description,
    GarmentSpec? Spec,
    string? Notes,
    string? FrontPngUrl,
    string? FrontSvgUrl,
    string? BackPngUrl,
    string? BackSvgUrl,
    string? FrontEditorialFlatUrl,
    string? BackEditorialFlatUrl) : IRequest<DesignResponse>;
