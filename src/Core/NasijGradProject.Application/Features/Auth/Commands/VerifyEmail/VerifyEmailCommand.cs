using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Commands.VerifyEmail;

public sealed record VerifyEmailCommand(string Email, string Code) : IRequest<LoginResponse>;
