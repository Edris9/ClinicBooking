namespace ClinicBooking.SharedKernel;

/// <summary>Base type for paginated queries.</summary>
public abstract record PagedQuery
{
    /// <summary>Gets or sets the one-based page number.</summary>
    public int Page { get; init; } = 1;
    /// <summary>Gets or sets the page size.</summary>
    public int PageSize { get; init; } = 20;
}

/// <summary>Contains one page of results and total result count.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    /// <summary>Gets the total number of pages.</summary>
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
