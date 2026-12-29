using System.Collections.Concurrent;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace v2rayN.Converters;

public class CountryFlagImageConverter : IValueConverter
{
    private static readonly ConcurrentDictionary<string, ImageSource?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isVisibilityCheck = string.Equals(parameter as string, "Visible", StringComparison.OrdinalIgnoreCase);
        var code = (value as string).ExtractCountryCode();
        if (code == null)
        {
            return isVisibilityCheck ? Visibility.Collapsed : null;
        }

        var image = _cache.GetOrAdd(code, static key =>
        {
            try
            {
                using var stream = CountryExtension.GetFlagImageStream(key);
                if (stream == null)
                {
                    return null;
                }

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = stream;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        });

        return isVisibilityCheck ? (image != null ? Visibility.Visible : Visibility.Collapsed) : image;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}
