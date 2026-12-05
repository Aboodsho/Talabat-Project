using Core.Enums;
using Core.Results;
using Microsoft.AspNetCore.Identity;
using Service.DTOs.Profile;
using Service.Interfaces;

namespace Infrastructure.Identity
{
    public sealed class ProfileService(UserManager<ApplicationUser> userManager) : IProfileService
    {
        private const string UserNotFound = "User not found.";

        public async Task<Result<ProfileDto>> GetAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return Result<ProfileDto>.Failure(UserNotFound);

            var roles = await userManager.GetRolesAsync(user);

            return Result<ProfileDto>.Success(new ProfileDto(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                user.PhoneNumber,
                user.NotificationChannel.ToString(),
                user.CreatedAt,
                roles.ToList()));
        }

        public async Task<Result> UpdateAsync(
            Guid userId, string fullName, string? phoneNumber, NotificationChannel channel,
            CancellationToken cancellationToken = default)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return Result.Failure(UserNotFound);

            user.FullName = fullName;

            // A changed number is a NEW, unverified number (we do not verify phones yet; see the guide)
            if (!string.Equals(user.PhoneNumber, phoneNumber, StringComparison.Ordinal))
            {
                user.PhoneNumber = phoneNumber;
                user.PhoneNumberConfirmed = false;
            }

            // No number => no SMS/WhatsApp possible
            user.NotificationChannel = phoneNumber is null ? NotificationChannel.None : channel;

            var result = await userManager.UpdateAsync(user);
            return result.Succeeded
                ? Result.Success()
                : Result.Failure(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        public async Task<Result> ChangePasswordAsync(
            Guid userId, string currentPassword, string newPassword,
            CancellationToken cancellationToken = default)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return Result.Failure(UserNotFound);

            if (await userManager.IsLockedOutAsync(user))
                return Result.Failure("Account is temporarily locked. Try again later.");

            // A stolen JWT must not allow unlimited guessing of the current password:
            // wrong guesses count toward the same lockout as login (3 attempts / 15 min).
            if (!await userManager.CheckPasswordAsync(user, currentPassword))
            {
                await userManager.AccessFailedAsync(user);
                return Result.Failure("Current password is incorrect.");
            }

            var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
                return Result.Failure(string.Join("; ", result.Errors.Select(e => e.Description)));

            await userManager.ResetAccessFailedCountAsync(user);
            // ChangePasswordAsync already rotated the SecurityStamp: outstanding email tokens (confirm/reset) die.
            // JWTs already issued stay valid until they expire (30 min): known limitation.
            return Result.Success();
        }
    }
}
