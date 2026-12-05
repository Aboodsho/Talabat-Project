using Core.Results;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Service.Features.Profile.Commands.ChangePassword
{
    public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IRequest<Result>;

    public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
    {
        public ChangePasswordCommandValidator()
        {
            RuleFor(x => x.CurrentPassword).NotEmpty();

            // Same rules as Register / ResetPassword
            RuleFor(x => x.NewPassword)
                .NotEmpty()
                .MinimumLength(8).MaximumLength(20)
                .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
                .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
                .Matches("[0-9]").WithMessage("Password must contain a digit.")
                .NotEqual(x => x.CurrentPassword).WithMessage("New password must be different from the current one.");
        }
    }

    public sealed class ChangePasswordCommandHandler(
        IProfileService profile,
        ICurrentUserService currentUser,
        IEmailService email,
        ILogger<ChangePasswordCommandHandler> logger)
        : IRequestHandler<ChangePasswordCommand, Result>
    {
        public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            var me = await profile.GetAsync(userId, ct);
            if (!me.IsSuccess)
                return Result.Failure(me.Error!);

            var result = await profile.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, ct);
            if (!result.IsSuccess)
                return result;

            // Security alert: if it was NOT the owner, they find out. Queued, so it never delays or breaks the response.
            await email.SendPasswordChangedAsync(me.Value!.Email, me.Value.FullName, ct);

            logger.LogInformation("Password changed for user {UserId}", userId);
            return Result.Success();
        }
    }
}
