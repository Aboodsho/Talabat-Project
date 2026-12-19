using Core.Results;
using MediatR;
using Service.Features.Orders.Events;
using Service.Interfaces;

namespace Service.Features.Orders.Commands.Admin.UpdateOrderStatus
{
    public sealed class UpdateOrderStatusCommandHandler(IUnitOfWork uow, IPublisher publisher) : IRequestHandler<UpdateOrderStatusCommand, Result>
    {
        public async Task<Result> Handle(UpdateOrderStatusCommand request, CancellationToken ct)
        {
            var order = await uow.Orders.GetByIdWithDetailsAsync(request.OrderId, ct);
            if (order is null)
                return Result.Failure("Order not found.");

            switch (request.Action)
            {
                case OrderAction.Confirm: order.Confirm(); break;
                case OrderAction.Ship: order.Ship(request.TrackingNumber, request.Carrier); break;
                case OrderAction.Deliver: order.Deliver(); break;
            }

            await uow.SaveChangesAsync(ct);
            await publisher.Publish(new OrderStatusChangedEvent(
                order.Id, order.CustomerId, order.Status.ToString(), order.TrackingNumber, order.Carrier), ct);
            return Result.Success();
        }
    }
}
