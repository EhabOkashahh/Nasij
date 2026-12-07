using MediatR;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.CustomerHome.Dtos;

namespace NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;

public sealed record GetPublicDesignersQuery(
    string? Cursor,
    int? Limit,
    string? CategoryId) : IRequest<CursorPageResponse<DesignerCardDto>>;
