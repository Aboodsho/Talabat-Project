using Core.Enums;
using Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.Logging;
using Service.Features.Orders.Events;
using Service.Interfaces;

namespace Infrastructure.Notifications;

internal sealed class CustomerMessageHandler(
    IUserLookupService users,
    IMessageSender messages,
    ILogger<CustomerMessageHandler> logger) :
    INotificationHandler<OrderPlacedEvent>,
    INotificationHandler<OrderStatusChangedEvent>
{
    public Task Handle(OrderPlacedEvent notification, CancellationToken cancellationToken)
        => QueueMessageAsync(notification.CustomerId, notification.OrderId, notification.Status,
            notification.TrackingNumber, notification.Carrier, cancellationToken);

    public Task Handle(OrderStatusChangedEvent notification, CancellationToken cancellationToken)
        => QueueMessageAsync(notification.CustomerId, notification.OrderId, notification.Status,
            notification.TrackingNumber, notification.Carrier, cancellationToken);

    private async Task QueueMessageAsync(
        Guid customerId, Guid orderId, string status,
        string? trackingNumber, string? carrier, CancellationToken ct)
    {
        try
        {
            var customer = await users.GetNotificationProfileAsync(customerId, ct);
            if (customer is null || customer.NotificationChannel == NotificationChannel.None ||
                string.IsNullOrWhiteSpace(customer.PhoneNumber))
                return;

            if (customer.NotificationChannel is not (NotificationChannel.Sms or NotificationChannel.WhatsApp))
                return;

            var body = $"Order {orderId} is {status}. Carrier: {carrier ?? "not provided"}. Tracking: {trackingNumber ?? "not provided"}.";
            await messages.SendAsync(customer.PhoneNumber, customer.NotificationChannel, body, ct);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Could not enqueue customer order message. OrderId: {OrderId}, CustomerId: {CustomerId}, ErrorType: {ErrorType}",
                orderId, customerId, exception.GetType().Name);
        }
    }
}
