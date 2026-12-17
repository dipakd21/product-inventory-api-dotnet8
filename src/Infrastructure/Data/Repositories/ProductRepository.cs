using Application.Common;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Repositories;

/// <summary>
/// EF Core repository for <see cref="Product"/> using AsNoTracking for read queries.
/// </summary>
public class ProductRepository : GenericRepository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<Product>> GetPagedAsync(
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = pagination.PageNumber < 1 ? 1 : pagination.PageNumber;
        var pageSize = pagination.PageSize;

        IQueryable<Product> query = DbSet
            .AsNoTracking()
            .Include(p => p.Items);

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim().ToLower();
            query = query.Where(p => p.ProductName.ToLower().Contains(term));
        }

        query = (pagination.SortBy?.Trim().ToLowerInvariant(), pagination.SortDescending) switch
        {
            ("productname", true) => query.OrderByDescending(p => p.ProductName),
            ("productname", false) => query.OrderBy(p => p.ProductName),
            ("createdon", true) => query.OrderByDescending(p => p.CreatedOn),
            ("createdon", false) => query.OrderBy(p => p.CreatedOn),
            ("id", true) => query.OrderByDescending(p => p.Id),
            _ => query.OrderBy(p => p.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    /// <inheritdoc />
    public async Task<Product?> GetByIdWithItemsAsync(
        int id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = DbSet.Include(p => p.Items);

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsByNameAsync(
        string productName,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = productName.Trim().ToLower();
        return await DbSet
            .AsNoTracking()
            .AnyAsync(p =>
                p.ProductName.ToLower() == normalized &&
                (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet.AsNoTracking().AnyAsync(p => p.Id == id, cancellationToken);
}
