using Core.Results;
using MediatR;

namespace Service.Features.Addresses.Commands.SetDefaultAddress
{
    public sealed record SetDefaultAddressCommand(Guid Id) : IRequest<Result>;
}
