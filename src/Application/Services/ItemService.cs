using Application.Common;
using Application.DTOs.Items;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Application service orchestrating inventory item CRUD operations.
/// </summary>
public class ItemService : IItemService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<ItemService> _logger;

    public ItemService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService,
        ILogger<ItemService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PagedResult<ItemDto>> GetItemsAsync(
        PaginationParams pagination,
        int? productId = null,
        CancellationToken cancellationToken = default)
    {
        if (productId.HasValue && !await _unitOfWork.Products.ExistsAsync(productId.Value, cancellationToken))
        {
            throw new NotFoundException(nameof(Product), productId.Value);
        }

        var pagedItems = await _unitOfWork.Items.GetPagedAsync(pagination, productId, cancellationToken);

        return new PagedResult<ItemDto>
        {
            Items = _mapper.Map<IReadOnlyList<ItemDto>>(pagedItems.Items),
            PageNumber = pagedItems.PageNumber,
            PageSize = pagedItems.PageSize,
            TotalCount = pagedItems.TotalCount
        };
    }

    /// <inheritdoc />
    public async Task<ItemDto> GetItemByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await _unitOfWork.Items.GetByIdWithProductAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), id);

        return _mapper.Map<ItemDto>(item);
    }

    /// <inheritdoc />
    public async Task<ItemDto> CreateItemAsync(CreateItemDto request, CancellationToken cancellationToken = default)
    {
        if (!await _unitOfWork.Products.ExistsAsync(request.ProductId, cancellationToken))
        {
            throw new NotFoundException(nameof(Product), request.ProductId);
        }

        var item = new Item
        {
            ProductId = request.ProductId,
            Quantity = request.Quantity
        };

        await _unitOfWork.Items.AddAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var createdItem = await _unitOfWork.Items.GetByIdWithProductAsync(item.Id, asNoTracking: true, cancellationToken)
            ?? item;

        _logger.LogInformation(
            "Item {ItemId} (ProductId={ProductId}, Quantity={Quantity}) created by {Actor}",
            item.Id,
            item.ProductId,
            item.Quantity,
            _currentUserService.Username);

        return _mapper.Map<ItemDto>(createdItem);
    }

    /// <inheritdoc />
    public async Task<ItemDto> UpdateItemAsync(int id, UpdateItemDto request, CancellationToken cancellationToken = default)
    {
        var item = await _unitOfWork.Items.GetByIdWithProductAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), id);

        if (item.ProductId != request.ProductId &&
            !await _unitOfWork.Products.ExistsAsync(request.ProductId, cancellationToken))
        {
            throw new NotFoundException(nameof(Product), request.ProductId);
        }

        item.ProductId = request.ProductId;
        item.Quantity = request.Quantity;

        _unitOfWork.Items.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedItem = await _unitOfWork.Items.GetByIdWithProductAsync(id, asNoTracking: true, cancellationToken)
            ?? item;

        _logger.LogInformation(
            "Item {ItemId} updated (ProductId={ProductId}, Quantity={Quantity}) by {Actor}",
            item.Id,
            item.ProductId,
            item.Quantity,
            _currentUserService.Username);

        return _mapper.Map<ItemDto>(updatedItem);
    }

    /// <inheritdoc />
    public async Task DeleteItemAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await _unitOfWork.Items.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), id);

        _unitOfWork.Items.Remove(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Item {ItemId} deleted by {Actor}", id, _currentUserService.Username);
    }
}
