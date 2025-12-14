using System;
using Xamarin.Forms;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System.Collections.Generic;
using static LinphoneXamarin.Entities.LoginInfo;
using Xamarin.Forms.Xaml;
using System.Threading.Tasks;
using System.Threading;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Login : ContentPage, LoginRegistrationListener
    {

        LoginService loginService;
        MySettings settings;
        private int progress = 0;

        public Login()
        {

            loginService = LoginService.Instance;
            InitializeComponent();
            hadleVisibllity();
            ModeOfOperation.ItemsSource = new List<string>() { (string)Application.Current.Resources["softphone"], (string)Application.Current.Resources["controlDeskPhone"] };
            settings = MyFileSystem.Instance.loadSettings();
            if (settings != null)
                ModeOfOperation.SelectedIndex = settings.isControlModeEnabled ? 1 : 0;
            initLanguage();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            addLog("OnAppearing");
            NavigationPage.SetHasNavigationBar(this, false);
            updateProgressLabel(0);
            load.IsVisible = false;
            stack_registrar.IsVisible = true;
            loginService.loginRegistrationListener = this;
            this.populateLoginFields(loginService.autoRegister);
            versionLbl.Text = "Version: " + SharedData.Instance.TouchVersion;
            registration_status.Text = "";
            if (loginService.autoRegister)
                doLogin(RegisterCommands.StartAll);

        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            Console.WriteLine("omer40: " + "on logind Disappearing");
        }
        private void initLanguage()
        {
            var langList = new List<string>();
            langList.Add("English");
            langList.Add("עברית");
            langList.Add("Español");
            langList.Add("Português");
            langList.Add("中文");
            langPicker.ItemsSource = langList;
            if (settings != null)
            {
                switch (settings.lang)
                {
                    case Language.ENGLISH:
                        langPicker.SelectedIndex = 0;
                        break;
                    case Language.HEBREW:
                        langPicker.SelectedIndex = 1;
                        break;
                    case Language.SPANISH:
                        langPicker.SelectedIndex = 2;
                        break;
                    case Language.PORTUGUESE:
                        langPicker.SelectedIndex = 3;
                        break;
                    case Language.CHINESE:
                        langPicker.SelectedIndex = 4;
                        break;
                }
            }
            langPicker.SelectedIndexChanged += onLangPickerSelected;
        }

        private void onScanClicked(object sender, EventArgs e)
        {
            var page = (Page)new scannerPage();
            Navigation.PushAsync(page, false);
        }

        private void onLangPickerSelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;

            switch (picker.SelectedIndex)
            {
                case 0:
                    settings.lang = Language.ENGLISH;
                    break;
                case 1:
                    settings.lang = Language.HEBREW;
                    break;
                case 2:
                    settings.lang = Language.SPANISH;
                    break;
                case 3:
                    settings.lang = Language.PORTUGUESE;
                    break;
                case 4:
                    settings.lang = Language.CHINESE;
                    break;
            }
            settings.loadlangResources();
            MyFileSystem.Instance.saveSettings(settings);
            infoAlert();
        }

        private void infoAlert()
        {
            DisplayAlert("", (string)Application.Current.Resources["changeWillApply"], (string)Application.Current.Resources["ok"]);
        }

        void Handle_TappedViewPassword(object sender, EventArgs e)
        {
            password.IsPassword = !password.IsPassword;
            eye_icon.Text = password.IsPassword ? "\uf06e" : "\uf070";
        }

        private void onModeOfOperationSelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;
            var SelectedIndex = picker.SelectedIndex;
            addLog("onModeOfOperationSelected: " + SelectedIndex);
            var sd = SharedData.Instance;
            var fs = MyFileSystem.Instance;
            var settings = fs.loadSettings();
            settings.isControlModeEnabled = SelectedIndex > 0;
            fs.saveSettings(settings);
            SharedData.Instance.isControlMode = settings.isControlModeEnabled;
            AeonixInfoService.Instance.setCallEventListener();
        }

        private void bugReport_Clicked(object sender, EventArgs e)
        {
            Navigation.PushAsync(new BugReport());
        }

        private void populateLoginFields(bool addPassword)
        {
            LoginInfo loginInfo = loginService.getTr87Cardential();

            if (loginInfo != null)
            {
                username.Text = loginInfo.loginName;
                if (addPassword)
                    password.Text = loginInfo.password;
                domain.Text = loginInfo.sipAdresses[loginInfo.favoriteSipAdressIndex].ip;
                port.Text = loginInfo.sipAdresses[loginInfo.favoriteSipAdressIndex].port.ToString();
                proxy.Text = loginInfo.sipAdresses[loginInfo.favoriteSipAdressIndex].proxyIp;
            }
        }




        private void OnRegisterClicked(object sender, EventArgs e)
        {
            addLog("OnRegisterClicked");
            if (validateRegistration())
            {
                List<IPInfo> ipInfoList = new List<IPInfo>();
                if (proxy.Text == null)
                {
                    proxy.Text = "";
                }
                var i = new IPInfo(domain.Text.Replace(" ", string.Empty),
                (port.Text != null && port.Text.Length > 0) ? Int32.Parse(port.Text) : 5061,
                proxy.Text.Replace(" ", string.Empty),
                (proxyPort.Text != null && proxyPort.Text.Length > 0) ? Int32.Parse(port.Text) : 5061,
                Linphone.TransportType.Tls);
                ipInfoList.Add(i);

                LoginInfo loginInfo = new LoginInfo(username.Text.Replace(" ", string.Empty), null, password.Text.Replace(" ", string.Empty), ipInfoList);
                loginService.saveTr87Cardential(loginInfo);
                doLogin(RegisterCommands.StartAll);
            }
            else
            {
                registration_status.Text = MyEnumHelper.Instance.getLoginErrorAsString(LoginError.InvalidCardentials);
            }
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "LOGIN_PAGE");
            Console.WriteLine($"omer56: {message}");
        }

        void Handle_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                hadleVisibllity();
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
            //if (e.OldTextValue != null && e.NewTextValue != null && e.OldTextValue.Length < e.NewTextValue.Length && e.NewTextValue.Length == 5)
            //{
            //    View s = (View)sender;
            //    s.Unfocus();
            //}

        }

        private void hadleVisibllity()
        {
            usernameLbl.Opacity = username.Text != null && username.Text.Length > 0 ? 1 : 0;
            passwordLbl.Opacity = password.Text != null && password.Text.Length > 0 ? 1 : 0;
            domainLbl.Opacity = domain.Text != null && domain.Text.Length > 0 ? 1 : 0;
            portLbl.Opacity = port.Text != null && port.Text.Length > 0 ? 1 : 0;
            proxyLbl.Opacity = proxy.Text != null && proxy.Text.Length > 0 ? 1 : 0;
            proxyPortLbl.Opacity = proxyPort.Text != null && proxyPort.Text.Length > 0 ? 1 : 0;
        }

        private bool validateRegistration()
        {
            return username.Text != null &&
                username.Text.Length > 0 &&
                password.Text != null &&
                password.Text.Length > 0 &&
                domain.Text != null &&
                domain.Text.Length > 0;
        }

        private void doLogin(RegisterCommands command)
        {
            loginService.autoRegister = false;
            LoginInfo loginInfo = loginService.getTr87Cardential();
            if (loginInfo == null)
            {
                Device.BeginInvokeOnMainThread(() =>
                {
                    registration_status.Text = MyEnumHelper.Instance.getLoginErrorAsString(LoginError.Exp);
                });
                return;
            }
            Device.BeginInvokeOnMainThread(() =>
            {
                stack_registrar.IsVisible = false;
                load.IsVisible = true;
            });

            loginService.register(command);
        }


        private void onCancelLogin(object sender, EventArgs e)
        {
            loginService.resetLoginProccesss(LoginError.ForcedStop);
        }

        public void onLoginFailed(LoginError loginError)
        {
            MyFileSystem.Instance.saveLoginCardential(null, CardentialState.Aeonix);
            Device.BeginInvokeOnMainThread(() =>
            {
                load.IsVisible = false;
                stack_registrar.IsVisible = true;
                updateProgressLabel(0);

                registration_status.Text = MyEnumHelper.Instance.getLoginErrorAsString(loginError);
                this.populateLoginFields(false);

            });

        }

        public void onLoginSuccsses()
        {
            addLog("onLoginSuccsses()");
            var cred = loginService.getTr87Cardential();
            cred.expTime = 0;
            loginService.saveTr87Cardential(cred);

            AeonixInfoService.Instance.subscribetr87();
            ((App)App.Current).goToRootPage();
        }

        private void updateProgressLabel(int precent)
        {
            if (precent == 0)
            {
                progress = precent;
            }
            else
            {
                progress += precent;
            }
            progressLabel.Text = progress.ToString() + " %";

        }

        public void onLoginLevelUp(int precent, MyRegistrationState myRegistrationState)
        {
            Device.BeginInvokeOnMainThread(() =>
            {
                updateProgressLabel(precent);
                progressStateLabel.Text = Util.MyEnumHelper.Instance.getMyRegistrationStateAsString(myRegistrationState);
            });

        }

        public void onAutoLoginRequest()
        {
            loginService.autoRegister = false;
            doLogin(RegisterCommands.StartAll);
        }
    }
}
