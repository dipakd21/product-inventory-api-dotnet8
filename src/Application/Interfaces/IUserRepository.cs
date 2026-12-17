using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// User repository contract for authentication and account lookup.
/// </summary>
public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken cancellationToken = default);
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
}
