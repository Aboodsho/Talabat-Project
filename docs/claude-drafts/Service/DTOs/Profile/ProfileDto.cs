namespace Service.DTOs.Profile
{
    /// NotificationChannel is a string ("None" | "Sms" | "WhatsApp") in JSON.
    public sealed record ProfileDto(
        Guid Id,
        string Email,
        string FullName,
        string? PhoneNumber,
        string NotificationChannel,
        DateTime CreatedAt,
        IReadOnlyList<string> Roles);
}
