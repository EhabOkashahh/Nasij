using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Auth.Commands.ForgotPassword;
using NasijGradProject.Application.Features.Auth.Commands.LoginUser;
using NasijGradProject.Application.Features.Auth.Commands.RegisterUser;
using NasijGradProject.Application.Features.Auth.Commands.ResetPassword;
using NasijGradProject.Application.Features.Auth.Commands.ResendVerification;
using NasijGradProject.Application.Features.Auth.Commands.VerifyEmail;
using NasijGradProject.Application.Features.Auth.Commands.VerifyResetOtp;
using NasijGradProject.Application.Features.Auth.Queries.CheckEmail;
using NasijGradProject.Application.Features.Auth.Queries.GetCurrentUser;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterUserRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new RegisterUserCommand(
            request.Name,
            request.Email,
            request.PhoneNumber,
            request.Password,
            request.ConfirmPassword,
            request.Role,
            request.CustomerType,
            request.Preferences,
            request.Specialization,
            request.Bio,
            request.ExperienceYears,
            request.FactoryName,
            request.Country,
            request.City,
            request.Address,
            request.ProductionCapacityPerMonth), ct);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new LoginUserCommand(request.Email, request.Password), ct);
        return Ok(response);
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new VerifyEmailCommand(request.Email, request.Code), ct);
        return Ok(response);
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthMessageResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new ResendVerificationCommand(request.Email), ct);
        return Accepted(response);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthMessageResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new ForgotPasswordCommand(request.Email), ct);
        return Accepted(response);
    }

    [HttpPost("verify-reset-otp")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VerifyResetOtpResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyResetOtp([FromBody] VerifyResetOtpRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new VerifyResetOtpCommand(
            request.Email,
            request.Code), ct);
        return Ok(response);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var response = await sender.Send(new ResetPasswordCommand(
            request.Email,
            request.Ticket,
            request.NewPassword,
            request.ConfirmPassword), ct);
        return Ok(response);
    }

    [HttpGet("check-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CheckEmailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CheckEmail([FromQuery] string? email, CancellationToken ct)
    {
        var response = await sender.Send(new CheckEmailQuery(email), ct);
        return Ok(response);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            throw new UnAuthorizedException(ErrorCodes.Unauthorized);

        var response = await sender.Send(new GetCurrentUserQuery(userId), ct);
        return Ok(response);
    }
}
