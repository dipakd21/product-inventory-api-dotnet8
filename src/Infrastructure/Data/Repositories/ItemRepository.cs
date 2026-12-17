using Application.Common;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Repositories;

/// <summary>
/// EF Core repository for <see cref="Item"/> using AsNoTracking for read queries.
/// </summary>
public class ItemRepository : GenericRepository<Item>, IItemRepository
{
    public ItemRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<Item>> GetPagedAsync(
        PaginationParams pagination,
        int? productId = null,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = pagination.PageNumber < 1 ? 1 : pagination.PageNumber;
        var pageSize = pagination.PageSize;

        IQueryable<Item> query = DbSet
            .AsNoTracking()
            .Include(i => i.Product);

        if (productId.HasValue)
        {
            query = query.Where(i => i.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim().ToLower();
            query = query.Where(i => i.Product != null && i.Product.ProductName.ToLower().Contains(term));
        }

        query = (pagination.SortBy?.Trim().ToLowerInvariant(), pagination.SortDescending) switch
        {
            ("quantity", true) => query.OrderByDescending(i => i.Quantity),
            ("quantity", false) => query.OrderBy(i => i.Quantity),
            ("productid", true) => query.OrderByDescending(i => i.ProductId),
            ("productid", false) => query.OrderBy(i => i.ProductId),
            ("id", true) => query.OrderByDescending(i => i.Id),
            _ => query.OrderBy(i => i.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Item>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    /// <inheritdoc />
    public async Task<Item?> GetByIdWithProductAsync(
        int id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Item> query = DbSet.Include(i => i.Product);

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }
}
