using Core.Results;
using MediatR;

namespace Service.Features.Addresses.Commands.AddAddress
{
    public sealed record AddAddressCommand(
        string Label,
        string Street,
        string City,
        string? State,
        string? PostalCode,
        string Country,
        bool IsDefault = false) : IRequest<Result<Guid>>;
}
