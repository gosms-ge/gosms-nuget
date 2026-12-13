using System;
using System.Reflection;

namespace GoSMSCore;

/// <summary>
/// The User-Agent the SDK sends with every request, e.g. <c>gosms-dotnet/6.3.0 dotnet/8.0.11</c>.
/// </summary>
public static class SdkUserAgent
{
    /// <summary>
    /// Version of this SDK, read from the assembly. The release workflow bumps
    /// <c>&lt;Version&gt;</c> in GoSMSCore.csproj and builds the package from that commit, so the
    /// compiled AssemblyInformationalVersion is the published package version.
    /// </summary>
    public static string SdkVersion { get; } = ReadSdkVersion();

    /// <summary>The full User-Agent value: <c>gosms-dotnet/&lt;sdk version&gt; dotnet/&lt;runtime version&gt;</c>.</summary>
    public static string Value { get; } = $"gosms-dotnet/{SdkVersion} dotnet/{Environment.Version}";

    private static string ReadSdkVersion()
    {
        var assembly = typeof(SdkUserAgent).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrEmpty(informational))
        {
            // The .NET SDK appends "+<commit sha>" (SourceLink); keep only the package version.
            var plus = informational!.IndexOf('+');
            return plus >= 0 ? informational.Substring(0, plus) : informational;
        }

        var version = assembly.GetName().Version;
        return version != null ? $"{version.Major}.{version.Minor}.{version.Build}" : "unknown";
    }
}
