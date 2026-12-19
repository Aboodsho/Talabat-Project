using Core.Enums;

namespace Infrastructure.Messaging;

public interface IMessageSender
{
    Task SendAsync(
        string toPhoneE164,
        NotificationChannel channel,
        string body,
        CancellationToken cancellationToken = default);
}

internal static class PhoneNumber
{
    private static readonly System.Text.RegularExpressions.Regex E164Regex =
        new(@"^\+[1-9]\d{7,14}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public static bool IsE164(string phone) => E164Regex.IsMatch(phone);

    public static string Mask(string phone)
        => phone.Length <= 6 ? "***" : $"{phone[..3]}{new string('*', phone.Length - 7)}{phone[^4..]}";
}
