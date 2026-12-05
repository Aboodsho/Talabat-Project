using Core.Results;
using MediatR;
using Service.DTOs.Addresses;
using Service.Interfaces;

namespace Service.Features.Addresses.Queries.GetMyAddresses
{
    internal sealed class GetMyAddressesQueryHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        : IRequestHandler<GetMyAddressesQuery, Result<IReadOnlyList<UserAddressDto>>>
    {
        public async Task<Result<IReadOnlyList<UserAddressDto>>> Handle(GetMyAddressesQuery request, CancellationToken ct)
        {
            // The id comes from the token: a user can only list HIS addresses
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            var addresses = await uow.Addresses.GetByUserAsync(userId, ct);
            return Result<IReadOnlyList<UserAddressDto>>.Success(addresses.Select(a => a.ToDto()).ToList());
        }
    }
}
