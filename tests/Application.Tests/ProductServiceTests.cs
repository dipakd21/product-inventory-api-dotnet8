using Application.Common;
using Application.DTOs.Items;
using Application.DTOs.Products;
using Application.Interfaces;
using Application.Mapping;
using Application.Services;
using AutoMapper;
using Domain.Entities;
using Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Application.Tests;

public class ProductServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IProductRepository> _productRepoMock;
    private readonly Mock<ICurrentUserService> _currentUserMock;
    private readonly Mock<IDateTimeProvider> _dateTimeMock;
    private readonly IMapper _mapper;
    private readonly ProductService _sut;
    private readonly DateTime _fixedUtcNow = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    public ProductServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _productRepoMock = new Mock<IProductRepository>();
        _currentUserMock = new Mock<ICurrentUserService>();
        _dateTimeMock = new Mock<IDateTimeProvider>();

        _unitOfWorkMock.SetupGet(u => u.Products).Returns(_productRepoMock.Object);
        _currentUserMock.SetupGet(u => u.Username).Returns("test-admin");
        _dateTimeMock.SetupGet(d => d.UtcNow).Returns(_fixedUtcNow);

        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = mapperConfig.CreateMapper();

        _sut = new ProductService(
            _unitOfWorkMock.Object,
            _mapper,
            _currentUserMock.Object,
            _dateTimeMock.Object,
            Mock.Of<ILogger<ProductService>>());
    }

    [Fact]
    public async Task GetProductsAsync_ShouldReturnPagedProductDtos()
    {
        var pagination = new PaginationParams { PageNumber = 1, PageSize = 10 };
        var products = new List<Product>
        {
            new()
            {
                Id = 1,
                ProductName = "Keyboard",
                CreatedBy = "admin",
                CreatedOn = _fixedUtcNow,
                Items = new List<Item> { new() { Id = 1, ProductId = 1, Quantity = 15 } }
            }
        };

        _productRepoMock
            .Setup(r => r.GetPagedAsync(pagination, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Product>
            {
                Items = products,
                PageNumber = 1,
                PageSize = 10,
                TotalCount = 1
            });

        var result = await _sut.GetProductsAsync(pagination);

        result.TotalCount.Should().Be(1);
        result.Items.Should().HaveCount(1);
        result.Items[0].ProductName.Should().Be("Keyboard");
        result.Items[0].ItemCount.Should().Be(1);
        result.Items[0].TotalQuantity.Should().Be(15);
    }

    [Fact]
    public async Task GetProductByIdAsync_WhenProductExists_ShouldReturnDetailDto()
    {
        var product = new Product
        {
            Id = 5,
            ProductName = "Monitor",
            CreatedBy = "admin",
            CreatedOn = _fixedUtcNow,
            Items = new List<Item> { new() { Id = 10, ProductId = 5, Quantity = 7 } }
        };

        _productRepoMock
            .Setup(r => r.GetByIdWithItemsAsync(5, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var result = await _sut.GetProductByIdAsync(5);

        result.Id.Should().Be(5);
        result.ProductName.Should().Be("Monitor");
        result.Items.Should().ContainSingle(i => i.Id == 10 && i.Quantity == 7);
    }

    [Fact]
    public async Task GetProductByIdAsync_WhenMissing_ShouldThrowNotFoundException()
    {
        _productRepoMock
            .Setup(r => r.GetByIdWithItemsAsync(999, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        Func<Task> act = () => _sut.GetProductByIdAsync(999);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateProductAsync_WhenValid_ShouldSetAuditFieldsAndPersist()
    {
        var request = new CreateProductDto
        {
            ProductName = "  Mechanical Mouse  ",
            Items = new List<CreateProductItemDto> { new() { Quantity = 20 } }
        };

        _productRepoMock
            .Setup(r => r.ExistsByNameAsync("Mechanical Mouse", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Product? captured = null;
        _productRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) =>
            {
                p.Id = 42;
                captured = p;
            })
            .Returns(Task.CompletedTask);

        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await _sut.CreateProductAsync(request);

        captured.Should().NotBeNull();
        captured!.ProductName.Should().Be("Mechanical Mouse");
        captured.CreatedBy.Should().Be("test-admin");
        captured.CreatedOn.Should().Be(_fixedUtcNow);
        captured.Items.Should().ContainSingle(i => i.Quantity == 20);
        result.Id.Should().Be(42);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateProductAsync_WhenDuplicateName_ShouldThrowConflictException()
    {
        var request = new CreateProductDto { ProductName = "Keyboard" };

        _productRepoMock
            .Setup(r => r.ExistsByNameAsync("Keyboard", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Func<Task> act = () => _sut.CreateProductAsync(request);

        await act.Should().ThrowAsync<ConflictException>();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProductAsync_WhenValid_ShouldUpdateAuditFieldsAndPersist()
    {
        var existing = new Product
        {
            Id = 3,
            ProductName = "Old Name",
            CreatedBy = "creator",
            CreatedOn = _fixedUtcNow.AddDays(-1)
        };

        _productRepoMock
            .Setup(r => r.GetByIdWithItemsAsync(3, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        _productRepoMock
            .Setup(r => r.ExistsByNameAsync("New Name", 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await _sut.UpdateProductAsync(3, new UpdateProductDto { ProductName = "New Name" });

        result.ProductName.Should().Be("New Name");
        result.ModifiedBy.Should().Be("test-admin");
        result.ModifiedOn.Should().Be(_fixedUtcNow);
        _productRepoMock.Verify(r => r.Update(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteProductAsync_WhenFound_ShouldRemoveAndSave()
    {
        var existing = new Product { Id = 7, ProductName = "To Delete" };

        _productRepoMock.Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await _sut.DeleteProductAsync(7);

        _productRepoMock.Verify(r => r.Remove(existing), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
