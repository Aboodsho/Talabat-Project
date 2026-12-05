using System.Text.Json.Serialization;

namespace Core.Enums
{
    /// How the customer wants to be told about order updates (email is always sent).
    /// The attribute makes JSON use "None" | "Sms" | "WhatsApp" for THIS enum only, without touching your global JSON settings.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum NotificationChannel
    {
        None = 0,
        Sms = 1,
        WhatsApp = 2
    }
}
