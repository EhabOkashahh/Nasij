using MediatR;
using NasijGradProject.Application.Common.Models;

namespace NasijGradProject.Application.Features.Auth.Commands.VerifyResetOtp;

public sealed record VerifyResetOtpCommand(
    string Email,
    string Code) : IRequest<VerifyResetOtpResponse>;
