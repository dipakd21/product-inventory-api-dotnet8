using Application.Common;
using Application.DTOs.Items;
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

public class ItemServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IProductRepository> _productRepoMock;
    private readonly Mock<IItemRepository> _itemRepoMock;
    private readonly ItemService _sut;

    public ItemServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _productRepoMock = new Mock<IProductRepository>();
        _itemRepoMock = new Mock<IItemRepository>();

        _unitOfWorkMock.SetupGet(u => u.Products).Returns(_productRepoMock.Object);
        _unitOfWorkMock.SetupGet(u => u.Items).Returns(_itemRepoMock.Object);

        var currentUserMock = new Mock<ICurrentUserService>();
        currentUserMock.SetupGet(u => u.Username).Returns("test-user");

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()).CreateMapper();

        _sut = new ItemService(
            _unitOfWorkMock.Object,
            mapper,
            currentUserMock.Object,
            Mock.Of<ILogger<ItemService>>());
    }

    [Fact]
    public async Task CreateItemAsync_WhenProductExists_ShouldCreateAndReturnDto()
    {
        var request = new CreateItemDto { ProductId = 1, Quantity = 30 };

        _productRepoMock.Setup(r => r.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _itemRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .Callback<Item, CancellationToken>((item, _) => item.Id = 11)
            .Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _itemRepoMock
            .Setup(r => r.GetByIdWithProductAsync(11, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Item
            {
                Id = 11,
                ProductId = 1,
                Quantity = 30,
                Product = new Product { Id = 1, ProductName = "Laptop" }
            });

        var result = await _sut.CreateItemAsync(request);

        result.Id.Should().Be(11);
        result.ProductId.Should().Be(1);
        result.Quantity.Should().Be(30);
        result.ProductName.Should().Be("Laptop");
    }

    [Fact]
    public async Task CreateItemAsync_WhenProductMissing_ShouldThrowNotFoundException()
    {
        _productRepoMock.Setup(r => r.ExistsAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Func<Task> act = () => _sut.CreateItemAsync(new CreateItemDto { ProductId = 99, Quantity = 5 });

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetItemsAsync_WhenProductFilterDoesNotExist_ShouldThrowNotFoundException()
    {
        _productRepoMock.Setup(r => r.ExistsAsync(404, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Func<Task> act = () => _sut.GetItemsAsync(new PaginationParams(), productId: 404);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateItemAsync_WhenValid_ShouldUpdateAndReturnDto()
    {
        var existing = new Item { Id = 2, ProductId = 1, Quantity = 10 };

        _itemRepoMock
            .Setup(r => r.GetByIdWithProductAsync(2, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _itemRepoMock
            .Setup(r => r.GetByIdWithProductAsync(2, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Item { Id = 2, ProductId = 1, Quantity = 75 });

        var result = await _sut.UpdateItemAsync(2, new UpdateItemDto { ProductId = 1, Quantity = 75 });

        result.Quantity.Should().Be(75);
        _itemRepoMock.Verify(r => r.Update(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteItemAsync_WhenFound_ShouldRemoveAndSave()
    {
        var existing = new Item { Id = 5, ProductId = 1, Quantity = 3 };
        _itemRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await _sut.DeleteItemAsync(5);

        _itemRepoMock.Verify(r => r.Remove(existing), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
