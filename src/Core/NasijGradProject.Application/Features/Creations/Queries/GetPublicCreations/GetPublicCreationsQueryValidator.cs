using FluentValidation;
using NasijGradProject.Application.Common.Pagination;

namespace NasijGradProject.Application.Features.Creations.Queries.GetPublicCreations;

public sealed class GetPublicCreationsQueryValidator : AbstractValidator<GetPublicCreationsQuery>
{
    public GetPublicCreationsQueryValidator()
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
        CursorToken.TryDecode<CreationCursor>(cursor, out var payload)
        && payload is not null
        && payload.Id != Guid.Empty
        && payload.CreatedAtUtc != default;
}



