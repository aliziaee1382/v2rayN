namespace ServiceLib.Handler;

public static class ConnectionHandler
{
    private static readonly string _tag = "ConnectionHandler";
    private static readonly SemaphoreSlim _ipInfoSemaphore = new(8, 8);
    private static readonly TimeSpan IpInfoAttemptTimeout = TimeSpan.FromSeconds(5);
    private static readonly long ProviderCooldownMs = 60_000;
    private static readonly ConcurrentDictionary<string, long> _providerCooldownUntilTicks = new(StringComparer.OrdinalIgnoreCase);

    // Ordered HTTPS GeoIP fallback endpoints; free HTTP-only endpoints (e.g. ip-api.com) are intentionally excluded.
    private static readonly string[] FallbackIpApiUrls =
    [
        "https://api.ip.sb/geoip",
        "https://ipwho.is/",
        "https://ipinfo.io/json",
        "https://api.country.is/",
        "https://free.freeipapi.com/api/json"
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
        var candidateUrls = OrderCandidateUrlsByHealth(
            BuildIpApiCandidateUrls(ConfigTextHandler.Config.SpeedTestItem.IPAPIUrl));
        if (candidateUrls.Count == 0)
        {
            return null;
        }

        await _ipInfoSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var client = new HttpClient(downloadHandle.Handler, disposeHandler: false)
            {
                Timeout = Timeout.InfiniteTimeSpan
            };

            foreach (var url in candidateUrls)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using var attemptCts = new CancellationTokenSource(IpInfoAttemptTimeout);
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, attemptCts.Token);

                    using var response = await client.GetAsync(url, HttpCompletionOption.ResponseContentRead, linkedCts.Token)
                        .ConfigureAwait(false);

                    var status = (int)response.StatusCode;
                    if (status == 429 || status == 403 || status >= 500)
                    {
                        MarkProviderCooldown(url);
                        continue;
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        continue;
                    }

                    var result = await response.Content.ReadAsStringAsync(linkedCts.Token).ConfigureAwait(false);
                    var parsed = TryParseIpInfoJson(result);
                    if (parsed != null)
                    {
                        return parsed;
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    // Try the next fallback endpoint on timeout or network error without spamming logs.
                }
            }

            return null;
        }
        finally
        {
            _ipInfoSemaphore.Release();
        }
    }

    public static IpInfoResult? TryParseIpInfoJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var ipInfo = JsonUtils.Deserialize<IPAPIInfo>(json);
        if (ipInfo == null)
        {
            return null;
        }

        var ip = ipInfo.ip ?? ipInfo.clientIp ?? ipInfo.ip_addr ?? ipInfo.ipAddress ?? ipInfo.query;
        var countryCode = ipInfo.country_code.NormalizeCountryCode()
            ?? ipInfo.countryCode.NormalizeCountryCode()
            ?? ipInfo.location?.country_code.NormalizeCountryCode()
            ?? ipInfo.country.NormalizeCountryCode()
            ?? ipInfo.location?.country.NormalizeCountryCode();

        if (countryCode == null)
        {
            return null;
        }

        return new IpInfoResult(countryCode, ip);
    }

    private static void MarkProviderCooldown(string url)
    {
        _providerCooldownUntilTicks[url] = Environment.TickCount64 + ProviderCooldownMs;
    }

    private static List<string> OrderCandidateUrlsByHealth(List<string> urls)
    {
        if (urls.Count <= 1 || _providerCooldownUntilTicks.IsEmpty)
        {
            return urls;
        }

        var now = Environment.TickCount64;
        var healthy = new List<string>(urls.Count);
        var cooledDown = new List<string>();

        foreach (var url in urls)
        {
            if (_providerCooldownUntilTicks.TryGetValue(url, out var until) && now < until)
            {
                cooledDown.Add(url);
            }
            else
            {
                healthy.Add(url);
            }
        }

        if (cooledDown.Count > 0)
        {
            healthy.AddRange(cooledDown);
        }

        return healthy;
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
