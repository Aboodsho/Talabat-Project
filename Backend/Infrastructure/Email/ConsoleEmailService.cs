using Microsoft.Extensions.Logging;
using Service.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Infrastructure.Email
{
    public sealed class ConsoleEmailService(
     ILogger<ConsoleEmailService> logger,
     IOptions<FrontendSettings> frontendOptions,
     IHostEnvironment environment) : IEmailService
    {
        public Task SendEmailConfirmationAsync(
            string toEmail, string fullName, Guid userId, string token,
            CancellationToken cancellationToken = default)
        {
            LogLink("Confirmation", toEmail, "confirm-email", userId, token);
            return Task.CompletedTask;
        }

        public Task SendPasswordResetAsync(
            string toEmail, string fullName, Guid userId, string token,
            CancellationToken cancellationToken = default)
        {
            LogLink("Password reset", toEmail, "reset-password", userId, token);
            return Task.CompletedTask;
        }

        public Task SendPasswordChangedAsync(
            string toEmail, string fullName,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Password changed alert sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        public Task SendOrderPlacedAsync(
            string toEmail, string fullName, Guid orderId, string status,
            string? trackingNumber, string? carrier,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Order placed notification sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        public Task SendOrderStatusAsync(
            string toEmail, string fullName, Guid orderId, string status,
            string? trackingNumber, string? carrier,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Order status notification sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        public Task SendAdminNewOrderAsync(
            string toEmail, string customerName, Guid orderId, Guid customerId, string status,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Admin new-order notification sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        private void LogLink(string type, string recipient, string path, Guid userId, string token)
        {
            if (environment.IsDevelopment())
            {
                var link = $"{frontendOptions.Value.BaseUrl.TrimEnd('/')}/{path}?userId={userId}&token={Uri.EscapeDataString(token)}";
                logger.LogInformation("[LOCAL TEST EMAIL] {EmailType} link for {Recipient}: {Link}", type, Mask(recipient), link);
                return;
            }

            logger.LogInformation("[FAKE EMAIL] {EmailType} email sent to {Recipient}", type, Mask(recipient));
        }

        private static string Mask(string email)
        {
            var at = email.IndexOf('@');
            return at <= 1 ? "***" : $"{email[0]}***{email[at..]}";
        }
    }

}
