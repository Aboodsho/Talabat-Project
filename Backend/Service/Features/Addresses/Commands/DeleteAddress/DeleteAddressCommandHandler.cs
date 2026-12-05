using Core.Results;
using MediatR;
using Service.Interfaces;

namespace Service.Features.Addresses.Commands.DeleteAddress
{
    internal sealed class DeleteAddressCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        : IRequestHandler<DeleteAddressCommand, Result>
    {
        public async Task<Result> Handle(DeleteAddressCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            var address = await uow.Addresses.GetByIdForUserAsync(request.Id, userId, ct);
            if (address is null)
                return Result.Failure("Address not found.");

            var wasDefault = address.IsDefault;

            // Hard delete is fine: orders keep their own COPY of the address (OrderShippingAddress)
            uow.Addresses.Remove(address);
            await uow.SaveChangesAsync(ct);

            // The user must always have a default if he still has addresses: promote the newest one
            if (wasDefault)
            {
                var next = await uow.Addresses.GetLatestAsync(userId, ct);
                if (next is not null)
                {
                    next.MarkAsDefault();
                    await uow.SaveChangesAsync(ct);
                }
            }

            return Result.Success();
        }
    }
}
