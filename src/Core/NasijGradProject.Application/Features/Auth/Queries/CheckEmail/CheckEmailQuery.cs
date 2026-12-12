using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Queries.CheckEmail;

public sealed record CheckEmailQuery(string? Email) : IRequest<CheckEmailResponse>;
