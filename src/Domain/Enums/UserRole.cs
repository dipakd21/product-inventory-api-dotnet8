namespace Domain.Enums;

/// <summary>
/// Represents the authorization roles supported by the application.
/// </summary>
public enum UserRole
{
    /// <summary>
    /// Standard authenticated user with read, create, and update access.
    /// </summary>
    User = 0,

    /// <summary>
    /// Administrator with full access including destructive delete operations.
    /// </summary>
    Admin = 1
}
