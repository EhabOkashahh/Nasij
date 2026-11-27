using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Commands.ResendVerification;

public sealed record ResendVerificationCommand(string Email) : IRequest<AuthMessageResponse>;
