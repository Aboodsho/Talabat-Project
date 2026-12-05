using Core.Results;
using MediatR;
using Service.Interfaces;

namespace Service.Features.Addresses.Commands.SetDefaultAddress
{
    internal sealed class SetDefaultAddressCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        : IRequestHandler<SetDefaultAddressCommand, Result>
    {
        public async Task<Result> Handle(SetDefaultAddressCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            var address = await uow.Addresses.GetByIdForUserAsync(request.Id, userId, ct);
            if (address is null)
                return Result.Failure("Address not found.");

            if (address.IsDefault)
                return Result.Success();   // nothing to do

            await DefaultAddressHelper.ClearCurrentAsync(uow, userId, ct);
            address.MarkAsDefault();
            await uow.SaveChangesAsync(ct);

            return Result.Success();
        }
    }
}
