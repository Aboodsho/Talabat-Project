using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Messaging
{
    public sealed class TwilioSettings
    {
        public const string SectionName = "Messaging:Twilio";

        [Required] public string AccountSid { get; set; } = string.Empty;
        [Required] public string AuthToken { get; set; } = string.Empty;

        /// A Twilio phone number (or Messaging Service) able to send SMS, e.g. +15005550006
        [Required] public string SmsFrom { get; set; } = string.Empty;

        /// WhatsApp sender, e.g. +14155238886 (the Twilio sandbox number). Only needed if you use WhatsApp.
        public string? WhatsAppFrom { get; set; }
    }
}
