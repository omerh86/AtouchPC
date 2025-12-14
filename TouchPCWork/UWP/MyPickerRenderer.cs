using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UWP;
using Windows.UI;
using Windows.UI.Text;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;

using Xamarin.Forms.Platform.UWP;

[assembly: ExportRenderer(typeof(Xamarin.Forms.Picker), typeof(MyPickerRenderer))]

namespace UWP
{
    class MyPickerRenderer : PickerRenderer
    {
        Brush normal;
        protected override void OnElementChanged(ElementChangedEventArgs<Xamarin.Forms.Picker> e)
        {
            base.OnElementChanged(e);
            normal = new SolidColorBrush(new Windows.UI.Color() { R = 114, B = 142, G = 192 });
            if (Control != null)
            {
                Control.FontSize = Control.FontSize * 0.5;
                Control.BorderBrush = normal;
               
            }

        }



    }
}
