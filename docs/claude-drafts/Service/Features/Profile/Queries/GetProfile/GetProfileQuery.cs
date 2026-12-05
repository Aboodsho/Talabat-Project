using Core.Results;
using MediatR;
using Service.DTOs.Profile;
using Service.Interfaces;

namespace Service.Features.Profile.Queries.GetProfile
{
    public sealed record GetProfileQuery : IRequest<Result<ProfileDto>>;

    public sealed class GetProfileQueryHandler(IProfileService profile, ICurrentUserService currentUser)
        : IRequestHandler<GetProfileQuery, Result<ProfileDto>>
    {
        public Task<Result<ProfileDto>> Handle(GetProfileQuery request, CancellationToken ct)
        {
            // The id comes from the token, never from the request: a user can only read HIS profile
            var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();
            return profile.GetAsync(userId, ct);
        }
    }
}
