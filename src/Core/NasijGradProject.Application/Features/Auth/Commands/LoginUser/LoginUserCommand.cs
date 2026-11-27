using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Commands.LoginUser;

public sealed record LoginUserCommand(string Email, string Password) : IRequest<LoginResponse>;
