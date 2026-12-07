using System.Text.Json.Serialization;
using MediatR;
using NasijGradProject.Application.Features.CustomerHome.Dtos;

namespace NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;

public sealed record GetCustomerHomeQuery([property: JsonIgnore] Guid CustomerId) : IRequest<CustomerHomeResponse>;
