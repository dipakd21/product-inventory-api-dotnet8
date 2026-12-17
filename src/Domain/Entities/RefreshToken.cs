namespace Domain.Entities;

/// <summary>
/// Represents a persisted refresh token supporting token rotation and revocation.
/// </summary>
public class RefreshToken
{
    /// <summary>
    /// Gets or sets the primary key identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the opaque cryptographically random token string.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC expiration timestamp.
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTime CreatedOn { get; set; }

    /// <summary>
    /// Gets or sets the client IP address that requested the token.
    /// </summary>
    public string? CreatedByIp { get; set; }

    /// <summary>
    /// Gets or sets the UTC revocation timestamp, if revoked.
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Gets or sets the client IP address that revoked the token.
    /// </summary>
    public string? RevokedByIp { get; set; }

    /// <summary>
    /// Gets or sets the replacement token created during rotation.
    /// </summary>
    public string? ReplacedByToken { get; set; }

    /// <summary>
    /// Gets or sets the foreign key referencing <see cref="AppUser.Id"/>.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets the navigation reference to the owning <see cref="AppUser"/>.
    /// </summary>
    public AppUser? User { get; set; }

    /// <summary>
    /// Gets a value indicating whether the token has passed its expiration time.
    /// </summary>
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    /// <summary>
    /// Gets a value indicating whether the token has been explicitly revoked.
    /// </summary>
    public bool IsRevoked => RevokedAt.HasValue;

    /// <summary>
    /// Gets a value indicating whether the token is active and valid for rotation.
    /// </summary>
    public bool IsActive => !IsRevoked && !IsExpired;
}
