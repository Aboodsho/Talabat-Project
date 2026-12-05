using Core.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Service.Features.Profile.Commands.ChangePassword
{
    internal sealed class ChangePasswordCommandHandler(
        IProfileService profile,
        ICurrentUserService currentUser,
        IEmailService email,
        ILogger<ChangePasswordCommandHandler> logger)
        : IRequestHandler<ChangePasswordCommand, Result>
    {
        public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            // Needed for the alert email (address + name)
            var me = await profile.GetAsync(userId, ct);
            if (!me.IsSuccess)
                return Result.Failure(me.Error!);

            var result = await profile.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, ct);
            if (!result.IsSuccess)
                return result;

            // Security alert: if it was NOT the owner, he finds out
            await email.SendPasswordChangedAsync(me.Value!.Email, me.Value.FullName, ct);

            logger.LogInformation("Password changed for user {UserId}", userId);
            return Result.Success();
        }
    }
}
