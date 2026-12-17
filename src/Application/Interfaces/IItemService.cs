using Application.Common;
using Application.DTOs.Items;

namespace Application.Interfaces;

/// <summary>
/// Service contract for item CRUD operations.
/// </summary>
public interface IItemService
{
    Task<PagedResult<ItemDto>> GetItemsAsync(PaginationParams pagination, int? productId = null, CancellationToken cancellationToken = default);
    Task<ItemDto> GetItemByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ItemDto> CreateItemAsync(CreateItemDto request, CancellationToken cancellationToken = default);
    Task<ItemDto> UpdateItemAsync(int id, UpdateItemDto request, CancellationToken cancellationToken = default);
    Task DeleteItemAsync(int id, CancellationToken cancellationToken = default);
}
