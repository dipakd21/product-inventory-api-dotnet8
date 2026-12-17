using Application.Common;
using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Product repository contract with read-only pagination, search, and eager loading.
/// </summary>
public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdWithItemsAsync(int id, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string productName, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}
