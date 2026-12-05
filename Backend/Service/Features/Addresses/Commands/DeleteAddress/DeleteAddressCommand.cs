using Core.Results;
using MediatR;

namespace Service.Features.Addresses.Commands.DeleteAddress
{
    public sealed record DeleteAddressCommand(Guid Id) : IRequest<Result>;
}
