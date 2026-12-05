using Core.Interfaces;
using Domain.Entities;

namespace Service.Interfaces
{
    public interface IUserAddressRepository : IRepository<UserAddress>
    {
        /// Read-only list for the screen: default first, then newest.
        Task<IReadOnlyList<UserAddress>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);

        /// Tracked. Filters by owner, so another user's address id looks like "not found".
        Task<UserAddress?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

        /// Tracked.
        Task<UserAddress?> GetDefaultAsync(Guid userId, CancellationToken cancellationToken = default);

        /// Tracked. The most recently created address (used when the default one is deleted).
        Task<UserAddress?> GetLatestAsync(Guid userId, CancellationToken cancellationToken = default);

        Task<int> CountByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    }
}
