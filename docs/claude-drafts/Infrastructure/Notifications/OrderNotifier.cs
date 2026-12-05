using Core.Enums;
using Domain.Entities;
using Infrastructure.Background;
using Infrastructure.Email;
using Infrastructure.Identity;
using Infrastructure.Messaging;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Service.Interfaces;

namespace Infrastructure.Notifications
{
    /// Order status changed -> TWO independent background jobs (email, SMS/WhatsApp).
    /// Independent so a retry of one never re-sends the other.
    public sealed class OrderNotifier(IBackgroundJobQueue queue, ILogger<OrderNotifier> logger) : IOrderNotifier
    {
        public void NotifyStatusChanged(Order order)
        {
            // Copy the values NOW: the job runs later, after the request (and its DbContext) is gone.
            var snapshot = new OrderSnapshot(order.Id, order.CustomerId, order.Status.ToString(), order.TrackingNumber, order.Carrier);

            var ok1 = queue.TryEnqueue($"order-email:{snapshot.OrderId}", (sp, ct) => SendEmailAsync(sp, snapshot, ct));
            var ok2 = queue.TryEnqueue($"order-message:{snapshot.OrderId}", (sp, ct) => SendMessageAsync(sp, snapshot, ct));

            if (!ok1 || !ok2)
                logger.LogWarning("Background queue is full: notification for order {OrderId} was dropped", snapshot.OrderId);
        }

        private sealed record OrderSnapshot(Guid OrderId, Guid CustomerId, string Status, string? TrackingNumber, string? Carrier);

        private static async Task SendEmailAsync(IServiceProvider sp, OrderSnapshot o, CancellationToken ct)
        {
            var user = await sp.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(o.CustomerId.ToString());
            if (user?.Email is null) return;

            // The REAL sender: we are already inside the worker, queueing again would loop
            var email = sp.GetRequiredKeyedService<IEmailService>(EmailKeys.Inner);
            await email.SendOrderStatusAsync(user.Email, user.FullName, o.OrderId, o.Status, o.TrackingNumber, o.Carrier, ct);
        }

        private static async Task SendMessageAsync(IServiceProvider sp, OrderSnapshot o, CancellationToken ct)
        {
            var user = await sp.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(o.CustomerId.ToString());
            if (user is null || user.NotificationChannel == NotificationChannel.None || string.IsNullOrWhiteSpace(user.PhoneNumber))
                return;   // he did not opt in

            var frontend = sp.GetRequiredService<IOptions<FrontendSettings>>().Value.BaseUrl.TrimEnd('/');
            var shortId = o.OrderId.ToString("N")[..8];

            var text = $"E-Shop: {EmailTemplates.OrderStatusSentence(shortId, o.Status)}";
            if (!string.IsNullOrWhiteSpace(o.Carrier)) text += $" Carrier: {o.Carrier}.";
            if (!string.IsNullOrWhiteSpace(o.TrackingNumber)) text += $" Tracking: {o.TrackingNumber}.";
            text += $" {frontend}/orders/{o.OrderId}";

            await sp.GetRequiredService<IMessageSender>().SendAsync(user.PhoneNumber, user.NotificationChannel, text, ct);
        }
    }
}
