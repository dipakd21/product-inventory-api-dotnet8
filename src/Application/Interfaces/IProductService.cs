using Application.Common;
using Application.DTOs.Products;

namespace Application.Interfaces;

/// <summary>
/// Service contract for product CRUD operations.
/// </summary>
public interface IProductService
{
    Task<PagedResult<ProductDto>> GetProductsAsync(PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<ProductDetailDto> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductDetailDto> CreateProductAsync(CreateProductDto request, CancellationToken cancellationToken = default);
    Task<ProductDetailDto> UpdateProductAsync(int id, UpdateProductDto request, CancellationToken cancellationToken = default);
    Task DeleteProductAsync(int id, CancellationToken cancellationToken = default);
}
