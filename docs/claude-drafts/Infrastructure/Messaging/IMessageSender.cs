using Core.Enums;

namespace Infrastructure.Messaging
{
    /// Sends a short text to a phone through SMS or WhatsApp. Throw on failure so the worker retries.
    public interface IMessageSender
    {
        Task SendAsync(string toPhoneE164, NotificationChannel channel, string body, CancellationToken cancellationToken = default);
    }

    internal static class PhoneMask
    {
        /// +201001234567 -> +20******4567 (never log full phone numbers)
        public static string Mask(string phone)
            => phone.Length <= 6 ? "***" : $"{phone[..3]}{new string('*', phone.Length - 7)}{phone[^4..]}";
    }
}
