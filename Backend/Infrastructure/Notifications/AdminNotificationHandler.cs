using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Service.Features.Orders.Events;
using Service.Interfaces;

namespace Infrastructure.Notifications;

internal sealed class AdminNotificationHandler(
    IConfiguration configuration,
    IUserLookupService users,
    IEmailService email,
    ILogger<AdminNotificationHandler> logger) : INotificationHandler<OrderPlacedEvent>
{
    public async Task Handle(OrderPlacedEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            var recipients = configuration.GetSection("Notifications:AdminEmails").Get<string[]>() ?? [];
            if (recipients.Length == 0)
                return;

            var customer = await users.GetNotificationProfileAsync(notification.CustomerId, cancellationToken);
            var customerName = customer?.FullName ?? "A customer";

            foreach (var recipient in recipients.Where(recipient => !string.IsNullOrWhiteSpace(recipient)))
            {
                try
                {
                    await email.SendAdminNewOrderAsync(
                        recipient, customerName, notification.OrderId, notification.CustomerId,
                        notification.Status, cancellationToken);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(
                        "Could not enqueue admin new-order email. OrderId: {OrderId}, ErrorType: {ErrorType}",
                        notification.OrderId, exception.GetType().Name);
                }
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Could not prepare admin new-order notifications. OrderId: {OrderId}, ErrorType: {ErrorType}",
                notification.OrderId, exception.GetType().Name);
        }
    }
}
