namespace Application.Common;

/// <summary>
/// Query parameters for paginated, searchable, and sortable collection endpoints.
/// </summary>
public class PaginationParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    /// <summary>
    /// Gets or sets the 1-based page number (defaults to 1).
    /// </summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of records per page (defaults to 10, capped at 100).
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value < 1 ? 10 : value;
    }

    /// <summary>
    /// Gets or sets an optional search term used to filter results.
    /// </summary>
    public string? Search { get; set; }

    /// <summary>
    /// Gets or sets the field name to sort by.
    /// </summary>
    public string? SortBy { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether sorting should be descending.
    /// </summary>
    public bool SortDescending { get; set; }
}
