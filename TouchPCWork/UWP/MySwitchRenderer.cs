using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UWP;
using Windows.UI;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Xamarin.Forms;
using Xamarin.Forms.Platform.UWP;

//[assembly: ExportRenderer(typeof(Switch), typeof(MySwitchRenderer))]

namespace UWP
{
    class MySwitchRenderer : SwitchRenderer
    {
        protected override void OnElementChanged(ElementChangedEventArgs<Switch> e)
        {
            base.OnElementChanged(e);

            if (Control != null)
            {
                try
                {
                    Control.HorizontalContentAlignment = Windows.UI.Xaml.HorizontalAlignment.Right;
                }
                catch (Exception err)
                {

                }
            }

        }



    }
}
