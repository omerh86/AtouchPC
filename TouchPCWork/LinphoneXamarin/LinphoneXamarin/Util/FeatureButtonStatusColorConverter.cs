using LinphoneXamarin.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.Util
{

    public class FeatureButtonStatusColorConverter : IValueConverter, IMarkupExtension
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var result = value;
            switch ((FeatureButtonStatus)value)
            {
                case FeatureButtonStatus.None:
                case FeatureButtonStatus.Inactive:
                    return Color.Transparent;
                case FeatureButtonStatus.Idle:
                    return Color.FromRgb(26, 184, 0);
                case FeatureButtonStatus.Busy:
                    return Color.Red;
                case FeatureButtonStatus.FlashRed:
                    return Color.Purple;
                default:
                    return Color.Red;

            }

        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
            //throw new NotImplementedException();
        }

        public object ProvideValue(IServiceProvider serviceProvider)
        {
            return this;
        }
    }
}
