using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UWP;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Xamarin.Forms;
using Xamarin.Forms.Platform.UWP;

[assembly: ExportRenderer(typeof(Xamarin.Forms.Button), typeof(MyButtonRenderer))]

namespace UWP
{
    class MyButtonRenderer : ButtonRenderer
    {
        private readonly Windows.UI.Core.CoreCursor OrigHandCursor = Window.Current.CoreWindow.PointerCursor;

        protected override void OnElementChanged(ElementChangedEventArgs<Xamarin.Forms.Button> e)
        {
            base.OnElementChanged(e);

            if (Control != null)
            {
                try
                {
                    Control.FontSize = Control.FontSize * 0.65;
                    Control.Template = Windows.UI.Xaml.Application.Current.Resources["DefaultButtonControlTemplate"] as Windows.UI.Xaml.Controls.ControlTemplate;
                    Control.PointerExited -= Control_PointerExited;
                    Control.PointerMoved -= Control_PointerMoved;
                    Control.PointerExited += Control_PointerExited;
                    Control.PointerMoved += Control_PointerMoved;
                    if (e.NewElement.ClassId != null && e.NewElement.ClassId.Length > 0)
                    {
                        ToolTip toolTip = new ToolTip();
                        toolTip.Content = e.NewElement.ClassId;
                        ToolTipService.SetToolTip(this, toolTip);
                    }
                }
                catch (Exception err)
                {

                }
            }

        }

        private void Control_PointerMoved(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            Windows.UI.Core.CoreCursor handCursor = new Windows.UI.Core.CoreCursor(Windows.UI.Core.CoreCursorType.Hand, 1);
            if (handCursor != null)
                Window.Current.CoreWindow.PointerCursor = handCursor;
        }

        private void Control_PointerExited(object sender, Windows.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            Windows.UI.Core.CoreCursor regularCursor = new Windows.UI.Core.CoreCursor(Windows.UI.Core.CoreCursorType.Arrow, 1);
            if (regularCursor != null)
                Window.Current.CoreWindow.PointerCursor = regularCursor;
        }
    }
}
