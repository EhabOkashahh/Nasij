using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Commands.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email) : IRequest<AuthMessageResponse>;
