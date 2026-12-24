using Core.Pagination;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Service.Filters;
using Service.Interfaces;

namespace Infrastructure.Repositories
{
    public class ProductRepository : GenericRepository<Product>, IProdcutRepository
    {

        public ProductRepository(AppDbContext context) : base(context) { }
     
        public async Task<IReadOnlyList<Product>> GetByCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default)
        {
            return await _dbSet.AsNoTracking()
                               .Where(p=>p.CategoryId== categoryId)
                               .ToListAsync(cancellationToken);
        }


        public async Task<PagedResult<Product>> GetPagedAsunc(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
        {
            var totalCount = await _dbSet.CountAsync(cancellationToken);


           var items = await _dbSet.AsNoTracking()
                                .Include(p => p.Category)
                                .OrderBy(p => p.Name)
                                .Skip((pageNumber - 1) * pageSize)
                                .Take(pageSize)
                                .ToListAsync(cancellationToken);


            return new PagedResult<Product>(items, pageNumber, pageSize, totalCount);


        }

        public Task<Product?> GetWithImagesAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return _dbSet.Include(p => p.Images).Include(p=>p.Category).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }


        public async Task<PagedResult<Product>> GetFilteredAsync(ProdcutFilter filter, CancellationToken cancellationToken = default)
        {
            var query = _dbSet.AsNoTracking().Include(p => p.Category).Include(p => p.Images).AsQueryable();

            if (filter.CategoryId.HasValue)
                query = query.Where(p => p.CategoryId == filter.CategoryId.Value
                    || p.Category!.ParentCategoryId == filter.CategoryId.Value
                    || p.Category.ParentCategory!.ParentCategoryId == filter.CategoryId.Value);

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
                query = query.Where(p => p.Name.Contains(filter.SearchTerm));

            if (filter.MinPrice.HasValue)
                query = query.Where(p => p.Price >= filter.MinPrice.Value);

            if (filter.MaxPrice.HasValue)
                query = query.Where(p => p.Price <= filter.MaxPrice.Value);

            if (!string.IsNullOrWhiteSpace(filter.Facet))
            {
                var selected = filter.Facet.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(value => value.ToLowerInvariant().Replace("|", ""))
                    .Where(value => value.Contains(':'))
                    .GroupBy(value => value[..value.IndexOf(':')]);
                foreach (var group in selected)
                {
                    var parameter = Expression.Parameter(typeof(Product), "product");
                    var field = Expression.Property(parameter, nameof(Product.CatalogFacets));
                    Expression? predicate = null;
                    foreach (var value in group)
                    {
                        var token = Expression.Constant("|" + value + "|");
                        var contains = Expression.Call(field, nameof(string.Contains), Type.EmptyTypes, token);
                        predicate = predicate is null ? contains : Expression.OrElse(predicate, contains);
                    }
                    if (predicate is not null)
                        query = query.Where(Expression.Lambda<Func<Product, bool>>(predicate, parameter));
                }
            }

            if (filter.IsActive.HasValue)
                query = query.Where(p => p.IsActive == filter.IsActive.Value);

            var totalCount = await query.CountAsync(cancellationToken);

            var ordered = filter.SortBy?.ToLowerInvariant() switch
            {
                "price-asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
                "price-desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
                "newest" => query.OrderByDescending(p => p.CreatedAt),
                _ => query.OrderBy(p => p.Name)
            };
            var items = await ordered
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Product>(items, filter.PageNumber, filter.PageSize, totalCount);

        }


        public async Task<IReadOnlyList<Product>> GetByIdsAsync( IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();

            return await _dbSet
                .AsNoTracking()
                .Include(p => p.Images)
                .Where(p => idList.Contains(p.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Product>> GetByIdsTrackedAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();

            return await _dbSet
                .Where(p => idList.Contains(p.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Product>> GetByIdsIncludingDeletedAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();

            return await _dbSet
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(p => idList.Contains(p.Id))
                .ToListAsync(cancellationToken);
        }
    }
}

