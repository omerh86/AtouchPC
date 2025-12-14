using LinphoneXamarin.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.Util
{

    public class FeatureButtonStatusImageConverter : IValueConverter, IMarkupExtension
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var result = value;
            switch ((FeatureButtonStatus)value)
            {
                case FeatureButtonStatus.FlashRed:
                    return "red_circle_blink.gif";
                case FeatureButtonStatus.Busy:
                    return "red.png";
                case FeatureButtonStatus.Idle:
                    return "green.png";
                default:
                    return "";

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
