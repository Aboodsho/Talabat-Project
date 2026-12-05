using System.Net.Http.Headers;
using System.Text;
using Core.Enums;
using Microsoft.Extensions.Options;

namespace Infrastructure.Messaging
{
    /// Twilio REST API through plain HttpClient (no SDK package).
    /// One API for both channels: WhatsApp is the same call with "whatsapp:" in front of the numbers.
    public sealed class TwilioMessageSender(HttpClient http, IOptions<TwilioSettings> options) : IMessageSender
    {
        public async Task SendAsync(string toPhoneE164, NotificationChannel channel, string body, CancellationToken cancellationToken = default)
        {
            var s = options.Value;

            string from, to;
            if (channel == NotificationChannel.WhatsApp)
            {
                if (string.IsNullOrWhiteSpace(s.WhatsAppFrom))
                    throw new InvalidOperationException("Messaging:Twilio:WhatsAppFrom is not configured.");
                from = $"whatsapp:{s.WhatsAppFrom}";
                to = $"whatsapp:{toPhoneE164}";
            }
            else
            {
                from = s.SmsFrom;
                to = toPhoneE164;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, $"2010-04-01/Accounts/{s.AccountSid}/Messages.json")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["To"] = to,
                    ["From"] = from,
                    ["Body"] = body
                })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"{s.AccountSid}:{s.AuthToken}")));

            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                // the error body can contain the phone number: keep it short
                throw new InvalidOperationException(
                    $"Twilio returned {(int)response.StatusCode}: {(error.Length > 300 ? error[..300] : error)}");
            }
        }
    }
}
