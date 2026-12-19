using Core.Enums;
using Infrastructure.Background;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Messaging;

internal sealed class QueuedMessageSender(
    BackgroundJobQueue queue,
    ILogger<QueuedMessageSender> logger) : IMessageSender
{
    public async Task SendAsync(
        string toPhoneE164,
        NotificationChannel channel,
        string body,
        CancellationToken cancellationToken = default)
    {
        ConsoleMessageSender.ValidateRequest(toPhoneE164, channel);
        await queue.EnqueueAsync(new MessageBackgroundJob(toPhoneE164, channel, body), cancellationToken);
        logger.LogInformation("Customer message job queued. Channel: {Channel}", channel);
    }
}
