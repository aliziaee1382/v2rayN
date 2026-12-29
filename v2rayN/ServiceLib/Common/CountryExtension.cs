using System.Text.RegularExpressions;

namespace ServiceLib.Common;

/// <summary>
/// Extension methods for country code and flag utilities.
/// </summary>
public static partial class CountryExtension
{
    private const int RegionalIndicatorOffset = 0x1F1E6;

    [GeneratedRegex(@"\(([A-Za-z]{2})\)")]
    private static partial Regex CountryCodeInParensRegex();

    /// <summary>
    /// Validates and normalizes a raw 2-letter ISO 3166-1 alpha-2 country code (e.g. "de" -> "DE", "uk" -> "GB").
    /// </summary>
    public static string? NormalizeCountryCode(this string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return null;
        }

        var trimmed = countryCode.Trim();
        if (trimmed.Length != 2
            || !char.IsAsciiLetter(trimmed[0])
            || !char.IsAsciiLetter(trimmed[1]))
        {
            return null;
        }

        var upper = trimmed.ToUpperInvariant();
        return upper == "UK" ? "GB" : upper;
    }

    /// <summary>
    /// Converts an ISO 3166-1 alpha-2 country code to its Unicode flag emoji.
    /// Example: "US" -> "🇺🇸", "BR" -> "🇧🇷", "IR" -> "🇮🇷"
    /// </summary>
    public static string? CountryToEmoji(this string? countryCode)
    {
        var normalized = countryCode.NormalizeCountryCode();
        if (normalized == null)
        {
            return null;
        }

        return string.Concat(
            char.ConvertFromUtf32(RegionalIndicatorOffset + (normalized[0] - 'A')),
            char.ConvertFromUtf32(RegionalIndicatorOffset + (normalized[1] - 'A')));
    }

    /// <summary>
    /// Extracts a 2-letter ISO country code from an IpInfo string (e.g. "🇩🇪(DE) 1.2.3.4" or "(BR) 104.25.217.198")
    /// or from a raw 2-letter code.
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
            return match.Groups[1].Value.NormalizeCountryCode();
        }

        return ipInfo.NormalizeCountryCode();
    }

    /// <summary>
    /// Converts an IpInfo string to its country flag emoji based on the real exit IP country code.
    /// </summary>
    public static string? ToCountryFlag(this string? ipInfo)
    {
        return ipInfo.ExtractCountryCode().CountryToEmoji();
    }

    /// <summary>
    /// Opens the embedded PNG flag stream for a 2-letter country code (or IpInfo string), or null if unavailable.
    /// </summary>
    public static Stream? GetFlagImageStream(string? countryOrIpInfo)
    {
        var code = countryOrIpInfo.ExtractCountryCode();
        if (code == null)
        {
            return null;
        }

        return typeof(CountryExtension).Assembly.GetManifestResourceStream($"Flags.{code.ToLowerInvariant()}.png");
    }
}
