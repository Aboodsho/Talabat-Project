using Core.Enums;
using Core.Results;
using FluentValidation;
using MediatR;
using Service.Interfaces;

namespace Service.Features.Profile.Commands.UpdateProfile
{
    /// Email is NOT editable here on purpose (changing it needs a confirmation flow).
    public sealed record UpdateProfileCommand(
        string FullName,
        string? PhoneNumber,
        NotificationChannel NotificationChannel) : IRequest<Result>;

    public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
    {
        public UpdateProfileCommandValidator()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(50);

            // E.164: "+" then country code and number, 8-15 digits total. Example: +201001234567
            RuleFor(x => x.PhoneNumber)
                .Matches(@"^\+[1-9]\d{7,14}$")
                .WithMessage("Phone number must be in international format, e.g. +201001234567.")
                .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

            RuleFor(x => x.NotificationChannel).IsInEnum();

            RuleFor(x => x.PhoneNumber)
                .NotEmpty()
                .WithMessage("A phone number is required to receive SMS or WhatsApp notifications.")
                .When(x => x.NotificationChannel != NotificationChannel.None);
        }
    }

    public sealed class UpdateProfileCommandHandler(IProfileService profile, ICurrentUserService currentUser)
        : IRequestHandler<UpdateProfileCommand, Result>
    {
        public Task<Result> Handle(UpdateProfileCommand request, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();

            var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            return profile.UpdateAsync(userId, request.FullName.Trim(), phone, request.NotificationChannel, ct);
        }
    }
}
