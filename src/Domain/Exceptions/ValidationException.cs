namespace Domain.Exceptions;

/// <summary>
/// Exception thrown when request or domain validation fails.
/// </summary>
public sealed class ValidationException : DomainException
{
    public ValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", 400)
    {
        Errors = new Dictionary<string, string[]>(errors);
    }

    public ValidationException(string field, string errorMessage)
        : base("One or more validation errors occurred.", 400)
    {
        Errors = new Dictionary<string, string[]>
        {
            [field] = new[] { errorMessage }
        };
    }

    /// <summary>
    /// Gets the field-level validation error messages.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
