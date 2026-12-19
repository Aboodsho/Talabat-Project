using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Messaging;

public sealed class TwilioSettings
{
    public const string SectionName = "Messaging:Twilio";

    [Required] public string AccountSid { get; set; } = string.Empty;
    [Required] public string AuthToken { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public string SmsFrom { get; set; } = string.Empty;

    [RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public string? WhatsAppFrom { get; set; }
}
