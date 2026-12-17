using Application.Interfaces;

namespace Infrastructure.Services;

/// <summary>
/// System clock provider returning UTC timestamps.
/// </summary>
public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
