namespace ServiceLib.Tests.Handler;

public class ConnectionHandlerFallbackTests
{
    [Test]
    public async Task BuildIpApiCandidateUrls_PutsPrimaryFirstAndDeduplicates()
    {
        var urls = ConnectionHandler.BuildIpApiCandidateUrls("https://api.ip.sb/geoip");

        await urls.Count.Should().BeEqualTo(5);
        await urls[0].Should().BeEqualTo("https://api.ip.sb/geoip");
    }

    [Test]
    public async Task BuildIpApiCandidateUrls_CustomPrimaryIncludedBeforeFallbacks()
    {
        var urls = ConnectionHandler.BuildIpApiCandidateUrls("https://example.com/geoip");

        await urls.Count.Should().BeEqualTo(6);
        await urls[0].Should().BeEqualTo("https://example.com/geoip");
        await urls[1].Should().BeEqualTo("https://api.ip.sb/geoip");
    }

    [Test]
    public async Task BuildIpApiCandidateUrls_NullPrimaryStillReturnsFallbacks()
    {
        var urls = ConnectionHandler.BuildIpApiCandidateUrls(null);

        await urls.Count.Should().BeEqualTo(5);
        await urls[0].Should().BeEqualTo("https://api.ip.sb/geoip");
    }

    [Test]
    public async Task TryParseIpInfoJson_HandlesAllProviderSchemasAndFullNamePriority()
    {
        var ipSb = ConnectionHandler.TryParseIpInfoJson("""{"ip":"1.2.3.4","country_code":"IT","country":"Italy"}""");
        await ipSb.HasValue.Should().BeTrue();
        await ipSb!.Value.Country.Should().BeEqualTo("IT");
        await ipSb.Value.Ip.Should().BeEqualTo("1.2.3.4");

        var ipInfoIo = ConnectionHandler.TryParseIpInfoJson("""{"ip":"5.6.7.8","country":"AT"}""");
        await ipInfoIo.HasValue.Should().BeTrue();
        await ipInfoIo!.Value.Country.Should().BeEqualTo("AT");
        await ipInfoIo.Value.Ip.Should().BeEqualTo("5.6.7.8");

        var countryNameWithCode = ConnectionHandler.TryParseIpInfoJson("""{"query":"9.9.9.9","country":"Germany","countryCode":"DE"}""");
        await countryNameWithCode.HasValue.Should().BeTrue();
        await countryNameWithCode!.Value.Country.Should().BeEqualTo("DE");
        await countryNameWithCode.Value.Ip.Should().BeEqualTo("9.9.9.9");

        var freeIpApi = ConnectionHandler.TryParseIpInfoJson("""{"ipAddress":"8.8.4.4","countryCode":"BR","countryName":"Brazil"}""");
        await freeIpApi.HasValue.Should().BeTrue();
        await freeIpApi!.Value.Country.Should().BeEqualTo("BR");
        await freeIpApi.Value.Ip.Should().BeEqualTo("8.8.4.4");

        var failed = ConnectionHandler.TryParseIpInfoJson("""{"success":false,"message":"quota exceeded"}""");
        await failed.HasValue.Should().BeFalse();
    }
}
