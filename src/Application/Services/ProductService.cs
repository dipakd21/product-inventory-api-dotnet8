using Application.Common;
using Application.DTOs.Products;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Events;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Application service orchestrating product CRUD operations and auditing.
/// </summary>
public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        ILogger<ProductService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PagedResult<ProductDto>> GetProductsAsync(
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        var pagedProducts = await _unitOfWork.Products.GetPagedAsync(pagination, cancellationToken);

        return new PagedResult<ProductDto>
        {
            Items = _mapper.Map<IReadOnlyList<ProductDto>>(pagedProducts.Items),
            PageNumber = pagedProducts.PageNumber,
            PageSize = pagedProducts.PageSize,
            TotalCount = pagedProducts.TotalCount
        };
    }

    /// <inheritdoc />
    public async Task<ProductDetailDto> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _unitOfWork.Products.GetByIdWithItemsAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        return _mapper.Map<ProductDetailDto>(product);
    }

    /// <inheritdoc />
    public async Task<ProductDetailDto> CreateProductAsync(
        CreateProductDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = request.ProductName.Trim();

        if (await _unitOfWork.Products.ExistsByNameAsync(normalizedName, null, cancellationToken))
        {
            throw new ConflictException($"A product named '{normalizedName}' already exists.");
        }

        var actor = _currentUserService.Username;
        var now = _dateTimeProvider.UtcNow;

        var product = new Product
        {
            ProductName = normalizedName,
            CreatedBy = actor,
            CreatedOn = now
        };

        if (request.Items is { Count: > 0 })
        {
            foreach (var itemDto in request.Items)
            {
                product.Items.Add(new Item
                {
                    Quantity = itemDto.Quantity
                });
            }
        }

        await _unitOfWork.Products.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        product.AddDomainEvent(new ProductCreatedEvent(product.Id, product.ProductName, actor));
        _logger.LogInformation(
            "Product {ProductId} ({ProductName}) created by {CreatedBy}",
            product.Id,
            product.ProductName,
            actor);

        return _mapper.Map<ProductDetailDto>(product);
    }

    /// <inheritdoc />
    public async Task<ProductDetailDto> UpdateProductAsync(
        int id,
        UpdateProductDto request,
        CancellationToken cancellationToken = default)
    {
        var product = await _unitOfWork.Products.GetByIdWithItemsAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        var normalizedName = request.ProductName.Trim();

        if (await _unitOfWork.Products.ExistsByNameAsync(normalizedName, id, cancellationToken))
        {
            throw new ConflictException($"Another product named '{normalizedName}' already exists.");
        }

        var actor = _currentUserService.Username;
        product.ProductName = normalizedName;
        product.ModifiedBy = actor;
        product.ModifiedOn = _dateTimeProvider.UtcNow;

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        product.AddDomainEvent(new ProductUpdatedEvent(product.Id, product.ProductName, actor));
        _logger.LogInformation(
            "Product {ProductId} updated to {ProductName} by {ModifiedBy}",
            product.Id,
            product.ProductName,
            actor);

        return _mapper.Map<ProductDetailDto>(product);
    }

    /// <inheritdoc />
    public async Task DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        _unitOfWork.Products.Remove(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var actor = _currentUserService.Username;
        product.AddDomainEvent(new ProductDeletedEvent(product.Id, actor));
        _logger.LogInformation("Product {ProductId} deleted by {DeletedBy}", id, actor);
    }
}
