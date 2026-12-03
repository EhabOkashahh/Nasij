using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Commands.ResetPassword;

public sealed record ResetPasswordCommand(
    string Email,
    string Ticket,
    string NewPassword,
    string ConfirmPassword) : IRequest<LoginResponse>;
