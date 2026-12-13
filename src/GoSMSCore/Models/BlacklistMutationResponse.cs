using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GoSMSCore.Models;

/// <summary>Response of <see cref="IGoSmsClient.BlacklistAddAsync"/> and <see cref="IGoSmsClient.BlacklistRemoveAsync"/>.</summary>
public class BlacklistMutationResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    /// <summary>One result per requested entry, in request order.</summary>
    [JsonPropertyName("results")]
    public List<BlacklistRowResult> Results { get; set; } = new List<BlacklistRowResult>();
}

/// <summary>Outcome for one entry of an add or remove request.</summary>
public class BlacklistRowResult
{
    /// <summary>The number exactly as it was sent.</summary>
    [JsonPropertyName("input")]
    public string Input { get; set; } = string.Empty;

    /// <summary>Normalized number; null when the input is invalid.</summary>
    [JsonPropertyName("number")]
    public string? Number { get; set; }

    [JsonPropertyName("destinationAddr")]
    public string? DestinationAddr { get; set; }

    /// <summary>One of the <see cref="BlacklistRowStatus"/> values.</summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    /// <summary>Why the entry was rejected, when <see cref="Status"/> is <see cref="BlacklistRowStatus.Invalid"/>.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

/// <summary>Values of <see cref="BlacklistRowResult.Status"/>.</summary>
public static class BlacklistRowStatus
{
    /// <summary>Add: the entry was created.</summary>
    public const string Added = "added";
    /// <summary>Add: the entry already existed.</summary>
    public const string Exists = "exists";
    /// <summary>Remove: the entry was removed.</summary>
    public const string Removed = "removed";
    /// <summary>Remove: no such entry.</summary>
    public const string NotFound = "not_found";
    /// <summary>Add or remove: the number or short code is not valid.</summary>
    public const string Invalid = "invalid";
}
