using Core.Results;
using MediatR;

namespace Service.Features.Profile.Commands.ChangePassword
{
    public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IRequest<Result>;
}
