using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.EstimateFabric;

public sealed record EstimateFabricCommand(GarmentSpec Spec) : IRequest<JsonObject>;
