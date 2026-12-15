using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.CustomerHome.Dtos;
using NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/customers/me/home")]
[Authorize(Policy = "CustomerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CustomerHomeController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CustomerHomeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            throw new UnAuthorizedException(ErrorCodes.Unauthorized);

        var response = await sender.Send(new GetCustomerHomeQuery(userId), ct);
        return Ok(response);
    }
}
