using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignFabricEstimates;

public sealed class GetDesignFabricEstimatesQueryValidator : AbstractValidator<GetDesignFabricEstimatesQuery>
{
    public GetDesignFabricEstimatesQueryValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
    }
}
