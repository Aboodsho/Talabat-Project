using Core.Enums;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Messaging
{
    /// Development sender: prints the message instead of sending it. No account needed.
    public sealed class ConsoleMessageSender(ILogger<ConsoleMessageSender> logger) : IMessageSender
    {
        public Task SendAsync(string toPhoneE164, NotificationChannel channel, string body, CancellationToken cancellationToken = default)
        {
            logger.LogInformation("[{Channel}:CONSOLE] to {Phone}: {Body}", channel, PhoneMask.Mask(toPhoneE164), body);
            return Task.CompletedTask;
        }
    }
}
