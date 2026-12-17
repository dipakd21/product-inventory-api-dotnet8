using Application.Common;
using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Item repository contract supporting product-scoped and paginated queries.
/// </summary>
public interface IItemRepository : IRepository<Item>
{
    Task<PagedResult<Item>> GetPagedAsync(PaginationParams pagination, int? productId = null, CancellationToken cancellationToken = default);
    Task<Item?> GetByIdWithProductAsync(int id, bool asNoTracking = true, CancellationToken cancellationToken = default);
}
