namespace ServiceLib.Tests.Common;

public class CountryExtensionTests
{
    [Test]
    public async Task CountryToEmoji_ValidCodes_ReturnsFlagEmoji()
    {
        await "US".CountryToEmoji().Should().BeEqualTo("🇺🇸");
        await "br".CountryToEmoji().Should().BeEqualTo("🇧🇷");
        await "IR".CountryToEmoji().Should().BeEqualTo("🇮🇷");
        await "DE".CountryToEmoji().Should().BeEqualTo("🇩🇪");
    }

    [Test]
    public async Task CountryToEmoji_InvalidCodes_ReturnsNull()
    {
        await ((string?)null).CountryToEmoji().Should().BeNull();
        await "".CountryToEmoji().Should().BeNull();
        await "unknown".CountryToEmoji().Should().BeNull();
        await "1A".CountryToEmoji().Should().BeNull();
    }

    [Test]
    public async Task ExtractCountryCode_ParsesIpInfoFormats()
    {
        await "🇩🇪(DE) 1.2.3.4".ExtractCountryCode().Should().BeEqualTo("DE");
        await "(br) 104.25.217.198".ExtractCountryCode().Should().BeEqualTo("BR");
        await "NL".ExtractCountryCode().Should().BeEqualTo("NL");
        await "(unknown) 1.2.3.4".ExtractCountryCode().Should().BeNull();
        await "none".ExtractCountryCode().Should().BeNull();
        await "".ExtractCountryCode().Should().BeNull();
    }

    [Test]
    public async Task ToCountryFlag_ExtractsAndConvertsFromRealIpInfo()
    {
        await "(BR) 104.25.217.198".ToCountryFlag().Should().BeEqualTo("🇧🇷");
        await "🇩🇪(DE) 45.135.235.24".ToCountryFlag().Should().BeEqualTo("🇩🇪");
        await "(unknown) 1.2.3.4".ToCountryFlag().Should().BeNull();
    }
}
