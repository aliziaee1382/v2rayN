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
        await "uk".CountryToEmoji().Should().BeEqualTo("🇬🇧");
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
        await "(uk) 1.2.3.4".ExtractCountryCode().Should().BeEqualTo("GB");
        await "NL".ExtractCountryCode().Should().BeEqualTo("NL");
        await "(unknown) 1.2.3.4".ExtractCountryCode().Should().BeNull();
        await "none".ExtractCountryCode().Should().BeNull();
        await "Skip test".ExtractCountryCode().Should().BeNull();
        await "".ExtractCountryCode().Should().BeNull();
    }

    [Test]
    public async Task ToCountryFlag_ExtractsAndConvertsFromRealIpInfo()
    {
        await "(BR) 104.25.217.198".ToCountryFlag().Should().BeEqualTo("🇧🇷");
        await "🇩🇪(DE) 45.135.235.24".ToCountryFlag().Should().BeEqualTo("🇩🇪");
        await "(unknown) 1.2.3.4".ToCountryFlag().Should().BeNull();
    }

    [Test]
    public async Task GetFlagImageStream_EmbeddedFlags_ReturnValidPngStream()
    {
        string[] codes = ["IR", "IT", "AT", "BR", "DE", "US", "GB", "UK", "(IT) 1.2.3.4"];
        foreach (var code in codes)
        {
            using var stream = CountryExtension.GetFlagImageStream(code);
            await (stream != null).Should().BeTrue();
            var header = new byte[4];
            var read = await stream!.ReadAsync(header.AsMemory(0, 4));
            await read.Should().BeEqualTo(4);
            // PNG signature: 89 50 4E 47
            await header[0].Should().BeEqualTo((byte)0x89);
            await header[1].Should().BeEqualTo((byte)0x50);
            await header[2].Should().BeEqualTo((byte)0x4E);
            await header[3].Should().BeEqualTo((byte)0x47);
        }

        await (CountryExtension.GetFlagImageStream("unknown") == null).Should().BeTrue();
        await (CountryExtension.GetFlagImageStream(null) == null).Should().BeTrue();
    }

    [Test]
    public async Task ProfileItemModel_SettingIpInfo_AutomaticallySyncsCountryFields()
    {
        var model = new ProfileItemModel();
        var changedProps = new List<string?>();
        model.PropertyChanged += (_, e) => changedProps.Add(e.PropertyName);

        model.IpInfo = "(IT) 93.184.216.34";

        await model.CountryCode.Should().BeEqualTo("IT");
        await model.CountryFlag.Should().BeEqualTo("🇮🇹");
        await model.CountryTooltip.Should().BeEqualTo("(IT) 93.184.216.34");
        await changedProps.Contains(nameof(ProfileItemModel.CountryCode)).Should().BeTrue();
        await changedProps.Contains(nameof(ProfileItemModel.CountryFlag)).Should().BeTrue();

        model.IpInfo = "Skip test";

        await model.CountryCode.Should().BeEqualTo(string.Empty);
        await model.CountryFlag.Should().BeEqualTo(string.Empty);
        await model.CountryTooltip.Should().BeNull();
    }
}
