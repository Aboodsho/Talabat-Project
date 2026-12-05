using Core.Results;
using MediatR;
using Service.Interfaces;

namespace Service.Features.Addresses.Commands.UpdateAddress
{
    internal sealed class UpdateAddressCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        : IRequestHandler<UpdateAddressCommand, Result>
    {
        public async Task<Result> Handle(UpdateAddressCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            // Filtered by owner: someone else's id is simply "not found" (we do not reveal it exists)
            var address = await uow.Addresses.GetByIdForUserAsync(request.Id, userId, ct);
            if (address is null)
                return Result.Failure("Address not found.");

            address.Update(request.Label, request.Street, request.City, request.State, request.PostalCode, request.Country);

            if (request.IsDefault && !address.IsDefault)
            {
                await DefaultAddressHelper.ClearCurrentAsync(uow, userId, ct);
                address.MarkAsDefault();
            }

            await uow.SaveChangesAsync(ct);
            return Result.Success();
        }
    }
}
