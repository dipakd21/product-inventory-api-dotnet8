namespace Application.Interfaces;

/// <summary>
/// Abstracts secure password hashing and verification.
/// </summary>
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
