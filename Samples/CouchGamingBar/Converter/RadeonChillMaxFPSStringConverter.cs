using System;
using Windows.UI.Xaml.Data;

namespace CouchGamingBar.Converter
{
    internal class RadeonChillMaxFPSStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return $"Peak FPS: {value}";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}
