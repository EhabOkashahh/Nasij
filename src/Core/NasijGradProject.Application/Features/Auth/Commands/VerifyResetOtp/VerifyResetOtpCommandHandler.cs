using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Auth.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.VerifyResetOtp;

public sealed class VerifyResetOtpCommandHandler(
    IUnitOfWork unitOfWork,
    IOtpService otpService) : IRequestHandler<VerifyResetOtpCommand, VerifyResetOtpResponse>
{
    public async Task<VerifyResetOtpResponse> Handle(VerifyResetOtpCommand request, CancellationToken cancellationToken)
    {
        // Consumes the password reset code on success (single use, as built).
        await otpService.VerifyAsync(
            request.Email,
            OtpPurpose.PasswordReset,
            request.Code.Trim(),
            cancellationToken);

        // A previous ticket that was never used would block issuing a new one.
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var tickets = unitOfWork.GetRepository<Guid, OneTimePassword>();

        var staleTickets = await tickets.GetAllAsync(
            new PasswordResetTicketsByEmailSpec(normalizedEmail),
            cancellationToken,
            changeTracker: true);

        var staleList = staleTickets.ToList();
        if (staleList.Count > 0)
        {
            tickets.DeleteRange(staleList);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var ticket = await otpService.IssueAsync(
            request.Email,
            OtpPurpose.PasswordResetTicket,
            cancellationToken)
            ?? throw new BadRequestException(ErrorCodes.ResetInvalid);

        return new VerifyResetOtpResponse(ticket.Code, ticket.ExpiresAtUtc);
    }
}
