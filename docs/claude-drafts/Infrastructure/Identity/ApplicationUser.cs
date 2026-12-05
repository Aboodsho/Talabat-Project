using Core.Enums;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public string FullName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// NEW: how order updates reach the customer besides email. PhoneNumber (from IdentityUser) is the destination.
        public NotificationChannel NotificationChannel { get; set; } = NotificationChannel.None;
    }
}
