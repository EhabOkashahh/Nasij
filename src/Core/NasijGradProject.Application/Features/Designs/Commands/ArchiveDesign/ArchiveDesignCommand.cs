using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Commands.ArchiveDesign;

public sealed record ArchiveDesignCommand(Guid DesignerId, Guid DesignId) : IRequest<DesignResponse>;
