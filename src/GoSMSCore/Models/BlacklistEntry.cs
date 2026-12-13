using System;
using System.Text.Json.Serialization;

namespace GoSMSCore.Models;

/// <summary>A number to add to or remove from the blacklist.</summary>
public class BlacklistEntry
{
    /// <summary>Creates an entry.</summary>
    /// <param name="number">Phone number, e.g. <c>995555123456</c>.</param>
    /// <param name="destinationAddr">
    /// Short code (noSmsNumber) the opt-out applies to. Null means an organization-wide entry with no short code.
    /// </param>
    public BlacklistEntry(string number, string? destinationAddr = null)
    {
        Number = number ?? throw new ArgumentNullException(nameof(number));
        DestinationAddr = destinationAddr;
    }

    /// <summary>Phone number.</summary>
    [JsonPropertyName("number")]
    public string Number { get; set; }

    /// <summary>Short code the opt-out applies to; omitted from the request when null.</summary>
    [JsonPropertyName("destinationAddr")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DestinationAddr { get; set; }
}
