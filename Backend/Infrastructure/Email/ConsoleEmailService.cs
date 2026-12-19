using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Email
{
    public sealed class ConsoleEmailService(
     ILogger<ConsoleEmailService> logger) : IEmailService
    {
        public Task SendEmailConfirmationAsync(
            string toEmail, string fullName, Guid userId, string token,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Confirmation email sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        public Task SendPasswordResetAsync(
            string toEmail, string fullName, Guid userId, string token,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Password reset email sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        public Task SendPasswordChangedAsync(
            string toEmail, string fullName,
            CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[FAKE EMAIL] Password changed alert sent to {Recipient}", Mask(toEmail));
            return Task.CompletedTask;
        }

        private static string Mask(string email)
        {
            var at = email.IndexOf('@');
            return at <= 1 ? "***" : $"{email[0]}***{email[at..]}";
        }
    }

}
