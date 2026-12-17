using Application.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Data;
using Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

public class ItemRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ItemRepository _repository;

    public ItemRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ItemRepoTests_{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new ItemRepository(_context);
    }

    [Fact]
    public async Task GetPagedAsync_WithProductId_ShouldFilterByProduct()
    {
        var now = DateTime.UtcNow;
        var p1 = new Product { ProductName = "Mouse", CreatedBy = "admin", CreatedOn = now };
        var p2 = new Product { ProductName = "Headset", CreatedBy = "admin", CreatedOn = now };
        await _context.Products.AddRangeAsync(p1, p2);
        await _context.SaveChangesAsync();

        await _context.Items.AddRangeAsync(
            new Item { ProductId = p1.Id, Quantity = 10 },
            new Item { ProductId = p1.Id, Quantity = 20 },
            new Item { ProductId = p2.Id, Quantity = 30 });
        await _context.SaveChangesAsync();

        var result = await _repository.GetPagedAsync(new PaginationParams { PageNumber = 1, PageSize = 10 }, p1.Id);

        result.TotalCount.Should().Be(2);
        result.Items.Should().OnlyContain(i => i.ProductId == p1.Id);
    }

    [Fact]
    public async Task UnitOfWork_ShouldPersistProductAndItemsAtomically()
    {
        using var unitOfWork = new UnitOfWork(_context);
        var product = new Product
        {
            ProductName = "Webcam",
            CreatedBy = "admin",
            CreatedOn = DateTime.UtcNow,
            Items = new List<Item> { new() { Quantity = 8 } }
        };

        await unitOfWork.Products.AddAsync(product);
        var affected = await unitOfWork.SaveChangesAsync();

        affected.Should().BeGreaterThan(0);
        (await unitOfWork.Products.ExistsAsync(product.Id)).Should().BeTrue();
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
