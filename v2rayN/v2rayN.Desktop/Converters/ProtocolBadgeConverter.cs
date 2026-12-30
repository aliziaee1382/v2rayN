using Avalonia.Data.Converters;

namespace v2rayN.Desktop.Converters;

public class ProtocolBadgeConverter : IValueConverter
{
    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Violet = (
        new SolidColorBrush(Color.FromRgb(0xA8, 0x55, 0xF7)),
        new SolidColorBrush(Color.FromArgb(0x24, 0xA8, 0x55, 0xF7)),
        new SolidColorBrush(Color.FromArgb(0x52, 0xA8, 0x55, 0xF7)));

    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Cyan = (
        new SolidColorBrush(Color.FromRgb(0x06, 0xB6, 0xD4)),
        new SolidColorBrush(Color.FromArgb(0x24, 0x06, 0xB6, 0xD4)),
        new SolidColorBrush(Color.FromArgb(0x52, 0x06, 0xB6, 0xD4)));

    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Blue = (
        new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6)),
        new SolidColorBrush(Color.FromArgb(0x24, 0x3B, 0x82, 0xF6)),
        new SolidColorBrush(Color.FromArgb(0x52, 0x3B, 0x82, 0xF6)));

    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Amber = (
        new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)),
        new SolidColorBrush(Color.FromArgb(0x24, 0xF5, 0x9E, 0x0B)),
        new SolidColorBrush(Color.FromArgb(0x52, 0xF5, 0x9E, 0x0B)));

    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Emerald = (
        new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81)),
        new SolidColorBrush(Color.FromArgb(0x24, 0x10, 0xB9, 0x81)),
        new SolidColorBrush(Color.FromArgb(0x52, 0x10, 0xB9, 0x81)));

    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Pink = (
        new SolidColorBrush(Color.FromRgb(0xEC, 0x48, 0x99)),
        new SolidColorBrush(Color.FromArgb(0x24, 0xEC, 0x48, 0x99)),
        new SolidColorBrush(Color.FromArgb(0x52, 0xEC, 0x48, 0x99)));

    private static readonly (IBrush Fg, IBrush Bg, IBrush Border) Slate = (
        new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
        new SolidColorBrush(Color.FromArgb(0x24, 0x64, 0x74, 0x8B)),
        new SolidColorBrush(Color.FromArgb(0x48, 0x64, 0x74, 0x8B)));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var palette = value is EConfigType ct
            ? ct switch
            {
                EConfigType.VLESS => Violet,
                EConfigType.Hysteria2 or EConfigType.TUIC or EConfigType.Anytls or EConfigType.Naive => Cyan,
                EConfigType.VMess or EConfigType.Shadowsocks => Blue,
                EConfigType.Trojan => Amber,
                EConfigType.WireGuard or EConfigType.MASQUE => Emerald,
                EConfigType.PolicyGroup or EConfigType.ProxyChain => Pink,
                _ => Slate
            }
            : Slate;

        return (parameter as string) switch
        {
            "Background" => palette.Bg,
            "Border" => palette.Border,
            _ => palette.Fg
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}
