using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designs.Specifications;

/// <summary>Fabric estimates generated for any revision of one design, newest first.</summary>
public sealed class FabricEstimatesByDesignSpec : Specifications<Guid, FabricEstimate>
{
    public FabricEstimatesByDesignSpec(Guid designId)
        : base(x => x.DesignRevision.DesignId == designId)
    {
        AddInclude(query => query.Include(x => x.DesignRevision));
        OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id);
    }
}
