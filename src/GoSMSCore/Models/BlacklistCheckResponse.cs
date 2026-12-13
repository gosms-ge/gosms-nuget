using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GoSMSCore.Models;

/// <summary>Response of <see cref="IGoSmsClient.BlacklistCheckAsync"/>.</summary>
public class BlacklistCheckResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    /// <summary>One result per requested number, in request order.</summary>
    [JsonPropertyName("results")]
    public List<BlacklistCheckResult> Results { get; set; } = new List<BlacklistCheckResult>();
}

/// <summary>Blacklist status of one number.</summary>
public class BlacklistCheckResult
{
    /// <summary>The number exactly as it was sent.</summary>
    [JsonPropertyName("input")]
    public string Input { get; set; } = string.Empty;

    /// <summary>Normalized number; null when <see cref="Invalid"/> is true.</summary>
    [JsonPropertyName("number")]
    public string? Number { get; set; }

    /// <summary>True when sending to this number would be blocked by an opt-out.</summary>
    [JsonPropertyName("blocked")]
    public bool Blocked { get; set; }

    /// <summary>True when the input is not a valid phone number.</summary>
    [JsonPropertyName("invalid")]
    public bool Invalid { get; set; }
}
