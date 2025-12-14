using System;
using System.Threading;

using Xamarin.Forms;
using LinphoneXamarin.components;

using Linphone;
using LinphoneXamarin.Util;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using Microsoft.AppCenter;
using Microsoft.AppCenter.Analytics;
using Microsoft.AppCenter.Crashes;
using System.Collections.Generic;
using System.Threading.Tasks;
using Device = Xamarin.Forms.Device;
using Xamarin.Forms.Xaml;



#if __IOS__
using LinphoneXamarin.MyCallKit;
#endif
[assembly: XamlCompilation(XamlCompilationOptions.Compile)]
namespace LinphoneXamarin
{

    public partial class App : Application, LoginRegistrationListener, MyInfoProccessListener
    {
        public Core LinphoneCore { get; set; }
        public bool isForeground { get; set; }
        public App(string rc_path = null)
        {
            LinphoneWrapper.setNativeLogHandler();
            LinphoneCore = LinphoneBase.Instance.linphoneCore;
            Plugin.LocalNotifications.CrossLocalNotifications.Current.Cancel(101);
            settingsHandler();
            initCrashes();
            SharedData.Instance.isOverideBackBtn = true;
            SetLaunchOnLogin_UWP_Async(true);
            AeonixInfoService.Instance.myInfoProccessListener = this;
            if (isLogedIn())
            {
                loadData();
                if (LoginService.Instance.registrationProcess.CurrentState != MyRegistrationState.AfterAeonix)
                    LoginService.Instance.register(RegisterCommands.StartAll);
                goToRootPage();
            }
            else
                goToLoginPage();

            Application.Current.RequestedThemeChanged += (s, a) =>
            {
                addLog($"ThemeChanged!");
                // Application.Current.UserAppTheme = Application.Current.RequestedTheme;

            };

        }

        private void initCrashes()
        {
            Crashes.ShouldProcessErrorReport = (ErrorReport report) =>
            {
                addLog($"Crashes ShouldProcessErrorReport, id: {report.Id}, stackTrace: {report.StackTrace}");
                return true;
            };
            Crashes.SentErrorReport += (sender, e) =>
            {
                addLog("Crashes SentErrorReport id: " + e.Report.Id);
            };
            Crashes.FailedToSendErrorReport += (sender, e) =>
            {
                addLog("Crashes FailedToSendErrorReport: " + e.Exception.ToString());
            };
            AppCenter.Start("ios=fd1c018f-d6a5-4d7a-851c-d22dec7f6bd2;android=40acd8f2-bcb1-4e9f-833c-6ebd048df85f;uwp=4544e6ce-d515-4269-bba6-1419ee646aa8", typeof(Analytics), typeof(Crashes));
        }

        private bool isLogedIn()
        {
            return MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix) != null && MyFileSystem.Instance.loadLoginCardential(CardentialState.TR87)!=null;
        }

        public void goToRootPage()
        {
            LoginService.Instance.loginRegistrationListener = this;
            var page = new NavigationPage(new RootPage());
            MainPage = page;
            setPageColors();
        }

        public void setPageColors()
        {
            //var page = MainPage as NavigationPage;
            //page.BarBackgroundColor = Color.Transparent;
            //page.BarTextColor = Color.Black;
            //if (Application.Current.UserAppTheme == OSAppTheme.Dark)
            //{
            //    page.BarTextColor = Color.White;
            //    page.BackgroundColor = Color.Black;
            //}
            //else
            //{
            //    page.BarTextColor = Color.Black;
            //    page.BackgroundColor = Color.FromHex("#F8FBFC");
            //}
        }

        public void setBarPageColors(bool isCall)
        {
            var page = MainPage as NavigationPage;
            if (isCall)
            {
                page.BarBackgroundColor = Color.FromHex("#142665");
                page.BarTextColor = Color.White;
            }
            else
            {
                page.BarBackgroundColor = Color.Transparent;
                page.BarTextColor = Color.Black;
            }

        }

        public void goToLoginPage()
        {
            addLog("goToLoginPage");
            var page = new NavigationPage(new Login());
            MainPage = page;
            setPageColors();
        }

        public void goVMPage()
        {
            var page = (Page)new VoiceMailPage();
            MainPage.Navigation.PushAsync(page, false);
        }


        private async Task<bool> SetLaunchOnLogin_UWP_Async(bool shouldLaunchOnLogin)
        {
#if WINDOWS_UWP

            Device.BeginInvokeOnMainThread(async () =>
            {
                try
                {

                    var startupTask = await Windows.ApplicationModel.StartupTask.GetAsync("MyStartupId");
                    addLog("startup task: " + startupTask.State);
                    switch (startupTask.State)
                    {
                        case Windows.ApplicationModel.StartupTaskState.Disabled:
                            var newState = await startupTask.RequestEnableAsync();
                            addLog("startup task: " + newState);
                            break;
                        case Windows.ApplicationModel.StartupTaskState.DisabledByUser:
                            //            Windows.UI.Popups.MessageDialog dialog = new Windows.UI.Popups.MessageDialog(
                            //"I know you don't want this app to run " +
                            //"as soon as you sign in, but if you change your mind, " +
                            //"you can enable this in the Startup tab in Task Manager.",
                            //"Aeonix touch");
                            //            await dialog.ShowAsync();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        "SpecificPlatformFunctions_UWP - SetLaunchOnLogin_UWP_Async ERROR: "
                        + ex.ToString());
                }
            });
#endif
            return false;
        }


        private void loadData()
        {
            ContactService cs = ContactService.Instance;
            cs.resetMyContact();
            cs.loadContact();
            cs.setMyVoiceMailGroup();
            cs.getPhoneBookContacts();

        }


        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "APP");
            Console.WriteLine($"omer56: {message}");
        }

        private void settingsHandler()
        {
            try
            {
                var myFileSystem = MyFileSystem.Instance;
                var sd = SharedData.Instance;
                var lc = LinphoneBase.Instance.linphoneCore;
                var settings = myFileSystem.loadSettings();
                if (settings == null)
                {
                    settings = new MySettings(true, true, true, true, Language.ENGLISH);
                    myFileSystem.saveSettings(settings);
                }
                sd.isControlMode = settings.isControlModeEnabled;
                sd.isHiddenMode = settings.isHiddenMode;
                myFileSystem.isLogEnabled = settings.isLogEnabled;
                settings.loadlangResources();
                lc.MicGainDb = settings.micGain;
                lc.AdaptiveRateControlEnabled = settings.isAdaptiveRate;
                addLog($"Adaptive rate control: {lc.AdaptiveRateControlEnabled}");
                lc.Ring = settings.isRingSound ? "Assets/" + settings.ringFile : null;
                //Application.Current.UserAppTheme = Application.Current.RequestedTheme;
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        protected override void OnStart()
        {
            // Handle when your app starts
            isForeground = true;
            LinphoneBase.Instance.startForgroundItreation();
            addLog("OnStart()");
        }

        internal void displayRemoteVideoRequest()
        {
            Device.BeginInvokeOnMainThread(async () =>
            {
                bool answer = await MainPage.DisplayAlert("", "Do you want to switch to video", "yes", "no", (FlowDirection)Application.Current.Resources["FlowDirection"]);
                CallService.Instance.OnVideoClicked(answer);
            });
        }

        internal void displayZoomAlert()
        {
            MainPage.DisplayAlert("Aeonix Collaboration feature is not enabled", "Please consult with system administrator", (string)Application.Current.Resources["ok"]);
        }

        internal void displayGzipAlert()
        {
            MainPage.DisplayAlert("", (string)Application.Current.Resources["gzip_alert"], (string)Application.Current.Resources["ok"]);
        }

        protected override void OnSleep()
        {

            addLog("OnSleep()");
            isForeground = false;
            ContactService cs = ContactService.Instance;
            MyFileSystem fs = MyFileSystem.Instance;
            List<BaseContact> baseContacts = new List<BaseContact>();

            try
            {
                List<Contact> c = cs.allContacts;
                foreach (var i in c)
                {
                    if (i.type == ContactType.Aeonix)
                    {
                        BaseContact temp = new BaseContact();
                        temp.imageSignature = i.imageSignature;
                        temp.isFav = i.isFav;
                        temp.presenceStatus = i.presenceStatus;
                        temp.primaryAlias = i.primaryAlias;
                        temp.type = i.type;
                        temp.userName = i.userName;
                        temp.allAliases = i.allAliases;
                        temp.allExternalAliases = i.allExternalAliases;
                        temp.displayName = i.displayName;
                        temp.description = i.description;
                        temp.department = i.department;
                        temp.company = i.company;
                        temp.homeAddress = i.homeAddress;
                        temp.phonebook = i.phonebook;
                        temp.email = i.email;
                        baseContacts.Add(temp);
                    }
                }
                fs.saveContacts(baseContacts);

                Contact myContact = cs.myContact;
                BaseContact tempMyContact = new BaseContact();
                tempMyContact.imageSignature = myContact.imageSignature;
                tempMyContact.presenceStatus = myContact.presenceStatus;
                tempMyContact.primaryAlias = myContact.primaryAlias;
                tempMyContact.type = myContact.type;
                tempMyContact.userName = myContact.userName;
                tempMyContact.allAliases = myContact.allAliases;
                tempMyContact.allExternalAliases = myContact.allExternalAliases;
                tempMyContact.displayName = myContact.displayName;
                tempMyContact.description = myContact.description;
                tempMyContact.department = myContact.department;
                tempMyContact.company = myContact.company;
                tempMyContact.homeAddress = myContact.homeAddress;
                tempMyContact.phonebook = myContact.phonebook;
                tempMyContact.email = myContact.email;
                fs.saveMyContact(tempMyContact);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        protected override void OnResume()
        {
            addLog("OnResume()");
            isForeground = true;
        }

        public void onLoginFailed(LoginError loginError)
        {
            addLog("onLoginFailed: " + loginError);
            if (SharedData.Instance.launchAction == LaunchAction.REGISTRATION_LOST || SharedData.Instance.launchAction == LaunchAction.NEW_IM || SharedData.Instance.launchAction == LaunchAction.ISSUE_MWI)
            {
                addLog("onLoginFailedAsync(): do destroyApp");

#if ANDROID
                Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity.FinishAndRemoveTask();
#elif __IOS__
                AppDelegate.destroyApp();
#endif
            }
            else
            {
#if WINDOWS_UWP
                var alertHelper = AlertHelper.Instance;
                if (SharedData.Instance.shouldRestart)
                    alertHelper.setShouldResetBadge();
                else
                    alertHelper.clearBadge();
#endif

                if (loginError == LoginError.ForcedStop)
                {
                    MyFileSystem.Instance.saveLoginCardential(null, CardentialState.Aeonix);
                    ContactService.Instance.resetMyContact();
                    MainPage = new NavigationPage(new components.Login());
                }
                else
                {

                    new Task(() =>
                    {
                        addLog("onLoginFailed will ReRegister in 15 seconds");

                        Thread.Sleep(15000);
                        if (MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix) != null &&
                        LoginService.Instance.registrationProcess.CurrentState != MyRegistrationState.AfterAeonix)
                            LoginService.Instance.register(RegisterCommands.StartAeonix);

                    }).Start();
                }
            }
        }

        public void onLoginSuccsses()
        {
            addLog("onLoginSuccsses()");
            addLog("AdaptiveRateControlEnabled;" + LinphoneBase.Instance.linphoneCore.AdaptiveRateControlEnabled);
            addLog("AdaptiveRateAlgorithm;" + LinphoneBase.Instance.linphoneCore.AdaptiveRateAlgorithm);
            addLog("AudioAdaptiveJittcompEnabled;" + LinphoneBase.Instance.linphoneCore.AudioAdaptiveJittcompEnabled);
            addLog("AudioJittcomp;" + LinphoneBase.Instance.linphoneCore.AudioJittcomp);
            LinphoneBase.Instance.printVideoCodecs();
            if (SharedData.Instance.pendingCallTo != null)
            {
                CallService.Instance.callAsync(SharedData.Instance.pendingCallTo, "", false);
                SharedData.Instance.pendingCallTo = null;
            }
            AeonixInfoService.Instance.subscribetr87();
            if (!AlertHelper.Instance.isToastNotificationEnabled())
                OnToastNotificationEnabledPopup();
            //LocationHelper.LocationPermissionHandlerAsync();

        }

        async void OnToastNotificationEnabledPopup()
        {
            bool answer = await this.MainPage.DisplayAlert("Incoming call notification is disabled in Windows settings", "", "Enable Now", "Later");
            if (answer)
                Xamarin.Essentials.Launcher.OpenAsync(new Uri("ms-settings:notifications"));
        }

        public void onLoginLevelUp(int precent, MyRegistrationState registrationState)
        {

        }

        public void onInfoProccessFinished()
        {
            addLog("onInfoProccessFinished(): launch action: " + SharedData.Instance.launchAction);
            var calls = CallService.Instance.myCalls;
            if (calls != null)
            {
                var b = false;
                foreach (var i in calls)
                {
                    if (i != null && i.callid.Equals(""))
                        b = true;
                }
                if (b)
                {
                    AeonixInfoService.Instance.getSnapShotDeviceRequest();
                    return;
                }
            }
            SharedData.Instance.launchAction = LaunchAction.DEFAULT;
            ImgService.Instance.updateImageproccess(true);
        }

        public void onAutoLoginRequest()
        {
            //do nothing
        }
    }
}
