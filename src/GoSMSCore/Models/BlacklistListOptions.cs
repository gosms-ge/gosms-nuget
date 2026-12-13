namespace GoSMSCore.Models;

/// <summary>Filters and paging for <see cref="IGoSmsClient.BlacklistListAsync"/>. All optional.</summary>
public class BlacklistListOptions
{
    /// <summary>
    /// Short code filter. <c>null</c> (default) = entries for every short code;
    /// <c>""</c> (empty string) = only entries WITHOUT a short code (sent as <c>destinationAddr=</c>);
    /// any other value = only entries for that short code.
    /// </summary>
    public string? DestinationAddr { get; set; }

    /// <summary>Number prefix filter.</summary>
    public string? Number { get; set; }

    /// <summary>
    /// RFC 3339 timestamp, or an <see cref="BlacklistListItem.UpdatedAt"/> value returned by this API.
    /// When set, the feed returns entries changed at or after this time (inclusive, so the last entry of the
    /// previous sync comes back again), including removed ones (<see cref="BlacklistListItem.Deleted"/> = true).
    /// When not set, only current entries are returned (a snapshot) and removed ones are left out.
    /// </summary>
    public string? UpdatedSince { get; set; }

    /// <summary><see cref="BlacklistListResponse.NextCursor"/> from the previous page.</summary>
    public string? Cursor { get; set; }

    /// <summary>Page size, 1-500 (API default 100).</summary>
    public int? Limit { get; set; }

    internal BlacklistListOptions Clone() => (BlacklistListOptions)MemberwiseClone();
}
