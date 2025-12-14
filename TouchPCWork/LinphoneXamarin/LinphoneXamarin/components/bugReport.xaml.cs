
using System;

using System.Linq;

using LinphoneXamarin.Services;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

using LinphoneXamarin.Util;

using Xamarin.Essentials;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text;
using LinphoneXamarin.Entities;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class BugReport : ContentPage
    {

        string logPath;
        string description;

        public BugReport()
        {
            InitializeComponent();

        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            var fs = MyFileSystem.Instance;
            var sd = SharedData.Instance;

            sd.isOverideBackBtn = false;

            LoginInfo login = fs.loadLoginCardential(Entities.CardentialState.TR87);
            LoginInfo user = fs.loadLoginCardential(Entities.CardentialState.Aeonix);

            description = BuildDescription(sd, fs, user, login);
            addLog(description);

            // Run log compression off the UI thread (fire-and-forget).
            _ = Task.Run(() => { logPath = fs.CompressATouchLogs(); });

            if (errLbl != null) errLbl.Text = string.Empty;
            titleEnrty?.Focus();
        }



        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            SharedData.Instance.isOverideBackBtn = true;
        }

        private MailValidation isMailContentValidate()
        {
            if (titleEnrty.Text == null || titleEnrty.Text == "")
                return MailValidation.NO_TITLE;
            if (logPath == null)
                return MailValidation.ATTACMENT_ERR;

            return MailValidation.VALID;
        }

        //private void openLogFolder(object sender, EventArgs e)
        //{
        //    try
        //    {
        //        Device.OpenUri(new Uri(MyFileSystem.Instance.ANX_LOG_PATH));
        //    }
        //    catch (Exception err)
        //    {
        //        addLog("error: " + err);
        //    }
        //}

        private async void openLogFolder(object sender, EventArgs e)
        {
#if WINDOWS_UWP
            try
            {
                var success = await Windows.System.Launcher.LaunchFolderPathAsync(MyFileSystem.Instance.ANX_ZIP_PATH);
                if (!success)
                    errLbl.Text = "failed to open logs folder";
            }
            catch (Exception err)
            {
                addLog("error: " + err);
            }
#endif
        }

        private void sendReport(object sender, EventArgs e)
        {
            try
            {

                var to = SharedData.Instance.problemReportEmailList;
                addLog($"recipients count: {to.Count}");
                var title = titleEnrty.Text;
                var mailDescription = logPath + "\n\nDescription:\n" + descriptionEntry.Text + "\n\n" + description;

                var mailValidation = isMailContentValidate();
                if (mailValidation == MailValidation.VALID)
                {
                    errLbl.Text = "loading";
                    errLbl.TextColor = Color.DimGray;
                    var message = new EmailMessage
                    {
                        To = to,
                        Subject = title,
                        Body = mailDescription
                    };

                    if (logPath != null)
                        message.Attachments = new List<EmailAttachment>() { new EmailAttachment(logPath, "zip") };

                    Email.ComposeAsync(message);
                    Navigation.PopAsync();
                }
                else
                {
                    errLbl.TextColor = Color.Red;
                    if (mailValidation == MailValidation.NO_TITLE)
                        errLbl.Text = "Title Is Missing";
                    if (mailValidation == MailValidation.ATTACMENT_ERR)
                        errLbl.Text = "Still Processing Log Files, Try Again Soon";
                }
            }
            catch (Exception ex)
            {
                addLog(ex.ToString());
                errLbl.Text = ex.ToString();
            }

        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "Bug_Report");
            Console.WriteLine($"omer56: {message}");
        }

        private string BuildDescription(SharedData sd, MyFileSystem fs, LoginInfo user, LoginInfo login)
        {
            var di = Plugin.DeviceInfo.CrossDeviceInfo.Current;
            var sb = new StringBuilder()
                .AppendLine($"A-touch Version: {sd.TouchVersion}")
                .AppendLine($"Platform: {di.Platform}")
                .AppendLine($"Device ID: {di.Id}")
                .AppendLine($"Phone manufacturer: {di.Manufacturer} , {di.Model}")
                .AppendLine($"OS version : {di.Version}");

            // If no user, return basic device/app info.
            if (user == null) return sb.ToString();

            sb.AppendLine($"Control Mode: {sd.isControlMode}")
              .AppendLine($"Phone ID: {fs.loadEP()}")
              .AppendLine($"User ID: {user.userName}")
              .AppendLine($"Tenant ID: {sd.tenantId}")
              .AppendLine($"Customer Name: {sd.customerName}")
              .AppendLine($"Server URL: {sd.serverUrl}")
              .AppendLine($"Aeonix version: {user.aeonixVersion}");

            try
            {
                sb.AppendLine($"Login sip Address: {login.sipAdresses.ElementAt(0).ip}:{login.sipAdresses.ElementAt(0).port}")
                .AppendLine($"EP sip Address: {user.sipAdresses.ElementAt(user.favoriteSipAdressIndex).ip}:{user.sipAdresses.ElementAt(user.favoriteSipAdressIndex).port}");

            }
            catch (Exception e)
            {
                addLog("favoriteSipAdressIndex: " + user.favoriteSipAdressIndex + ", err: " + e);
            }

            return sb.ToString();
        }

        enum MailValidation
        {
            VALID, NO_TITLE, ATTACMENT_ERR
        }


    }
}