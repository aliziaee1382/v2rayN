namespace ServiceLib.Tests.Handler;

public class ConnectionHandlerFallbackTests
{
    [Test]
    public async Task BuildIpApiCandidateUrls_PutsPrimaryFirstAndDeduplicates()
    {
        var urls = ConnectionHandler.BuildIpApiCandidateUrls("https://api.ip.sb/geoip");

        await urls.Count.Should().BeEqualTo(4);
        await urls[0].Should().BeEqualTo("https://api.ip.sb/geoip");
    }

    [Test]
    public async Task BuildIpApiCandidateUrls_CustomPrimaryIncludedBeforeFallbacks()
    {
        var urls = ConnectionHandler.BuildIpApiCandidateUrls("https://example.com/geoip");

        await urls.Count.Should().BeEqualTo(5);
        await urls[0].Should().BeEqualTo("https://example.com/geoip");
        await urls[1].Should().BeEqualTo("https://api.ip.sb/geoip");
    }

    [Test]
    public async Task BuildIpApiCandidateUrls_NullPrimaryStillReturnsFallbacks()
    {
        var urls = ConnectionHandler.BuildIpApiCandidateUrls(null);

        await urls.Count.Should().BeEqualTo(4);
        await urls[0].Should().BeEqualTo("https://api.ip.sb/geoip");
    }
}
