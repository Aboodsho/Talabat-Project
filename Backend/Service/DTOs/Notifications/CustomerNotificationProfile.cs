using Core.Enums;

namespace Service.DTOs.Notifications;

public sealed record CustomerNotificationProfile(
    string FullName,
    string? Email,
    string? PhoneNumber,
    NotificationChannel NotificationChannel);
