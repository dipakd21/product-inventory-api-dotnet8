using Application.Common;
using Application.DTOs.Items;
using Application.DTOs.Products;
using Application.Interfaces;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.v1;

/// <summary>
/// Resource-oriented RESTful controller for managing Products and their nested Items.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/products")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IItemService _itemService;

    public ProductsController(IProductService productService, IItemService itemService)
    {
        _productService = productService;
        _itemService = itemService;
    }

    /// <summary>
    /// Retrieves a paginated list of products with optional search and sorting.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductDto>>>> GetProducts(
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductsAsync(pagination, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductDto>>.Ok(result, "Products retrieved successfully."));
    }

    /// <summary>
    /// Retrieves a specific product by its identifier, including its related items.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetProductById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ProductDetailDto>.Ok(result, "Product retrieved successfully."));
    }

    /// <summary>
    /// Creates a new product, optionally with initial inventory items.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> CreateProduct(
        [FromBody] CreateProductDto request,
        CancellationToken cancellationToken)
    {
        var created = await _productService.CreateProductAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetProductById),
            new { id = created.Id, version = "1.0" },
            ApiResponse<ProductDetailDto>.Ok(created, "Product created successfully."));
    }

    /// <summary>
    /// Updates an existing product's details.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> UpdateProduct(
        int id,
        [FromBody] UpdateProductDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _productService.UpdateProductAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ProductDetailDto>.Ok(updated, "Product updated successfully."));
    }

    /// <summary>
    /// Deletes a product and its associated items. Restricted to Admin users.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        await _productService.DeleteProductAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Retrieves a paginated list of items belonging to a specific product.
    /// </summary>
    [HttpGet("{productId:int}/items")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PagedResult<ItemDto>>>> GetProductItems(
        int productId,
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken)
    {
        var result = await _itemService.GetItemsAsync(pagination, productId, cancellationToken);
        return Ok(ApiResponse<PagedResult<ItemDto>>.Ok(result, "Product items retrieved successfully."));
    }

    /// <summary>
    /// Creates a new inventory item under the specified product.
    /// </summary>
    [HttpPost("{productId:int}/items")]
    [ProducesResponseType(typeof(ApiResponse<ItemDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ItemDto>>> AddProductItem(
        int productId,
        [FromBody] CreateProductItemDto request,
        CancellationToken cancellationToken)
    {
        var created = await _itemService.CreateItemAsync(
            new CreateItemDto { ProductId = productId, Quantity = request.Quantity },
            cancellationToken);

        return CreatedAtAction(
            nameof(ItemsController.GetItemById),
            "Items",
            new { id = created.Id, version = "1.0" },
            ApiResponse<ItemDto>.Ok(created, "Item added to product successfully."));
    }
}
