using LinphoneXamarin.Entities;
using LinphoneXamarin.EsfUtil;
using LinphoneXamarin.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using ZXing;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class scannerPage : ContentPage
    {
        public scannerPage()
        {
            InitializeComponent();
        }

        private void OnManualLink(object sender, EventArgs e)
        {
            doAutoRegistration(linkEntry.Text);

        }

        public void scanView_OnScanResult(Result result)
        {
            Device.BeginInvokeOnMainThread(async () =>
            {
                doAutoRegistration(result?.Text);
            });
        }
        private void doAutoRegistration(string link)
        {
            LoginService ls = LoginService.Instance;
            try
            {
                var alh = new AppLinkHelper();

                var loginInfo = alh.onScan(link);
                if (alh.isValid(loginInfo))
                {
                    ls.autoRegister = true;
                    ls.saveTr87Cardential(loginInfo);
                    Navigation.PopAsync(false);
                }
                else
                    DisplayAlert("", "The barcode is not valid!", "OK");

            }
            catch (Exception e)
            {
                DisplayAlert("", "The barcode is not valid!", "OK");
            }
        }
    }
}
