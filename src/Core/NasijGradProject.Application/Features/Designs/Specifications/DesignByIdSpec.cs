using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designs.Specifications;

/// <summary>Ownership filter for a single design (no related-data loading).</summary>
public class DesignOwnershipSpec : Specifications<Guid, Design>
{
    public DesignOwnershipSpec(Guid designId, Guid designerId)
        : base(x => x.Id == designId && x.DesignerId == designerId)
    {
    }
}

/// <summary>A design owned by a designer, with every revision loaded.</summary>
public sealed class DesignByIdSpec : DesignOwnershipSpec
{
    public DesignByIdSpec(Guid designId, Guid designerId)
        : base(designId, designerId)
    {
        AddInclude(query => query.Include(x => x.Revisions));
    }
}
