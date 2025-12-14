using LinphoneXamarin.Util;
using UWP;
using Windows.UI;
using Windows.UI.Text.Core;
using Windows.UI.Xaml;
using Xamarin.Forms;
using Xamarin.Forms.Platform.UWP;


[assembly: ExportRenderer(typeof(Entry), typeof(MyEntryRenderer))]

namespace UWP
{
    class MyEntryRenderer : EntryRenderer
    {
        protected override void OnElementChanged(ElementChangedEventArgs<Entry> e)
        {
            base.OnElementChanged(e);

            if (Control != null)
            {
                var transparent = new Windows.UI.Xaml.Media.SolidColorBrush(Colors.Transparent);
                Control.Background = transparent;
                Control.FontSize = Control.FontSize * 0.85;
                Control.BorderBrush.Opacity = 0;

                Control.BorderThickness = new Windows.UI.Xaml.Thickness(0);
                Control.Padding = new Windows.UI.Xaml.Thickness(7);

                Control.VerticalAlignment = VerticalAlignment.Center;
              //  Control.FlowDirection = CoreTextServicesManager.GetForCurrentView().InputLanguage.LayoutDirection.ToString().ToLower().IndexOf("rtl") > -1 ? Windows.UI.Xaml.FlowDirection.RightToLeft : Windows.UI.Xaml.FlowDirection.LeftToRight;

            }
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "MyEntryRenderer");
        }
    }
}
