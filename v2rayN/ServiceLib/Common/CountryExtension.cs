using System.Text.RegularExpressions;

namespace ServiceLib.Common;

/// <summary>
/// Extension methods for country code utilities
/// </summary>
public static partial class CountryExtension
{
    private const int RegionalIndicatorOffset = 0x1F1E6;

    [GeneratedRegex(@"\(([A-Za-z]{2})\)")]
    private static partial Regex CountryCodeInParensRegex();

    /// <summary>
    /// Converts an ISO 3166-1 alpha-2 country code to its Unicode flag emoji.
    /// Example: "US" -> "🇺🇸", "BR" -> "🇧🇷", "IR" -> "🇮🇷"
    /// </summary>
    public static string? CountryToEmoji(this string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return null;
        }

        var trimmed = countryCode.Trim().ToUpperInvariant();
        if (trimmed.Length != 2
            || trimmed[0] < 'A' || trimmed[0] > 'Z'
            || trimmed[1] < 'A' || trimmed[1] > 'Z')
        {
            return null;
        }

        return string.Concat(
            char.ConvertFromUtf32(RegionalIndicatorOffset + (trimmed[0] - 'A')),
            char.ConvertFromUtf32(RegionalIndicatorOffset + (trimmed[1] - 'A')));
    }

    /// <summary>
    /// Extracts a 2-letter ISO country code from an IpInfo string (e.g. "🇩🇪(DE) 1.2.3.4" or "(BR) 104.25.217.198").
    /// </summary>
    public static string? ExtractCountryCode(this string? ipInfo)
    {
        if (string.IsNullOrWhiteSpace(ipInfo))
        {
            return null;
        }

        var match = CountryCodeInParensRegex().Match(ipInfo);
        if (match.Success)
        {
            return match.Groups[1].Value.ToUpperInvariant();
        }

        var trimmed = ipInfo.Trim();
        if (trimmed.Length == 2
            && char.IsAsciiLetter(trimmed[0])
            && char.IsAsciiLetter(trimmed[1]))
        {
            return trimmed.ToUpperInvariant();
        }

        return null;
    }

    /// <summary>
    /// Converts an IpInfo string to its country flag emoji based on the real exit IP country code.
    /// </summary>
    public static string? ToCountryFlag(this string? ipInfo)
    {
        return ipInfo.ExtractCountryCode().CountryToEmoji();
    }
}
