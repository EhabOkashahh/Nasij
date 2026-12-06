using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateTechPack;

public sealed record GenerateDesignTechPackCommand(
    Guid DesignerId,
    Guid DesignId,
    Guid RevisionId,
    string? EditorialFlatUrl) : IRequest<TechPackResponse>;
