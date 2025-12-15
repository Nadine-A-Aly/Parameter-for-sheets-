using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;

namespace RevitAddIn1.Views.Converters
{
    public class StatusColorConverter : MarkupExtension, IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 2) return Colors.Gray;

            bool isProcessing = values[0] is bool processing && processing;
            bool isFileLoaded = values[1] is bool loaded && loaded;

            if (isProcessing)
            {
                return Colors.Orange; // Processing
            }
            else if (isFileLoaded)
            {
                return Colors.LimeGreen; // Ready
            }
            else
            {
                return Colors.Gray; // Idle
            }
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return this;
        }
    }
}