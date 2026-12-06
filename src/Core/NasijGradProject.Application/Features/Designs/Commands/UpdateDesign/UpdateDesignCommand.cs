using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Designs.Commands.UpdateDesign;

public sealed record UpdateDesignCommand(
    Guid DesignerId,
    Guid DesignId,
    string? Title,
    string? Description,
    DesignStatus? Status) : IRequest<DesignResponse>;
