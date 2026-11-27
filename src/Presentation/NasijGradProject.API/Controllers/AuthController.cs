using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Auth.Commands.LoginUser;
using NasijGradProject.Application.Features.Auth.Commands.RegisterUser;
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
