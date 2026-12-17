using Application.Common;
using Application.DTOs.Items;
using Application.Interfaces;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.v1;

/// <summary>
/// Resource-oriented RESTful controller for managing inventory Items.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/items")]
[Produces("application/json")]
public class ItemsController : ControllerBase
{
    private readonly IItemService _itemService;

    public ItemsController(IItemService itemService)
    {
        _itemService = itemService;
    }

    /// <summary>
    /// Retrieves a paginated list of items, optionally filtered by ProductId.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<PagedResult<ItemDto>>>> GetItems(
        [FromQuery] PaginationParams pagination,
        [FromQuery] int? productId,
        CancellationToken cancellationToken)
    {
        var result = await _itemService.GetItemsAsync(pagination, productId, cancellationToken);
        return Ok(ApiResponse<PagedResult<ItemDto>>.Ok(result, "Items retrieved successfully."));
    }

    /// <summary>
    /// Retrieves a specific item by its identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ItemDto>>> GetItemById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _itemService.GetItemByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ItemDto>.Ok(result, "Item retrieved successfully."));
    }

    /// <summary>
    /// Creates a new item linked to an existing product.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ItemDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ItemDto>>> CreateItem(
        [FromBody] CreateItemDto request,
        CancellationToken cancellationToken)
    {
        var created = await _itemService.CreateItemAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetItemById),
            new { id = created.Id, version = "1.0" },
            ApiResponse<ItemDto>.Ok(created, "Item created successfully."));
    }

    /// <summary>
    /// Updates an existing item's product association or quantity.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ItemDto>>> UpdateItem(
        int id,
        [FromBody] UpdateItemDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _itemService.UpdateItemAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ItemDto>.Ok(updated, "Item updated successfully."));
    }

    /// <summary>
    /// Deletes an inventory item. Restricted to Admin users.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(int id, CancellationToken cancellationToken)
    {
        await _itemService.DeleteItemAsync(id, cancellationToken);
        return NoContent();
    }
}
