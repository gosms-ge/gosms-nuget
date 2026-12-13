using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GoSMSCore.Models;

/// <summary>One page of the blacklist feed, returned by <see cref="IGoSmsClient.BlacklistListAsync"/>.</summary>
public class BlacklistListResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    /// <summary>Entries ordered by <see cref="BlacklistListItem.UpdatedAt"/>, then id.</summary>
    [JsonPropertyName("items")]
    public List<BlacklistListItem> Items { get; set; } = new List<BlacklistListItem>();

    /// <summary>Cursor for the next page; an empty string means this was the last page.</summary>
    [JsonPropertyName("nextCursor")]
    public string NextCursor { get; set; } = string.Empty;
}

/// <summary>A blacklist feed entry.</summary>
public class BlacklistListItem
{
    [JsonPropertyName("number")]
    public string Number { get; set; } = string.Empty;

    /// <summary>Short code the opt-out applies to; null for entries without one.</summary>
    [JsonPropertyName("destinationAddr")]
    public string? DestinationAddr { get; set; }

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = string.Empty;

    /// <summary>Last change time. Pass the last value you saw as <see cref="BlacklistListOptions.UpdatedSince"/> on the next sync.</summary>
    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = string.Empty;

    /// <summary>True when the entry was removed. Only returned when <see cref="BlacklistListOptions.UpdatedSince"/> is set.</summary>
    [JsonPropertyName("deleted")]
    public bool Deleted { get; set; }
}
