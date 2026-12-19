using System.Net.Http.Headers;
using System.Text;
using Core.Enums;
using Microsoft.Extensions.Options;

namespace Infrastructure.Messaging;

public sealed class TwilioMessageSender(HttpClient http, IOptions<TwilioSettings> options) : IMessageSender
{
    public async Task SendAsync(
        string toPhoneE164,
        NotificationChannel channel,
        string body,
        CancellationToken cancellationToken = default)
    {
        ConsoleMessageSender.ValidateRequest(toPhoneE164, channel);
        var settings = options.Value;

        var (from, to) = channel switch
        {
            NotificationChannel.Sms => (settings.SmsFrom, toPhoneE164),
            NotificationChannel.WhatsApp when !string.IsNullOrWhiteSpace(settings.WhatsAppFrom)
                => ($"whatsapp:{settings.WhatsAppFrom}", $"whatsapp:{toPhoneE164}"),
            NotificationChannel.WhatsApp
                => throw new InvalidOperationException("Messaging:Twilio:WhatsAppFrom is required for WhatsApp delivery."),
            _ => throw new ArgumentOutOfRangeException(nameof(channel), "Only SMS and WhatsApp messages can be sent.")
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"2010-04-01/Accounts/{settings.AccountSid}/Messages.json")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = to,
                ["From"] = from,
                ["Body"] = body
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{settings.AccountSid}:{settings.AuthToken}")));

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Twilio returned status code {(int)response.StatusCode}.");
    }
}
