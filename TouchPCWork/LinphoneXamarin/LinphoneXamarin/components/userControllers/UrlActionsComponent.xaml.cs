using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using Microsoft.AppCenter.Analytics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components.userControllers
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class UrlActionsComponent : ContentView
    {
        public static readonly BindableProperty ActionsComponentTappedCommandProperty =
BindableProperty.Create("ActionsComponentTappedCommand", typeof(ICommand), typeof(UrlActionsComponent), null);

        public SpeedDial urlSpeedDial { set; get; }
        private Command command;
        public ICommand ActionsComponentTappedCommand
        {
            get { return (ICommand)GetValue(ActionsComponentTappedCommandProperty); }
            set { SetValue(ActionsComponentTappedCommandProperty, value); }
        }
        public static void Execute(ICommand command, object val)
        {
            if (command == null) return;
            if (command.CanExecute(null))
            {
                command.Execute(val);
            }
        }

        public UrlActionsComponent()
        {
            InitializeComponent();

            copyLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => OnCopyTapped()),
            });
            shareLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => OnShareTapped()),
            });
            openLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => OnOpenTapped()),
            });
        }

        public void OnCopyTapped()
        {
            actionTapped(UrlAction.COPY);
        }

        public void OnShareTapped()
        {
            actionTapped(UrlAction.SHARE);
        }

        public void OnOpenTapped()
        {
            actionTapped(UrlAction.OPEN);
        }

        private void actionTapped(UrlAction urlAction)
        {
            Execute(ActionsComponentTappedCommand, urlAction);
            onUrlActionSelected(urlAction);
        }

        void onUrlActionSelected(UrlAction urlAction)
        {

            var url = urlSpeedDial.Number;
            switch (urlAction)
            {
                case UrlAction.COPY:
                    Clipboard.SetTextAsync(url);
                    break;
                case UrlAction.SHARE:
                    // sendMail("Aeonix Collaboration Ad-Hoc meeting is starting now", $"{ContactService.Instance.myContact.displayName} is inviting you to a scheduled Zoom meeting\n\nJoin Zoom Meeting\n {url}");
                    ShareUri(url);
                    break;
                case UrlAction.OPEN:
                    // OpenBrowser(url);
                    getJoinUrl(url);
                    break;
            }

        }

        public async Task ShareUri(string uri)
        {
            await Share.RequestAsync(new ShareTextRequest
            {
                Uri = uri,
                Subject = $"{ContactService.Instance.myContact.displayName} is inviting you to a scheduled Zoom meeting\nJoin Zoom Meeting",
                Title = "Aeonix Collaboration Ad-Hoc meeting is starting now"
            }); ;
        }

        private void sendMail(string title, string body)
        {
            var message = new EmailMessage
            {
                To = new List<string>() { "" },
                Subject = title,
                Body = body,
                BodyFormat = EmailBodyFormat.PlainText,

            };
            Email.ComposeAsync(message);
        }

        private async Task getJoinUrl(string url)
        {
            try
            {
                Analytics.TrackEvent("start collaboration", null);
                HttpClient client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(6);
                try
                {
                    //  var pass = System.Net.WebUtility.UrlEncode(MyFileSystem.Instance.loadLoginCardential(CardentialState.TR87).password);
                    //  addLog($"decoded password is:  {pass}");
                    var pass = MyFileSystem.Instance.loadLoginCardential(CardentialState.TR87).password;
                    client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"{pass}");
                   // client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(pass);
                }
                catch (Exception err1)
                {
                    addLog(err1.ToString());
                    await Browser.OpenAsync(new Uri(url), BrowserLaunchMode.SystemPreferred);
                    return;
                }

                var splitedurl = url.Split("join/");
                var newUrl = splitedurl[0] + "join/";
                StringContent content = new StringContent(splitedurl[splitedurl.Length - 1]);
                addLog($"newUrl: {newUrl}");
                HttpResponseMessage response = await client.PostAsync(newUrl, content);
                var s = await response.Content.ReadAsStringAsync();
                addLog($"response content is: {s}");
                if (response.IsSuccessStatusCode)
                    await Browser.OpenAsync(new Uri(s), BrowserLaunchMode.SystemPreferred);
                else
                    await Browser.OpenAsync(new Uri(url), BrowserLaunchMode.SystemPreferred);

            }
            catch (Exception ex)
            {
                addLog(ex.ToString());
                // An unexpected error occured. No browser may be installed on the device.
            }
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "UrlActionsComponent");
        }

        private async Task OpenBrowser(string url)
        {
            try
            {
                var splitedurl = url.Split('/');
                var md5 = MD5Hash(splitedurl[splitedurl.Length - 1]);
                var newUrl = $"{url}?action={md5}";
                await Browser.OpenAsync(new Uri(newUrl), BrowserLaunchMode.SystemPreferred);
            }
            catch (Exception ex)
            {
                // An unexpected error occured. No browser may be installed on the device.
            }
        }
        private string MD5Hash(string text)
        {
            MD5 md5 = new MD5CryptoServiceProvider();

            //compute hash from the bytes of text  
            md5.ComputeHash(ASCIIEncoding.ASCII.GetBytes(text));

            //get hash result after compute it  
            byte[] result = md5.Hash;

            StringBuilder strBuilder = new StringBuilder();
            for (int i = 0; i < result.Length; i++)
            {
                //change it into 2 hexadecimal digits  
                //for each byte  
                strBuilder.Append(result[i].ToString("x2"));
            }

            return strBuilder.ToString();
        }

    }
}