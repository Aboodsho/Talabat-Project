using Infrastructure.Background;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Email
{
    public static class EmailKeys
    {
        /// DI key of the REAL sender (Smtp or Console). The queued wrapper below is what the app injects.
        public const string Inner = "email-inner";
    }

    /// What handlers inject as IEmailService. It does not send anything: it only queues the work and returns,
    /// so the HTTP response time no longer depends on SMTP (closes the timing leak on forgot-password / resend).
    public sealed class QueuedEmailService(IBackgroundJobQueue queue, ILogger<QueuedEmailService> logger) : IEmailService
    {
        public Task SendEmailConfirmationAsync(string toEmail, string fullName, Guid userId, string token, CancellationToken cancellationToken = default)
            => Enqueue("email-confirmation", sender => sender.SendEmailConfirmationAsync(toEmail, fullName, userId, token));

        public Task SendPasswordResetAsync(string toEmail, string fullName, Guid userId, string token, CancellationToken cancellationToken = default)
            => Enqueue("password-reset", sender => sender.SendPasswordResetAsync(toEmail, fullName, userId, token));

        public Task SendPasswordChangedAsync(string toEmail, string fullName, CancellationToken cancellationToken = default)
            => Enqueue("password-changed", sender => sender.SendPasswordChangedAsync(toEmail, fullName));

        public Task SendOrderStatusAsync(string toEmail, string fullName, Guid orderId, string status, string? trackingNumber, string? carrier, CancellationToken cancellationToken = default)
            => Enqueue("order-status-email", sender => sender.SendOrderStatusAsync(toEmail, fullName, orderId, status, trackingNumber, carrier));

        private Task Enqueue(string name, Func<IEmailService, Task> send)
        {
            // The job runs LATER on a worker thread: use the job's own scope, not the request's.
            var queued = queue.TryEnqueue(name, (sp, _) => send(sp.GetRequiredKeyedService<IEmailService>(EmailKeys.Inner)));

            if (!queued)
                logger.LogWarning("Email queue is full: '{Job}' was dropped", name);

            return Task.CompletedTask;
        }
    }
}
