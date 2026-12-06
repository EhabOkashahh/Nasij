using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevisions;

public sealed class GetDesignRevisionsQueryValidator : AbstractValidator<GetDesignRevisionsQuery>
{
    public GetDesignRevisionsQueryValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
    }
}
