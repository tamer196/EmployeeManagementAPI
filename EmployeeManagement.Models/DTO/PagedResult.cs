namespace EmployeeManagement.Models.DTO;

/// <summary>The envelope of every list endpoint.</summary>
/// <typeparam name="T">The item type.</typeparam>
public class PagedResult<T>
{
    public required List<T> Items { get; set; }

    /// <summary>The 1-based page number that was returned.</summary>
    public required int Page { get; set; }

    public required int PageSize { get; set; }

    /// <summary>The number of items matching the filters, across all pages.</summary>
    public required int TotalCount { get; set; }
}
