using Core.Results;
using MediatR;

namespace Service.Features.Addresses.Commands.UpdateAddress
{
    /// Id comes from the route (the controller overwrites whatever the body says).
    /// IsDefault = true makes this address the default.
    /// IsDefault = false on the CURRENT default is ignored: to change the default, set another address as default.
    public sealed record UpdateAddressCommand(
        Guid Id,
        string Label,
        string Street,
        string City,
        string? State,
        string? PostalCode,
        string Country,
        bool IsDefault = false) : IRequest<Result>;
}
