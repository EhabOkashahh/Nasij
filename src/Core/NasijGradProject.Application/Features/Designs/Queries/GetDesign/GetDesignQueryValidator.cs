using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesign;

public sealed class GetDesignQueryValidator : AbstractValidator<GetDesignQuery>
{
    public GetDesignQueryValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
    }
}
