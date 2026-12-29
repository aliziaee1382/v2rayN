using System.Collections.Concurrent;
using Avalonia.Data.Converters;

namespace v2rayN.Desktop.Converters;

public class CountryFlagImageConverter : IValueConverter
{
    private static readonly ConcurrentDictionary<string, Bitmap?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isVisibilityCheck = string.Equals(parameter as string, "Visible", StringComparison.OrdinalIgnoreCase);
        var code = (value as string).ExtractCountryCode();
        if (code == null)
        {
            return isVisibilityCheck ? false : null;
        }

        var bitmap = _cache.GetOrAdd(code, static key =>
        {
            try
            {
                using var stream = CountryExtension.GetFlagImageStream(key);
                return stream != null ? new Bitmap(stream) : null;
            }
            catch
            {
                return null;
            }
        });

        return isVisibilityCheck ? bitmap != null : bitmap;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}
