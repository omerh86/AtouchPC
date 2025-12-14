using LinphoneXamarin.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.Util
{

    public class CallLogDisplayNameColorConverter : IValueConverter, IMarkupExtension
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var result = value;
            switch ((CallDirection)value)
            {

                case CallDirection.Missed:
                    if (Application.Current.RequestedTheme == OSAppTheme.Dark)
                        return Color.FromHex("#FF4C4C");
                    else
                        return Color.FromHex("#D40000");
                default:
                    if (Application.Current.RequestedTheme == OSAppTheme.Dark)
                        return Color.White;
                    else
                        return Color.FromHex("#102347");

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
