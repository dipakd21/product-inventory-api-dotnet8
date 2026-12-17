namespace Application.Interfaces;

/// <summary>
/// Coordinates persistence and transaction boundaries across repositories.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IProductRepository Products { get; }
    IItemRepository Items { get; }
    IUserRepository Users { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    /// <summary>
    /// Persists all pending changes to the underlying database.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
