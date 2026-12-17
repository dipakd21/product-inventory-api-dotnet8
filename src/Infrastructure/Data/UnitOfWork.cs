using Application.Interfaces;
using Infrastructure.Data.Repositories;

namespace Infrastructure.Data;

/// <summary>
/// Unit of Work coordinating repository access and transactional persistence.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        Products = new ProductRepository(_context);
        Items = new ItemRepository(_context);
        Users = new UserRepository(_context);
        RefreshTokens = new RefreshTokenRepository(_context);
    }

    public IProductRepository Products { get; }
    public IItemRepository Items { get; }
    public IUserRepository Users { get; }
    public IRefreshTokenRepository RefreshTokens { get; }

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
