namespace ServiceLib.Handler;

public static class ConnectionHandler
{
    private static readonly string _tag = "ConnectionHandler";
    private static readonly SemaphoreSlim _ipInfoSemaphore = new(4, 4);

    // Ordered HTTPS GeoIP fallback endpoints; free HTTP-only endpoints (e.g. ip-api.com) are intentionally excluded.
    private static readonly string[] FallbackIpApiUrls =
    [
        "https://api.ip.sb/geoip",
        "https://ipwho.is/",
        "https://ipinfo.io/json",
        "https://api.country.is/"
    ];

    /// <summary>
    /// Runs ping and IP checks.
    /// </summary>
    public static async Task<AvailabilityCheckResult> RunAvailabilityCheck()
    {
        var time = await GetRealPingTimeInfo();
        var ip = time > 0 ? await GetIPInfo() : Global.None;

        return new AvailabilityCheckResult(time, ip);
    }

    /// <summary>
    /// Gets IP information using the default local proxy.
    /// </summary>
    private static async Task<string?> GetIPInfo()
    {
        using var downloadHandle = new DownloadService
        {
            Handler = HttpClientHelper.CreateSocketsHttpHandler(true, new(), ConfigTextHandler.GetLocalPort()),
            DisposeHandler = true,
        };
        var ipInfo = await GetIPInfo(downloadHandle);
        return ipInfo?.ToString() ?? Global.None;
    }

    /// <summary>
    /// Measures real ping time using configured test URL.
    /// </summary>
    private static async Task<int> GetRealPingTimeInfo()
    {
        var responseTime = -1;
        try
        {
            for (var i = 0; i < 2; i++)
            {
                responseTime = await GetRealPingTime(true);
                if (responseTime > 0)
                {
                    break;
                }
                await Task.Delay(500);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            return -1;
        }
        return responseTime;
    }

    /// <summary>
    /// Measures response time by sending HTTP requests through proxy.
    /// </summary>
    public static async Task<int> GetRealPingTime(bool useProxy, CancellationToken cancellationToken = default)
    {
        var responseTime = -1;
        try
        {
            int? proxyPort = useProxy ? ConfigTextHandler.GetLocalPort() : null;
            using var client = HttpClientHelper.Instance.GetHttpClient(useProxy, proxyPort);
            responseTime = await GetRealPingTime(client, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // Ignore
        }
        return responseTime;
    }

    public static async Task<int> GetRealPingTime(HttpClient client, CancellationToken cancellationToken = default)
    {
        var url = ConfigTextHandler.Config.SpeedTestItem.SpeedPingTestUrl;
        var responseTime = -1;
        try
        {
            using var timeoutCts = new CancellationTokenSource();
            timeoutCts.CancelAfter(Global.LocalFetch);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            var linkedToken = linkedCts.Token;

            List<int> oneTime = [];
            for (var i = 0; i < 2; i++)
            {
                var timer = Stopwatch.StartNew();
                await client.GetAsync(url, linkedToken).ConfigureAwait(false);
                timer.Stop();
                oneTime.Add((int)timer.Elapsed.TotalMilliseconds);
                await Task.Delay(100, linkedToken);
            }
            responseTime = oneTime.Where(x => x > 0).OrderBy(x => x).FirstOrDefault();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // Ignore
        }
        return responseTime;
    }

    public static async Task<IpInfoResult?> GetIPInfo(DownloadService downloadHandle, CancellationToken cancellationToken = default)
    {
        var candidateUrls = BuildIpApiCandidateUrls(ConfigTextHandler.Config.SpeedTestItem.IPAPIUrl);
        if (candidateUrls.Count == 0)
        {
            return null;
        }

        await _ipInfoSemaphore.WaitAsync(cancellationToken);
        try
        {
            foreach (var url in candidateUrls)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var result = await downloadHandle.TryDownloadString(url, cancellationToken);
                    if (string.IsNullOrWhiteSpace(result))
                    {
                        continue;
                    }

                    var ipInfo = JsonUtils.Deserialize<IPAPIInfo>(result);
                    if (ipInfo == null)
                    {
                        continue;
                    }

                    var ip = ipInfo.ip ?? ipInfo.clientIp ?? ipInfo.ip_addr ?? ipInfo.query;
                    var rawCountry = ipInfo.country_code
                        ?? ipInfo.country
                        ?? ipInfo.countryCode
                        ?? ipInfo.location?.country_code
                        ?? ipInfo.location?.country;

                    var countryCode = rawCountry.ExtractCountryCode();
                    if (countryCode == null)
                    {
                        continue;
                    }

                    return new IpInfoResult(countryCode, ip);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    // Try the next fallback endpoint on error or rate-limit.
                }
            }

            return null;
        }
        finally
        {
            _ipInfoSemaphore.Release();
        }
    }

    public static List<string> BuildIpApiCandidateUrls(string? primaryUrl)
    {
        var urls = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(primaryUrl))
        {
            var trimmed = primaryUrl.Trim();
            if (seen.Add(trimmed))
            {
                urls.Add(trimmed);
            }
        }

        foreach (var fallback in FallbackIpApiUrls)
        {
            if (seen.Add(fallback))
            {
                urls.Add(fallback);
            }
        }

        return urls;
    }
}
