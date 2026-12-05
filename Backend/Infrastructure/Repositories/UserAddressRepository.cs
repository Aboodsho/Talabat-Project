using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Service.Interfaces;

namespace Infrastructure.Repositories
{
    public class UserAddressRepository : GenericRepository<UserAddress>, IUserAddressRepository
    {
        public UserAddressRepository(AppDbContext context) : base(context) { }

        public async Task<IReadOnlyList<UserAddress>> GetByUserAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync(ct);

        public async Task<UserAddress?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);

        public async Task<UserAddress?> GetDefaultAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(a => a.UserId == userId && a.IsDefault, ct);

        public async Task<UserAddress?> GetLatestAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync(ct);

        public async Task<int> CountByUserAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.CountAsync(a => a.UserId == userId, ct);
    }
}
