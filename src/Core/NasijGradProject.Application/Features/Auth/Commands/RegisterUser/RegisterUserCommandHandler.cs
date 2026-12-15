using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Auth.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.RegisterUser;

/// <remarks>
/// Deliberately keeps <see cref="IApplicationDbContext"/> in addition to the unit of work:
/// ASP.NET Identity's <c>Roles</c> and <c>UserRoles</c> sets are <c>IdentityRole&lt;Guid&gt;</c>
/// / <c>IdentityUserRole&lt;Guid&gt;</c>, not <c>BaseEntity</c>, so the generic repository
/// cannot serve them. Everything that touches <see cref="UserAccount"/> goes through the unit of work.
/// </remarks>
public sealed class RegisterUserCommandHandler(
    IUnitOfWork unitOfWork,
    IApplicationDbContext db,
    IApplicationReadDbContext readDb,
    IPasswordHasher<UserAccount> passwordHasher,
    IOtpService otpService,
    IEmailSender emailSender,
    OtpOptions otpOptions,
    ILogger<RegisterUserCommandHandler> logger) : IRequestHandler<RegisterUserCommand, RegisterUserResponse>
{
    public async Task<RegisterUserResponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();

        var users = unitOfWork.GetRepository<Guid, UserAccount>();

        if (await users.ExistsAsync(new UserByNormalizedEmailSpec(normalizedEmail), cancellationToken))
            throw new ConflictException(ErrorCodes.EmailTaken);

        var phoneNumber = request.PhoneNumber?.Trim();
        if (!string.IsNullOrWhiteSpace(phoneNumber) &&
            await users.ExistsAsync(new UserByPhoneNumberSpec(phoneNumber), cancellationToken))
            throw new ConflictException(ErrorCodes.PhoneTaken);

        var roleName = request.Role.ToString();
        var identityRole = await db.Roles
            .FirstOrDefaultAsync(x => x.NormalizedName == roleName.ToUpperInvariant(), cancellationToken)
            ?? throw new BadRequestException(ErrorCodes.RoleNotSeeded);

        var user = CreateUser(request, email, normalizedEmail);
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await users.AddAsync(user, cancellationToken);
        db.UserRoles.Add(new IdentityUserRole<Guid>
        {
            UserId = user.Id,
            RoleId = identityRole.Id
        });

        // Journey discovery: a new designer starts available for every seeded garment.
        if (user is Designer designer)
        {
            foreach (var garment in JourneyCatalog.Garments)
            {
                db.DesignerAvailabilities.Add(new DesignerAvailability
                {
                    DesignerId = designer.Id,
                    Garment = garment,
                    IsAvailable = true
                });
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await UserSummarySync.UpsertAsync(readDb, user, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Registered user {UserId} but failed to sync the read model", user.Id);
        }

        var issued = await otpService.IssueAsync(user.Email, OtpPurpose.EmailVerification, cancellationToken);
        if (issued is not null)
            await SendVerificationEmailAsync(user.Email, issued.Code, cancellationToken);

        return new RegisterUserResponse(user.Id, user.Name, user.Email, user.Role, user.AccountStatus);
    }

    private async Task SendVerificationEmailAsync(string email, string code, CancellationToken cancellationToken)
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

    private static UserAccount CreateUser(RegisterUserCommand request, string email, string normalizedEmail)
    {
        switch (request.Role)
        {
            case Role.Customer:
                return new Customer
                {
                    Name = request.Name.Trim(),
                    Email = email,
                    NormalizedEmail = normalizedEmail,
                    PhoneNumber = request.PhoneNumber?.Trim(),
                    AccountStatus = AccountStatus.PendingVerification,
                    Role = Role.Customer,
                    CustomerType = request.CustomerType ?? throw new BadRequestException(ErrorCodes.BadRequest),
                    Preferences = request.Preferences?.Trim()
                };

            case Role.Designer:
                return new Designer
                {
                    Name = request.Name.Trim(),
                    Email = email,
                    NormalizedEmail = normalizedEmail,
                    PhoneNumber = request.PhoneNumber?.Trim(),
                    AccountStatus = AccountStatus.PendingVerification,
                    Role = Role.Designer,
                    Specialization = request.Specialization?.Trim()
                        ?? throw new BadRequestException(ErrorCodes.BadRequest),
                    Bio = request.Bio?.Trim(),
                    ExperienceYears = request.ExperienceYears ?? 0
                };

            case Role.Factory:
                return new Factory
                {
                    Name = request.Name.Trim(),
                    Email = email,
                    NormalizedEmail = normalizedEmail,
                    PhoneNumber = request.PhoneNumber?.Trim(),
                    AccountStatus = AccountStatus.PendingVerification,
                    Role = Role.Factory,
                    FactoryName = request.FactoryName?.Trim()
                        ?? throw new BadRequestException(ErrorCodes.BadRequest),
                    Country = request.Country?.Trim()
                        ?? throw new BadRequestException(ErrorCodes.BadRequest),
                    City = request.City?.Trim()
                        ?? throw new BadRequestException(ErrorCodes.BadRequest),
                    Address = request.Address?.Trim(),
                    ProductionCapacityPerMonth = request.ProductionCapacityPerMonth ?? 0
                };

            default:
                throw new BadRequestException(ErrorCodes.BadRequest);
        }
    }
}
