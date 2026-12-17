using Application.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Data;
using Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

public class ProductRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ProductRepository _repository;

    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ProductRepoTests_{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new ProductRepository(_context);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldSearchSortAndPaginate()
    {
        var now = DateTime.UtcNow;
        await _context.Products.AddRangeAsync(
            new Product { ProductName = "Alpha Keyboard", CreatedBy = "admin", CreatedOn = now },
            new Product { ProductName = "Beta Keyboard", CreatedBy = "admin", CreatedOn = now },
            new Product { ProductName = "Gamma Monitor", CreatedBy = "admin", CreatedOn = now });
        await _context.SaveChangesAsync();

        var result = await _repository.GetPagedAsync(new PaginationParams
        {
            PageNumber = 1,
            PageSize = 1,
            Search = "keyboard",
            SortBy = "productname",
            SortDescending = true
        });

        result.TotalCount.Should().Be(2);
        result.TotalPages.Should().Be(2);
        result.HasNextPage.Should().BeTrue();
        result.Items.Should().ContainSingle(p => p.ProductName == "Beta Keyboard");
    }

    [Fact]
    public async Task GetByIdWithItemsAsync_WhenAsNoTracking_ShouldNotTrackEntity()
    {
        var product = new Product
        {
            ProductName = "Tracked Check",
            CreatedBy = "admin",
            CreatedOn = DateTime.UtcNow,
            Items = new List<Item> { new() { Quantity = 12 } }
        };

        await _context.Products.AddAsync(product);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var fetched = await _repository.GetByIdWithItemsAsync(product.Id, asNoTracking: true);

        fetched.Should().NotBeNull();
        fetched!.Items.Should().ContainSingle(i => i.Quantity == 12);
        _context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task ExistsByNameAsync_ShouldBeCaseInsensitiveAndHonorExcludeId()
    {
        var product = new Product { ProductName = "USB-C Dock", CreatedBy = "admin", CreatedOn = DateTime.UtcNow };
        await _context.Products.AddAsync(product);
        await _context.SaveChangesAsync();

        (await _repository.ExistsByNameAsync("usb-c dock")).Should().BeTrue();
        (await _repository.ExistsByNameAsync("usb-c dock", excludeId: product.Id)).Should().BeFalse();
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
