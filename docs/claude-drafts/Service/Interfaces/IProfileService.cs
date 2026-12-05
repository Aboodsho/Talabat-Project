using Core.Enums;
using Core.Results;
using Service.DTOs.Profile;

namespace Service.Interfaces
{
    /// Everything about the signed-in user's own profile. Implemented in Infrastructure (needs Identity).
    public interface IProfileService
    {
        Task<Result<ProfileDto>> GetAsync(Guid userId, CancellationToken cancellationToken = default);

        Task<Result> UpdateAsync(
            Guid userId, string fullName, string? phoneNumber, NotificationChannel channel,
            CancellationToken cancellationToken = default);

        Task<Result> ChangePasswordAsync(
            Guid userId, string currentPassword, string newPassword,
            CancellationToken cancellationToken = default);
    }
}
