using Avalonia.Data.Converters;

namespace v2rayN.Desktop.Converters;

public class DelayColorConverter : IValueConverter
{
    private static readonly IBrush FastFg = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
    private static readonly IBrush FastBg = new SolidColorBrush(Color.FromArgb(0x24, 0x10, 0xB9, 0x81));
    private static readonly IBrush FastBorder = new SolidColorBrush(Color.FromArgb(0x55, 0x10, 0xB9, 0x81));

    private static readonly IBrush MediumFg = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly IBrush MediumBg = new SolidColorBrush(Color.FromArgb(0x24, 0xF5, 0x9E, 0x0B));
    private static readonly IBrush MediumBorder = new SolidColorBrush(Color.FromArgb(0x55, 0xF5, 0x9E, 0x0B));

    private static readonly IBrush SlowOrFailFg = new SolidColorBrush(Color.FromRgb(0xF4, 0x3F, 0x5E));
    private static readonly IBrush SlowOrFailBg = new SolidColorBrush(Color.FromArgb(0x22, 0xF4, 0x3F, 0x5E));
    private static readonly IBrush SlowOrFailBorder = new SolidColorBrush(Color.FromArgb(0x50, 0xF4, 0x3F, 0x5E));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var raw = value?.ToString();
        var delay = raw.ToInt();
        var mode = parameter as string;

        if (string.Equals(mode, "Visible", StringComparison.OrdinalIgnoreCase))
        {
            return delay != 0;
        }

        if (delay == 0)
        {
            return mode switch
            {
                "Background" or "Border" => Brushes.Transparent,
                _ => SlowOrFailFg
            };
        }

        var (fg, bg, border) = delay switch
        {
            < 0 => (SlowOrFailFg, SlowOrFailBg, SlowOrFailBorder),
            <= 260 => (FastFg, FastBg, FastBorder),
            <= 600 => (MediumFg, MediumBg, MediumBorder),
            _ => (SlowOrFailFg, SlowOrFailBg, SlowOrFailBorder)
        };

        return mode switch
        {
            "Background" => bg,
            "Border" => border,
            _ => fg
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}
