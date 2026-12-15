using FluentValidation;
using NasijGradProject.Application.Common.Pagination;

namespace NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;

public sealed class GetPublicDesignersQueryValidator : AbstractValidator<GetPublicDesignersQuery>
{
    public GetPublicDesignersQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(CursorPagination.MinLimit, CursorPagination.MaxLimit)
            .When(x => x.Limit.HasValue)
            .WithMessage("Limit must be between 1 and 50.");

        RuleFor(x => x.CategoryId)
            .Must(_ => false)
            .When(x => !string.IsNullOrWhiteSpace(x.CategoryId))
            .WithMessage("Category filtering is not supported.");

        RuleFor(x => x.Cursor)
            .Must(BeValidCursor)
            .When(x => !string.IsNullOrWhiteSpace(x.Cursor))
            .WithMessage("The cursor is invalid.");
    }

    private static bool BeValidCursor(string? cursor) =>
        CursorToken.TryDecode<DesignerCursor>(cursor, out var payload)
        && payload is not null
        && payload.Id != Guid.Empty
        && !string.IsNullOrWhiteSpace(payload.Name);
}



