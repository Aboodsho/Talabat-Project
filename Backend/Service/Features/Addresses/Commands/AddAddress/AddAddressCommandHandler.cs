using Core.Results;
using Domain.Entities;
using Domain.Exceptions;
using MediatR;
using Service.Interfaces;

namespace Service.Features.Addresses.Commands.AddAddress
{
    internal sealed class AddAddressCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        : IRequestHandler<AddAddressCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(AddAddressCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            var count = await uow.Addresses.CountByUserAsync(userId, ct);
            if (count >= UserAddress.MaxPerUser)
                throw new DomainException("address.limit_reached", $"You can save at most {UserAddress.MaxPerUser} addresses.");

            // The first address is always the default (checkout needs one)
            var makeDefault = request.IsDefault || count == 0;
            if (makeDefault)
                await DefaultAddressHelper.ClearCurrentAsync(uow, userId, ct);

            var address = new UserAddress(
                userId, request.Label, request.Street, request.City,
                request.State, request.PostalCode, request.Country, makeDefault);

            await uow.Addresses.AddAsync(address, ct);
            await uow.SaveChangesAsync(ct);

            return Result<Guid>.Success(address.Id);
        }
    }
}
