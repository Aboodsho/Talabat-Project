using Infrastructure.Background;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Email;

internal sealed class QueuedEmailService(
    BackgroundJobQueue queue,
    ILogger<QueuedEmailService> logger) : IEmailService
{
    public Task SendEmailConfirmationAsync(
        string toEmail, string fullName, Guid userId, string token,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailBackgroundJob(EmailJobKind.Confirmation, toEmail, fullName, userId, token), cancellationToken);

    public Task SendPasswordResetAsync(
        string toEmail, string fullName, Guid userId, string token,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailBackgroundJob(EmailJobKind.PasswordReset, toEmail, fullName, userId, token), cancellationToken);

    public Task SendPasswordChangedAsync(
        string toEmail, string fullName,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailBackgroundJob(EmailJobKind.PasswordChanged, toEmail, fullName), cancellationToken);

    public Task SendOrderPlacedAsync(
        string toEmail, string fullName, Guid orderId, string status,
        string? trackingNumber, string? carrier,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailBackgroundJob(
            EmailJobKind.OrderPlaced, toEmail, fullName, OrderId: orderId,
            Status: status, TrackingNumber: trackingNumber, Carrier: carrier), cancellationToken);

    public Task SendOrderStatusAsync(
        string toEmail, string fullName, Guid orderId, string status,
        string? trackingNumber, string? carrier,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailBackgroundJob(
            EmailJobKind.OrderStatus, toEmail, fullName, OrderId: orderId,
            Status: status, TrackingNumber: trackingNumber, Carrier: carrier), cancellationToken);

    public Task SendAdminNewOrderAsync(
        string toEmail, string customerName, Guid orderId, Guid customerId, string status,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailBackgroundJob(
            EmailJobKind.AdminNewOrder, toEmail, customerName, OrderId: orderId,
            CustomerId: customerId, Status: status), cancellationToken);

    private async Task EnqueueAsync(EmailBackgroundJob job, CancellationToken cancellationToken)
    {
        await queue.EnqueueAsync(job, cancellationToken);
        logger.LogInformation("Email job queued. Type: {JobType}", job.Kind);
    }
}
