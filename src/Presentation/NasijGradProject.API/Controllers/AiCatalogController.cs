using System.Text.Json.Nodes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Ai.Queries.GetFabricPresets;
using NasijGradProject.Application.Features.Ai.Queries.GetSizeChart;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/ai")]
[Authorize(Policy = "DesignerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AiCatalogController(ISender sender) : ControllerBase
{
    [HttpGet("size-chart")]
    [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GetSizeChart(CancellationToken ct) =>
        Ok(await sender.Send(new GetSizeChartQuery(), ct));

    [HttpGet("fabric-presets")]
    [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GetFabricPresets(CancellationToken ct) =>
        Ok(await sender.Send(new GetFabricPresetsQuery(), ct));
}
