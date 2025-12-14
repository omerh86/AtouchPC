using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;

using System.Threading.Tasks;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using Linphone;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;
using Xamarin.Essentials;
using System.Linq;
using Windows.System;
#if __IOS__
using LinphoneXamarin.MyCallKit;
#elif WINDOWS_UWP
using Windows.Media.Render;
using Windows.Media.Audio;
#endif 


namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Settings : ContentPage, SubscribeEventListener, IaitTargetEPStatusListener
    {
        public MySettings settings { set; get; }
        List<string> langList;
        List<string> ringList;

        float micGainVal;
        int iterationVal;


#if WINDOWS_UWP
        List<string> ringDeviceList;
        List<string> inAcallDeviceList;
        List<string> MicDeviceList;
        List<string> VideoDeviceList;

        List<HotKey> HotkeyList;
        List<HotKey> HotkeyList2;
#endif

        public Settings()
        {
            InitializeComponent();
            try
            {
                var myFileSystem = MyFileSystem.Instance;
                try
                {
                    var login = myFileSystem.loadLoginCardential(CardentialState.TR87);
                    var user = myFileSystem.loadLoginCardential(CardentialState.Aeonix);
                    loginAddressLbl.Text = $"Login sip Address: {login.sipAdresses.ElementAt(0).ip}:{login.sipAdresses.ElementAt(0).port}";
                    endpointAddressLbl.Text = $"EP sip Address: {user.sipAdresses.ElementAt(user.favoriteSipAdressIndex).ip}:{user.sipAdresses.ElementAt(user.favoriteSipAdressIndex).port}";
                }
                catch (Exception e)
                {
                    addLog(e.ToString());
                }

                settings = myFileSystem.loadSettings();
                isRingEnabled.IsChecked = settings.isRingSound;
                logSwitch.IsToggled = settings.isLogEnabled;
                tapiSwitch.IsToggled = settings.isTapiEnabled;
                AdaptiveRateSwitch.IsToggled = settings.isAdaptiveRate;
                langList = new List<string>();
                langList.Add("English");
                langList.Add("עברית");
                langList.Add("Español");
                langList.Add("Português");
                langList.Add("中文");
                langPicker.ItemsSource = langList;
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
                langPicker.SelectedIndexChanged += onLangPickerSelected;

                ringList = new List<string>();
                for (int i = 1; i < 10; i++)
                {
                    ringList.Add($"ring{i}");
                }
                ringPicker.ItemsSource = ringList;
                if (settings.ringFile.Length > 4)
                    ringPicker.SelectedIndex = Int32.Parse(settings.ringFile.Substring(4, 1)) - 1;
                var vm = ContactService.Instance.VoicMail;
                if (vm != null && !SharedData.Instance.isSupportVoicemailSSO)
                {
                    vmLayout.IsVisible = true;
                    vmPassword.Text = settings.voiceMailPassword;
                }
                micGainVal = LinphoneBase.Instance.linphoneCore.MicGainDb;
                micGainLbl.Text = (micGainVal / 3).ToString();
#if WINDOWS_UWP
                uwpSettings.IsVisible = true;
                populateMediaDevice(settings.micDevice, settings.inAcallDevice, settings.ringDevice, settings.videoDevice);
                initHotKeys();
                if (SharedData.Instance.isControlMode)
                {
                    var ais = AeonixInfoService.Instance;
                    ais.aitTargetEPStatusListener = this;
                    ais.getCallTargetDevices(false);
                    setControlModeStatus(true);
                }
                else
                {
                    conrolModeLayout.IsVisible = false;
                }
#endif
                actionFeaturesSwitch.IsToggled = settings.isActionComponentVisble;
                hiddenModeSwitch.IsToggled = settings.isHiddenMode;
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            SharedData.Instance.isOverideBackBtn = false;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            SharedData.Instance.isOverideBackBtn = true;
            this.UnapplyBindings();
            AeonixInfoService.Instance.aitTargetEPStatusListener = null;
        }

        void onActionFeaturesToggled(object sender, ToggledEventArgs e)
        {
            if (settings.isActionComponentVisble != e.Value)
            {
                addLog("onActionFeaturesToggled");
                settings.isActionComponentVisble = e.Value;
                MyFileSystem.Instance.saveSettings(settings);
                DialSpeedService.Instance.onActionComponentVisibilityChanged(e.Value);
            }
        }

        void onAdaptiveRateToggled(object sender, ToggledEventArgs e)
        {
            if (settings.isAdaptiveRate != e.Value)
            {
                addLog("AdaptiveRateToggled to " + e.Value);
                settings.isAdaptiveRate = e.Value;
                MyFileSystem.Instance.saveSettings(settings);
                LinphoneBase.Instance.linphoneCore.AdaptiveRateControlEnabled = e.Value;
            }
        }

        void onHiddenModeToggled(object sender, ToggledEventArgs e)
        {
            if (settings.isHiddenMode != e.Value)
            {
                addLog("onHiddenModeToggled");
                if (e.Value)
                {
                    displayHiddenModePopup();
                }
                else
                {
                    doSetHiddenMode(false);
                }

            }
        }

        void OnRingEnabledChanged(object sender, CheckedChangedEventArgs e)
        {
            if (settings.isRingSound != e.Value)
            {
                addLog($"OnRingEnabledChanged new value is: {e.Value}");
                settings.isRingSound = e.Value;
                MyFileSystem.Instance.saveSettings(settings);
                doSetRing();
            }
        }

        void Handle_PasswordChanged(object sender, TextChangedEventArgs e)
        {
            settings.voiceMailPassword = e.NewTextValue;
            MyFileSystem.Instance.saveSettings(settings);
        }

        void Handle_TappedViewPassword(object sender, EventArgs e)
        {
            vmPassword.IsPassword = !vmPassword.IsPassword;
        }

        void onGainMicUp(object sender, EventArgs e)
        {
            if (micGainVal < 9)
            {
                micGainVal = micGainVal + 3;
                setMicGain();
            }
        }

        private void setMicGain()
        {

            LinphoneBase.Instance.linphoneCore.MicGainDb = micGainVal;
            micGainLbl.Text = (micGainVal / 3).ToString();
            settings.micGain = micGainVal;
            MyFileSystem.Instance.saveSettings(settings);
            addLog("mic Gain level is: " + micGainVal);
        }

        void onGainMicDown(object sender, EventArgs e)
        {
            //try
            //{
            //    AeonixInfoRepository.Instance.subscribeTr87(AeonixInfoService.Instance);
            //}
            //catch (Exception err)
            //{
            //    addLog("err: " + err);
            //}
            if (micGainVal > 0)
            {
                micGainVal = micGainVal - 3;
                micGainLbl.Text = micGainVal.ToString();
                setMicGain();
            }
        }
#if WINDOWS_UWP

        private void initHotKeys()
        {
            HotkeyList = new List<HotKey>();
            HotkeyList.Add(HotKey.None);
            HotkeyList.Add(HotKey.AltQ);
            HotkeyList.Add(HotKey.AltW);
            HotkeyList.Add(HotKey.Altf7);
            HotkeyList.Add(HotKey.AltlT);
            HotkeyList.Add(HotKey.AltlR);
            HotkeyList.Add(HotKey.AltlE);

            HotkeyList2 = new List<HotKey>();
            HotkeyList2.Add(HotKey.None);
            HotkeyList2.Add(HotKey.Ctrlf7);
            HotkeyList2.Add(HotKey.CtrlQ);
            HotkeyList2.Add(HotKey.CtrlW);
            HotkeyList2.Add(HotKey.CtrlE);
            HotkeyList2.Add(HotKey.CtrlR);
            HotkeyList2.Add(HotKey.CtrlT);
            answerPicker.ItemsSource = HotkeyList;
            answerPicker.SelectedItem = settings.answerKey;
            endPicker.ItemsSource = HotkeyList;
            endPicker.SelectedItem = settings.endKey;
            callPicker.ItemsSource = HotkeyList2;
            callPicker.SelectedItem = settings.callKey;
        }

        private void populateMediaDevice(string currentMicDevice, string currentinAcallDevice, string currentRingDevice, string currentVideoDevice)
        {
            addLog("populateMediaDevice()");

            var lc = LinphoneBase.Instance.linphoneCore;

            addLog($"actually ringer device {lc.RingerDevice}, settings ringer device {currentRingDevice}");
            addLog($"actually PlaybackDevice device {lc.PlaybackDevice}, settings PlaybackDevice device {currentinAcallDevice}");
            addLog($"actually capture device {lc.CaptureDevice}, settings capture device {currentMicDevice}");
            addLog($"actually video device {lc.VideoDevice}, settings video device {currentVideoDevice}");


            ringDeviceList = new List<string>();
            ringDeviceList.Add("Default");

            inAcallDeviceList = new List<string>();
            inAcallDeviceList.Add("Default");

            MicDeviceList = new List<string>();
            MicDeviceList.Add("Default");

            VideoDeviceList = new List<string>();
            VideoDeviceList.Add("Default");

            lc.ReloadVideoDevices();
            var videoDevices = lc.VideoDevicesList;
            foreach (var vd in videoDevices)
            {
                VideoDeviceList.Add(vd);
            }
            videoDevicePicker.ItemsSource = VideoDeviceList;
            lc.ReloadSoundDevices();
            var devices = LinphoneBase.Instance.linphoneCore.SoundDevicesList;
            foreach (var d in devices)
            {
                if (lc.SoundDeviceCanCapture(d))
                {
                    addLog($"SoundDeviceCanCapture: {d}");
                    MicDeviceList.Add(d);
                }
                else if (lc.SoundDeviceCanPlayback(d))
                {
                    inAcallDeviceList.Add(d);
                    ringDeviceList.Add(d);
                }

            }

            micDevicePicker.ItemsSource = MicDeviceList;
            ringDevicePicker.ItemsSource = ringDeviceList;
            inACallDevicePicker.ItemsSource = inAcallDeviceList;


            foreach (var a in MicDeviceList)
            {
                if (currentMicDevice.Equals(a))
                {
                    micDevicePicker.SelectedItem = a;
                }

            }

            foreach (var b in ringDeviceList)
            {
                if (currentRingDevice.Equals(b))
                {
                    ringDevicePicker.SelectedItem = b;
                }

            }

            foreach (var c in inAcallDeviceList)
            {
                if (currentinAcallDevice.Equals(c))
                {
                    inACallDevicePicker.SelectedItem = c;
                }

            }

            foreach (var d in VideoDeviceList)
            {
                if (currentVideoDevice.Equals(d))
                {
                    videoDevicePicker.SelectedItem = d;
                }

            }
        }

        private void OnAnswerKeySelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;
            var selected = (HotKey)picker.SelectedItem;
            if (selected.Equals(settings.answerKey))
            {
                //do nothing
            }
            else if (selected.Equals(settings.endKey) && selected != HotKey.None)
            {
                //this is invalid selection
                picker.SelectedItem = settings.answerKey;
                displayInvalidSelection();
            }
            else
            {
                addLog("OnAnswerKeySelected: " + picker.SelectedItem.ToString());
                settings.answerKey = selected;
                MyFileSystem.Instance.saveSettings(settings);
                infoAlert();
            }
        }

        private void OnEndKeySelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;

            var selected = (HotKey)picker.SelectedItem;
            if (selected.Equals(settings.endKey))
            {
                //do nothing
            }
            else if (selected.Equals(settings.answerKey) && selected != HotKey.None)
            {
                //this is invalid selection
                picker.SelectedItem = settings.endKey;
                displayInvalidSelection();

            }
            else
            {
                addLog("OnEndKeySelected: " + picker.SelectedItem.ToString());
                settings.endKey = selected;
                MyFileSystem.Instance.saveSettings(settings);
                infoAlert();
            }

        }

        private void OnCallKeySelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;

            var selected = (HotKey)picker.SelectedItem;
            if (!selected.Equals(settings.callKey))
            {
                addLog("OnCallKeySelected: " + picker.SelectedItem.ToString());
                settings.callKey = selected;
                MyFileSystem.Instance.saveSettings(settings);
                infoAlert();
            }
        }

        private void onConrolModeDeviceSelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;
            var selected = picker.SelectedItem;
            addLog("onConrolModeDeviceSelected: " + picker.SelectedItem.ToString());
            var sd = SharedData.Instance;
            if (!selected.Equals(sd.controlModeEP))
            {
                addLog("set new control mode");
                setControlModeStatus(false);
                AeonixInfoService.Instance.setRsUser(picker.SelectedItem.ToString());
            }
        }

        private void displayInvalidSelection()
        {
            DisplayAlert("", (string)Application.Current.Resources["invalidSelection"], (string)Application.Current.Resources["cancel"]);
        }

        private async void displayHiddenModePopup()
        {
            bool answer = await DisplayAlert("", (string)Application.Current.Resources["hidden_mode_alert"], (string)Application.Current.Resources["ok"], (string)Application.Current.Resources["cancel"]);
            if (answer)
                doSetHiddenMode(true);
            else
                hiddenModeSwitch.IsToggled = false;

        }

        private void doSetHiddenMode(bool shouldHide)
        {
            SharedData.Instance.isHiddenMode = shouldHide;
            settings.isHiddenMode = shouldHide;
            MyFileSystem.Instance.saveSettings(settings);
            if (shouldHide)
                minimizeAsync();

        }

        private async Task minimizeAsync()
        {
            IList<AppDiagnosticInfo> infos = await AppDiagnosticInfo.RequestInfoForAppAsync();
            IList<AppResourceGroupInfo> resourceInfos = infos[0].GetResourceGroups();
            await resourceInfos[0].StartSuspendAsync();
        }

        private void onMicSelected(object sender, EventArgs e)
        {
            try
            {
                var picker = sender as Picker;
                if (settings.micDevice != picker.SelectedItem.ToString())
                {
                    addLog("onMicSelected: " + picker.SelectedItem.ToString());
                    settings.micDevice = picker.SelectedItem.ToString();
                    MyFileSystem.Instance.saveSettings(settings);
                    if (picker.SelectedItem.ToString() == "Default")
                        setDefaultCaptureAudioDevice();
                    else
                        LinphoneBase.Instance.linphoneCore.CaptureDevice = picker.SelectedItem.ToString();
                }
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
        }

        private void onRingDeviceSelected(object sender, EventArgs e)
        {
            try
            {
                var picker = sender as Picker;
                if (settings.ringDevice != picker.SelectedItem.ToString())
                {
                    addLog("onRingDeviceSelected: " + picker.SelectedItem.ToString());
                    settings.ringDevice = picker.SelectedItem.ToString();
                    MyFileSystem.Instance.saveSettings(settings);
                    if (picker.SelectedItem.ToString() == "Default")
                        setDefaultRingAudioDevice();
                    else
                        LinphoneBase.Instance.linphoneCore.RingerDevice = picker.SelectedItem.ToString();
                }


            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
        }

        private async Task setDefaultCaptureAudioDevice()
        {
            try
            {
                DeviceInformation defaultCaptureDevice = await DeviceInformation.CreateFromIdAsync(MediaDevice.GetDefaultAudioCaptureId(AudioDeviceRole.Default));
                addLog($"defaultDevice: {defaultCaptureDevice.Name}");
                LinphoneBase.Instance.linphoneCore.CaptureDevice = "WASAPI: " + defaultCaptureDevice.Name;
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private async Task setDefaultRingAudioDevice()
        {
            try
            {
                DeviceInformation defaultDevice = await DeviceInformation.CreateFromIdAsync(MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default));
                addLog($"defaultDevice: {defaultDevice.Name}");
                LinphoneBase.Instance.linphoneCore.RingerDevice = "WASAPI: " + defaultDevice.Name;
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private async Task setDefaultPlaybackAudioDevice()
        {
            try
            {
                DeviceInformation defaultDevice = await DeviceInformation.CreateFromIdAsync(MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default));
                addLog($"defaultDevice: {defaultDevice.Name}");
                LinphoneBase.Instance.linphoneCore.PlaybackDevice = "WASAPI: " + defaultDevice.Name;
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private void OnInACallDeviceSelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;
            if (settings.inAcallDevice != picker.SelectedItem.ToString())
            {
                addLog("OnInACallDeviceSelected: " + picker.SelectedItem.ToString());
                settings.inAcallDevice = picker.SelectedItem.ToString();
                MyFileSystem.Instance.saveSettings(settings);
                if (picker.SelectedItem.ToString() == "Default")
                    setDefaultPlaybackAudioDevice();
                else
                    LinphoneBase.Instance.linphoneCore.PlaybackDevice = picker.SelectedItem.ToString();
            }
        }

        private void OnVideoDeviceSelected(object sender, EventArgs e)
        {
            try
            {
                var picker = sender as Picker;
                if (settings.videoDevice != picker.SelectedItem.ToString())
                {
                    addLog("OnVideoDeviceSelected1: " + picker.SelectedItem.ToString());
                    LinphoneBase.Instance.linphoneCore.VideoDevice = picker.SelectedItem.ToString();
                    addLog("OnVideoDeviceSelected2: " + LinphoneBase.Instance.linphoneCore.VideoDevice);
                    settings.videoDevice = picker.SelectedItem.ToString();
                    MyFileSystem.Instance.saveSettings(settings);
                    CallService.Instance.UWPVideoListener.setPendingVideoViewLayout();
                }

            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }

        }

#endif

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

        private void onRingPickerSelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;
            if (settings.ringFile.ToString().ToLower().IndexOf(picker.SelectedItem.ToString().ToLower()) == -1)
            {
                settings.ringFile = $"ring{picker.SelectedIndex + 1}.wav";

                Console.WriteLine("omer566 settings ring has changed: " + settings.ringFile);
                MyAudioManager.Instance.playFile(settings.ringFile);
            }

            MyFileSystem.Instance.saveSettings(settings);
            doSetRing();
        }



        private void doSetRing()
        {
#if ANDROID
            var x = Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity as RingListener;
            x.onRingSoundToggled(settings.isRingSound);
#endif
#if __IOS__
            ProviderDelegate.Instance.Provider.Configuration.RingtoneSound = settings.ringFile;    
#endif
#if WINDOWS_UWP

            if (settings.isRingSound)
            {
                LinphoneBase.Instance.linphoneCore.Ring = "Assets/" + settings.ringFile;
            }
            else
            {
                LinphoneBase.Instance.linphoneCore.Ring = null;
            }
#endif
        }

        void onLogToggled(object sender, ToggledEventArgs e)
        {
            if (settings.isLogEnabled != e.Value)
            {
                addLog($"onLogToggled {e.Value}");
                settings.isLogEnabled = e.Value;
                var myFileSystem = MyFileSystem.Instance;
                myFileSystem.saveSettings(settings);
                myFileSystem.isLogEnabled = settings.isLogEnabled;
                LinphoneBase.Instance.logger(settings);
            }
        }

        void onTapiToggled(object sender, ToggledEventArgs e)
        {
            if (settings.isTapiEnabled != e.Value)
            {
                addLog($"onTapiToggled {e.Value}");
                settings.isTapiEnabled = e.Value;
                MyFileSystem.Instance.saveSettings(settings);
                infoAlert();
            }
        }

        void onMessageToggled(object sender, ToggledEventArgs e)
        {
            settings.isMessageSound = e.Value;
            MyFileSystem.Instance.saveSettings(settings);
        }

        void onRingVibrateToggled(object sender, ToggledEventArgs e)
        {
            settings.isRingVibrate = e.Value;
            MyFileSystem.Instance.saveSettings(settings);
        }

        void onMessageVibrateToggled(object sender, ToggledEventArgs e)
        {
            settings.isMessageVibrate = e.Value;
            MyFileSystem.Instance.saveSettings(settings);
        }

        public void onSubscribeStatechanged(bool isOn)
        {

        }

        private void onDisplayModeSelected(object sender, EventArgs e)
        {
            var picker = sender as Picker;

            switch (picker.SelectedIndex)
            {
                case 0:
                    settings.displayMode = DISPLAY_MODE.DEFAULT;
                    infoAlert();
                    Application.Current.UserAppTheme = Application.Current.RequestedTheme;
                    break;
                case 1:
                    settings.displayMode = DISPLAY_MODE.DARK;
                    Application.Current.UserAppTheme = OSAppTheme.Dark;
                    break;
                case 2:
                    settings.displayMode = DISPLAY_MODE.LIGHT;
                    Application.Current.UserAppTheme = OSAppTheme.Light;
                    break;

            }

            MyFileSystem.Instance.saveSettings(settings);
            ((App)App.Current).setPageColors();
        }

        private void restartClicked(object sender, EventArgs e)
        {

            addLog($"TopResourcesDir: {Factory.Instance.TopResourcesDir}");
            //#if WINDOWS_UWP
            //            Windows.ApplicationModel.Core.CoreApplication.RequestRestartAsync("user request!");
            //#endif
        }

        private void infoAlert()
        {
            DisplayAlert("", (string)Application.Current.Resources["changeWillApply"], (string)Application.Current.Resources["ok"]);
        }

        private void addLog(string s)
        {
            MyFileSystem.Instance.writeDebug(s, "Settings_Page");
        }

        public void onControlModeDeviceListResponse(List<MySendRequestHelper.ControlModeDeviceResponseObj> controlModeDevices)
        {
            addLog($"onControlModeDeviceListResponse");
            if (controlModeDevices != null)
            {
                var list = new List<String>();
                foreach (var i in controlModeDevices)
                {
                    addLog($"controlModeDevice: {i.description}");
                    if (i.isSupportCSTA && i.status == "Active")
                        list.Add(i.endpointID);
                }
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    conrolModeDevices.ItemsSource = list;
                    conrolModeDevices.SelectedItem = SharedData.Instance.controlModeEP;
                });
            }
        }

        public void onReadyToSetControlMode()
        {
            addLog($"onReadyToSetControlMode");
            setControlModeStatus(true);
        }

        private void setControlModeStatus(bool isEnable)
        {
            if (isEnable)
            {
                conrolModeDevices.IsEnabled = true;
                conrolModeLayout.Opacity = 1;
            }
            else
            {
                conrolModeDevices.IsEnabled = false;
                conrolModeLayout.Opacity = 0.2;
            }
        }
    }
}