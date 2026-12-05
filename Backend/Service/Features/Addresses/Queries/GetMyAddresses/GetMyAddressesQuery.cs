using Core.Results;
using MediatR;
using Service.DTOs.Addresses;

namespace Service.Features.Addresses.Queries.GetMyAddresses
{
    public sealed record GetMyAddressesQuery : IRequest<Result<IReadOnlyList<UserAddressDto>>>;
}
