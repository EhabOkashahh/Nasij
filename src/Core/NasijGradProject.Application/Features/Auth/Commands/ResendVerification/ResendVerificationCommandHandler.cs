using MediatR;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Auth.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.ResendVerification;

public sealed class ResendVerificationCommandHandler(
    IUnitOfWork unitOfWork,
    IOtpService otpService,
    IEmailSender emailSender,
    OtpOptions otpOptions,
    ILogger<ResendVerificationCommandHandler> logger) : IRequestHandler<ResendVerificationCommand, AuthMessageResponse>
{
    public async Task<AuthMessageResponse> Handle(ResendVerificationCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await unitOfWork.GetRepository<Guid, UserAccount>()
            .GetFirstOrDefaultAsync(new UserByNormalizedEmailSpec(normalizedEmail), cancellationToken);

        if (user is null || user.AccountStatus == AccountStatus.Active)
            return Accepted();

        var issued = await otpService.IssueAsync(user.Email, OtpPurpose.EmailVerification, cancellationToken);
        if (issued is not null)
            await SendAsync(user.Email, issued.Code, cancellationToken);

        return Accepted();
    }

    private async Task SendAsync(string email, string code, CancellationToken cancellationToken)
    {
        var (subject, body) = EmailTemplates.Verification(code, otpOptions.TtlMinutes);
        try
        {
            await emailSender.SendAsync(email, subject, body, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send verification email to user with email {Email}", email);
        }
    }

    private static AuthMessageResponse Accepted() =>
        new(ErrorMessages.Get(ErrorCodes.OtpRequestAccepted, "en"));
}
