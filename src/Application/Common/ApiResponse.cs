namespace Application.Common;

/// <summary>
/// Standardized envelope for successful API responses.
/// </summary>
/// <typeparam name="T">The payload type.</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Gets or sets whether the request succeeded.
    /// </summary>
    public bool Success { get; init; } = true;

    /// <summary>
    /// Gets or sets a human-readable summary message.
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the response payload.
    /// </summary>
    public T? Data { get; init; }

    /// <summary>
    /// Gets or sets the UTC timestamp of the response.
    /// </summary>
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Creates a standardized success response.
    /// </summary>
    public static ApiResponse<T> Ok(T data, string message = "Request completed successfully.") => new()
    {
        Success = true,
        Message = message,
        Data = data,
        TimestampUtc = DateTime.UtcNow
    };
}
