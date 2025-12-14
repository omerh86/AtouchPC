using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UWP;
using Windows.UI;
using Windows.UI.Text.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Xamarin.Forms;
using Xamarin.Forms.Platform.UWP;

[assembly: ExportRenderer(typeof(Editor), typeof(MyEditorRenderer))]

namespace UWP
{
    class MyEditorRenderer : EditorRenderer
    {
        protected override void OnElementChanged(ElementChangedEventArgs<Editor> e)
        {
            base.OnElementChanged(e);

            if (Control != null)
            {
                var transparent = new Windows.UI.Xaml.Media.SolidColorBrush(Colors.Transparent);
                Control.Background = transparent;
                Control.FlowDirection = CoreTextServicesManager.GetForCurrentView().InputLanguage.LayoutDirection.ToString().ToLower().IndexOf("rtl") > -1 ? Windows.UI.Xaml.FlowDirection.RightToLeft : Windows.UI.Xaml.FlowDirection.LeftToRight;
                CoreTextServicesManager.GetForCurrentView().InputLanguageChanged -= onInputLanguageChanged;
                CoreTextServicesManager.GetForCurrentView().InputLanguageChanged += onInputLanguageChanged;
                Control.BorderThickness = new Windows.UI.Xaml.Thickness(0);
                // Control.AcceptsReturn = false;
                //  Control.CharacterReceived -= CharacterReceived;
                //  Control.CharacterReceived += CharacterReceived;
            }
        }

        private void CharacterReceived(UIElement text, CharacterReceivedRoutedEventArgs args)
        {
            addLog($"CharacterReceived: {args.Character.ToString()}, {args.OriginalSource}");
        }

        void onInputLanguageChanged(CoreTextServicesManager i, Object Object)
        {
            try
            {
                addLog("onInputLanguageChanged");
                Control.FlowDirection = i.InputLanguage.LayoutDirection.ToString().ToLower().IndexOf("rtl") > -1 ? Windows.UI.Xaml.FlowDirection.RightToLeft : Windows.UI.Xaml.FlowDirection.LeftToRight;
            }
            catch (Exception e)
            {

            }

        }
        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "MyEditorRenderer");
        }


    }
}
