namespace ServiceLib.Models.Dto;

public partial class ProfileItemModel : ReactiveObject
{
    public bool IsActive { get; set; }
    public string IndexId { get; set; }
    public EConfigType ConfigType { get; set; }
    public string Remarks { get; set; }
    public string Address { get; set; }
    public int Port { get; set; }
    public string Network { get; set; }
    public string StreamSecurity { get; set; }
    public string Subid { get; set; }
    public string SubRemarks { get; set; }
    public int Sort { get; set; }

    [Reactive]
    public partial int Delay { get; set; }

    public decimal Speed { get; set; }

    [Reactive]
    public partial string DelayVal { get; set; }

    [Reactive]
    public partial string SpeedVal { get; set; }

    private string _ipInfo = string.Empty;
    private string _countryCode = string.Empty;
    private string _countryFlag = string.Empty;

    public string IpInfo
    {
        get => _ipInfo;
        set
        {
            var normalized = value ?? string.Empty;
            if (string.Equals(_ipInfo, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _ipInfo = normalized;
            this.RaisePropertyChanged();

            var code = normalized.ExtractCountryCode() ?? string.Empty;
            var codeChanged = !string.Equals(_countryCode, code, StringComparison.Ordinal);
            if (codeChanged)
            {
                _countryCode = code;
                this.RaisePropertyChanged(nameof(CountryCode));
            }

            var flag = code.CountryToEmoji() ?? string.Empty;
            if (!string.Equals(_countryFlag, flag, StringComparison.Ordinal))
            {
                _countryFlag = flag;
                this.RaisePropertyChanged(nameof(CountryFlag));
            }

            this.RaisePropertyChanged(nameof(CountryTooltip));
        }
    }

    [JsonIgnore]
    public string CountryCode => _countryCode;

    [JsonIgnore]
    public string CountryFlag => _countryFlag;

    [JsonIgnore]
    public string? CountryTooltip => _countryCode.Length > 0 ? _ipInfo : null;

    [Reactive]
    public partial string TodayUp { get; set; }

    [Reactive]
    public partial string TodayDown { get; set; }

    [Reactive]
    public partial string TotalUp { get; set; }

    [Reactive]
    public partial string TotalDown { get; set; }

    public string GetSummary()
    {
        var summary = $"[{ConfigType}] {Remarks}";
        if (!ConfigType.IsComplexType())
        {
            summary += $"({Address}:{Port})";
        }

        return summary;
    }
}
