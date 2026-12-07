using MediatR;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.CustomerHome.Dtos;

namespace NasijGradProject.Application.Features.Creations.Queries.GetPublicCreations;

public sealed record GetPublicCreationsQuery(
    string? Cursor,
    int? Limit,
    string? CategoryId) : IRequest<CursorPageResponse<CreationCardDto>>;
