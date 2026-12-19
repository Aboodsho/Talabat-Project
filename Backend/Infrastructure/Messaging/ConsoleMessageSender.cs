using Core.Enums;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Messaging;

public sealed class ConsoleMessageSender(ILogger<ConsoleMessageSender> logger) : IMessageSender
{
    public Task SendAsync(
        string toPhoneE164,
        NotificationChannel channel,
        string body,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(toPhoneE164, channel);
        logger.LogInformation("{Channel} message sent to {Recipient}", channel, PhoneNumber.Mask(toPhoneE164));
        return Task.CompletedTask;
    }

    internal static void ValidateRequest(string phone, NotificationChannel channel)
    {
        if (channel is not (NotificationChannel.Sms or NotificationChannel.WhatsApp))
            throw new ArgumentOutOfRangeException(nameof(channel), "Only SMS and WhatsApp messages can be sent.");
        if (!PhoneNumber.IsE164(phone))
            throw new ArgumentException("Phone number must use E.164 format.", nameof(phone));
    }
}
