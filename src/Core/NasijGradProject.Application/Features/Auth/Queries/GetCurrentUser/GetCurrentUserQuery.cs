using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery(Guid UserId) : IRequest<CurrentUserResponse>;
