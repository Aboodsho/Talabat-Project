using MediatR;
using Microsoft.Extensions.Logging;
using Service.Features.Orders.Events;
using Service.Interfaces;

namespace Infrastructure.Notifications;

internal sealed class CustomerEmailHandler(
    IUserLookupService users,
    IEmailService email,
    ILogger<CustomerEmailHandler> logger) :
    INotificationHandler<OrderPlacedEvent>,
    INotificationHandler<OrderStatusChangedEvent>
{
    public Task Handle(OrderPlacedEvent notification, CancellationToken cancellationToken)
        => QueueEmailAsync(notification.CustomerId, notification.OrderId, notification.Status,
            notification.TrackingNumber, notification.Carrier, isPlaced: true, ct: cancellationToken);

    public Task Handle(OrderStatusChangedEvent notification, CancellationToken cancellationToken)
        => QueueEmailAsync(notification.CustomerId, notification.OrderId, notification.Status,
            notification.TrackingNumber, notification.Carrier, isPlaced: false, ct: cancellationToken);

    private async Task QueueEmailAsync(
        Guid customerId, Guid orderId, string status,
        string? trackingNumber, string? carrier, bool isPlaced, CancellationToken ct)
    {
        try
        {
            var customer = await users.GetNotificationProfileAsync(customerId, ct);
            if (string.IsNullOrWhiteSpace(customer?.Email))
                return;

            if (isPlaced)
                await email.SendOrderPlacedAsync(customer.Email, customer.FullName, orderId, status, trackingNumber, carrier, ct);
            else
                await email.SendOrderStatusAsync(customer.Email, customer.FullName, orderId, status, trackingNumber, carrier, ct);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Could not enqueue customer order email. OrderId: {OrderId}, CustomerId: {CustomerId}, ErrorType: {ErrorType}",
                orderId, customerId, exception.GetType().Name);
        }
    }
}
