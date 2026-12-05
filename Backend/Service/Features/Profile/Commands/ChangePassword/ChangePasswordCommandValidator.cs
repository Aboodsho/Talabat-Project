using FluentValidation;

namespace Service.Features.Profile.Commands.ChangePassword
{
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
}
