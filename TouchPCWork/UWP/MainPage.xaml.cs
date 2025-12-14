using Linphone;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.ApplicationModel.AppService;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.ExtendedExecution.Foreground;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Foundation.Metadata;
using Windows.Media.Audio;
using Windows.Media.Capture;
using Windows.Media.Devices;
using Windows.Networking.Connectivity;
using Windows.Networking.Vpn;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Core.Preview;
using Windows.UI.Popups;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Navigation;
using Xamarin.Essentials;
using Xamarin.Forms.Platform.UWP;

// The Blank Page item template is documented at https://go.microsoft.com/fwlink/?LinkId=402352&clcid=0x409

namespace UWP
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainPage : UIVideoListener
    {

        int videoLayoutId;
        bool isVideoScreen;
        CoreApplicationView videoView;
        ExtendedExecutionForegroundSession _session;
        public MainPage()
        {

            addLog("MainPage()");
            this.InitializeComponent();
            this.Loaded += OnMainPageLoaded;

            //Application.Current.Suspending += new SuspendingEventHandler(App_Suspending);
            LoadApplication(new LinphoneXamarin.App());
            ZXing.Net.Mobile.Forms.WindowsUniversal.ZXingScannerViewRenderer.Init();
            ZXing.Net.Mobile.Forms.WindowsUniversal.ZXingBarcodeImageViewRenderer.Init();
            SharedData.Instance.launchAction = LaunchAction.DEFAULT;
            var timeHelper = TimeHelper.Instance;
            timeHelper.timeFormat = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern;
            timeHelper.dateFormat = CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern;
            CallService.Instance.UWPVideoListener = this;
            videoLayoutId = 0;
            Window.Current.Activated += Current_Activated;
            SystemNavigationManagerPreview.GetForCurrentView().CloseRequested += App_CloseRequested;
            MediaDevice.DefaultAudioRenderDeviceChanged += MediaDevice_DefaultAudioRenderDeviceChanged;
            MediaDevice.DefaultAudioCaptureDeviceChanged += MediaDevice_DefaultAudioRenderDeviceChanged;
            var linphoneCore = LinphoneBase.Instance.linphoneCore;
            linphoneCore.RootCa = "Assets/rootca.pem";
            linphoneCore.Ringback = "Assets/ringback.wav";
            linphoneCore.CreateConfig("Assets/linphonerc_default");
            resizeWindow();
            var appSettings = MyFileSystem.Instance.loadSettings();
            if (appSettings != null && !appSettings.isTermOfUse)
                uleaDialogAsync();

            setFullTrustAppContract();
            setAudioDevices();
            addDnsServers();
            NetworkInformation.NetworkStatusChanged += OnNetworkStatusChange;
        }

        private void OnNetworkStatusChange(object sender)
        {
            addLog("OnNetworkStatusChange");
            addDnsServers();
        }

        private void addDnsServers()
        {
            addLog("addDnsServers");
            NetworkInterface[] networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();

            var s = new List<string>();
            foreach (NetworkInterface networkInterface in networkInterfaces)
            {
                if (networkInterface.OperationalStatus == OperationalStatus.Up)
                {
                    IPInterfaceProperties ipProperties = networkInterface.GetIPProperties();
                    IPAddressCollection dnsAddresses = ipProperties.DnsAddresses;

                    foreach (IPAddress dnsAdress in dnsAddresses)
                    {
                        if (dnsAdress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            addLog($"dnsAdress: {dnsAdress.ToString()}");
                            s.Add(dnsAdress.ToString());
                        }
                    }
                }
            }
             LinphoneBase.Instance.linphoneCore.DnsServers = s;
        }

        private bool isAudioDeviceValid(string audioDevice, IEnumerable<string> SoundDevicesList)
        {
            foreach (var i in SoundDevicesList)
            {
                if (audioDevice.Equals(i))
                    return true;

            }
            return false;
        }

        private async Task setDefaultCaptureDeviceAsync()
        {
            addLog($"setDefaultCaptureDeviceAsync");
            var mic = MediaDevice.GetDefaultAudioCaptureId(AudioDeviceRole.Default);
            if (mic != null && mic != "")
            {
                DeviceInformation defaultCaptureDevice = await DeviceInformation.CreateFromIdAsync(mic);
                LinphoneBase.Instance.linphoneCore.CaptureDevice = "WASAPI: " + defaultCaptureDevice.Name;
            }
        }

        private async Task setDefaultRingerDeviceAsync()
        {
            addLog($"setDefaultRingerDeviceAsync");
            var speaker = MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default);
            if (speaker != null && speaker != "")
            {
                DeviceInformation defaultCaptureDevice = await DeviceInformation.CreateFromIdAsync(speaker);
                LinphoneBase.Instance.linphoneCore.RingerDevice = "WASAPI: " + defaultCaptureDevice.Name;

            }
        }

        private async Task setDefaultInACallDeviceAsync()
        {
            addLog($"setDefaultInACallDeviceAsync");
            var speaker = MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default);
            if (speaker != null && speaker != "")
            {
                DeviceInformation defaultCaptureDevice = await DeviceInformation.CreateFromIdAsync(speaker);
                LinphoneBase.Instance.linphoneCore.PlaybackDevice = "WASAPI: " + defaultCaptureDevice.Name;

            }
        }

        private async Task setAudioDevices()
        {
            try
            {
                addLog($"setAudioDevices");
                var settings = MyFileSystem.Instance.loadSettings();
                if (settings != null)
                {
                    var lc = LinphoneBase.Instance.linphoneCore;
                    //micDevice
                    if (settings.micDevice.Equals("Default"))
                        await setDefaultCaptureDeviceAsync();
                    else
                    {

                        if (!isAudioDeviceValid(settings.micDevice, lc.SoundDevicesList))
                        {
                            addLog($"{settings.micDevice} does not appear to be in SoundDevicesList anymore, setting CaptureDevice to default");
                            await setDefaultCaptureDeviceAsync();
                            settings.micDevice = "Default";
                            MyFileSystem.Instance.saveSettings(settings);
                        }
                        else
                            lc.CaptureDevice = settings.micDevice;
                    }

                    //ringer
                    if (settings.ringDevice.Equals("Default"))
                        await setDefaultRingerDeviceAsync();
                    else
                    {
                        if (!isAudioDeviceValid(settings.ringDevice, lc.SoundDevicesList))
                        {
                            addLog($"{settings.ringDevice} does not appear to be in SoundDevicesList anymore, setting RingerDevice to default");
                            await setDefaultRingerDeviceAsync();
                            settings.ringDevice = "Default";
                            MyFileSystem.Instance.saveSettings(settings);
                        }
                        else
                            lc.RingerDevice = settings.ringDevice;
                    }
                    //in a call
                    if (settings.inAcallDevice.Equals("Default"))
                        await setDefaultInACallDeviceAsync();
                    else
                    {
                        if (!isAudioDeviceValid(settings.inAcallDevice, lc.SoundDevicesList))
                        {
                            addLog($"{settings.inAcallDevice} does not appear to be in SoundDevicesList anymore, setting in a call to default");
                            await setDefaultInACallDeviceAsync();
                            settings.inAcallDevice = "Default";
                            MyFileSystem.Instance.saveSettings(settings);
                        }
                        else
                            lc.PlaybackDevice = settings.inAcallDevice;
                    }


                    addLog($"the setting video device is {settings.videoDevice} ");
                    if (!settings.videoDevice.Equals("Default"))
                    {
                        var videoList = lc.VideoDevicesList.ToList();
                        addLog("list of available video devices:");
                        foreach (var d in videoList)
                            addLog($"some video device: {d} ");

                        var a = videoList.FindIndex(c => c.Equals(settings.videoDevice));
                        if (a > -1)
                        {
                            addLog($"{settings.videoDevice} was found in the list;");
                            lc.VideoDevice = settings.videoDevice;
                        }
                        else
                            addLog($"{settings.videoDevice} was NOT found in the list;");

                    }

                    addLog($"micDevice: {lc.CaptureDevice}");
                    addLog($"RingerDevice: {lc.RingerDevice}");
                    addLog($"PlaybackDevice: {lc.PlaybackDevice}");
                    addLog($"VideoDevice: {lc.VideoDevice}");
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
            isRenderingDevice = false;
            setPendingVideoViewLayout();
        }

        public async Task<string> GetVideoProfileSupportedDeviceIdAsync()
        {
            string deviceId = string.Empty;

            // Finds all video capture devices
            DeviceInformationCollection devices = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);

            foreach (var device in devices)
            {
                // Check if the device on the requested panel supports Video Profile
                if (MediaCapture.IsVideoProfileSupported(device.Id))
                {
                    // We've located a device that supports Video Profiles on expected panel
                    deviceId = device.Id;
                    break;
                }
            }

            return deviceId;
        }

        void OnMainPageLoaded(object sender, RoutedEventArgs e)
        {

            addLog("OnMainPageLoaded()");
            resizeWindow();
        }

        private void resizeWindow()
        {
            var desiredSize = new Size(400, 650);
            var minSize = new Size(360, 350);
            ApplicationView.PreferredLaunchViewSize = desiredSize;
            ApplicationView.GetForCurrentView().SetPreferredMinSize(minSize);
            ApplicationView.GetForCurrentView().TryResizeView(desiredSize);
        }

        private bool isRenderingDevice;

        private void MediaDevice_DefaultAudioRenderDeviceChanged(object sender, Object args)
        {

            addLog($"MediaDevice_DefaultAudioRenderDeviceChanged()");
            try
            {
                var lb = LinphoneBase.Instance;
                if (lb.linphoneCore.CallsNb == 0 && !isRenderingDevice)
                {
                    isRenderingDevice = true;
                    addLog($"ReloadSoundDevices()");
                    lb.linphoneCore.ReloadSoundDevices();
                    new Task(() => { setAudioDevices(); }).Start();

                }

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private async void App_CloseRequested(object sender, SystemNavigationCloseRequestedPreviewEventArgs e)
        {
            addLog("App_CloseRequested()");

            var deferral = e.GetDeferral();
            var dialog = new MessageDialog((string)Xamarin.Forms.Application.Current.Resources["exit_description"], (string)Xamarin.Forms.Application.Current.Resources["exit_title"]);
            var confirmCommand = new UICommand((string)Xamarin.Forms.Application.Current.Resources["yes"]);
            var cancelCommand = new UICommand((string)Xamarin.Forms.Application.Current.Resources["no"]);
            dialog.Commands.Add(confirmCommand);
            dialog.Commands.Add(cancelCommand);

            if (await dialog.ShowAsync() == cancelCommand)
            {
                //cancel close by handling the event
                e.Handled = true;
            }
            deferral.Complete();
        }

        private void Current_Activated(object sender, Windows.UI.Core.WindowActivatedEventArgs e)
        {
            var sd = SharedData.Instance;
            switch (e.WindowActivationState)
            {
                case CoreWindowActivationState.CodeActivated:
                case CoreWindowActivationState.PointerActivated:
                    addLog("forground true");
                    sd.isUWPForground = true;
                    if (sd.shouldRestart && LinphoneBase.Instance.linphoneCore.CallsNb == 0)
                    {
                        // DisplayRestartDialog();
                        addLog("try Restart");
                        CoreApplication.RequestRestartAsync("reset subscirbe");
                    }

                    break;

                case CoreWindowActivationState.Deactivated:
                    addLog("forground false");
                    sd.isUWPForground = false;

                    break;
            }
        }


        public async Task setFullTrustAppContract()
        {
            if (ApiInformation.IsApiContractPresent("Windows.ApplicationModel.FullTrustAppContract", 1, 0))
            {
                Process process = Process.GetCurrentProcess();
                process.PriorityBoostEnabled = true;
                process.PriorityClass = ProcessPriorityClass.High;
                ApplicationData.Current.LocalSettings.Values["processID"] = process.Id;
                App.AppServiceConnected += AppServiceConnected;
                await PreventFromSuspending();
                await FullTrustProcessLauncher.LaunchFullTrustProcessForCurrentAppAsync();
                addLog("processID: " + process.Id);
            }
        }

        private async Task uleaDialogAsync()
        {
            UleaDialog u = new UleaDialog();
            var result = await u.ShowAsync();
        }

        public async Task PreventFromSuspending()
        {
            addLog("PreventFromSuspending()");
            ExtendedExecutionForegroundSession newSession = new ExtendedExecutionForegroundSession();
            newSession.Reason = ExtendedExecutionForegroundReason.Unconstrained;
            newSession.Revoked += SessionRevoked;

            ExtendedExecutionForegroundResult result = await newSession.RequestExtensionAsync();
            addLog("PreventFromSuspending() result: " + result);
            switch (result)
            {
                case ExtendedExecutionForegroundResult.Allowed:
                    AlertHelper.Instance.updateSuspandedBadge(false);
                    _session = newSession;
                    break;
                default:
                case ExtendedExecutionForegroundResult.Denied:
                    newSession.Dispose();
                    break;
            }
        }

        private void SessionRevoked(object sender, ExtendedExecutionForegroundRevokedEventArgs args)
        {
            addLog("SessionRevoked(), reason: " + args.Reason);
            if (_session != null)
            {
                _session.Revoked -= SessionRevoked;
                _session.Dispose();
                _session = null;
            }
        }

        private void AppServiceConnected(object sender, Windows.ApplicationModel.AppService.AppServiceTriggerDetails e)
        {
            addLog("AppServiceConnected()");
            e.AppServiceConnection.RequestReceived += AppServiceConnection_RequestReceived;
        }

        private string FetchDigitsOnlyFromPhoneNumber(string formattedNumber)
        {
            addLog($"FetchDigitsOnlyFromPhoneNumber(), clipBoardText is: {formattedNumber}");

            try
            {
                string actualNumber = formattedNumber.Trim().Split('%')[0];
                // actualNumber = formattedNumber;
                var addPrefix = actualNumber.StartsWith("+");

                actualNumber = actualNumber.Replace("(", string.Empty);
                actualNumber = actualNumber.Replace(")", string.Empty);
                actualNumber = actualNumber.Replace("-", string.Empty);
                actualNumber = actualNumber.Replace(" ", string.Empty); //Blank
                actualNumber = actualNumber.Replace(".", string.Empty);
                actualNumber = actualNumber.Replace("+", string.Empty);
                return addPrefix ? "+" + actualNumber : actualNumber;
            }
            catch (Exception ex)
            {
                return formattedNumber;
            }
        }


        private async void AppServiceConnection_RequestReceived(AppServiceConnection sender, AppServiceRequestReceivedEventArgs args)
        {
            try
            {
                var result = "OK";
                AppServiceDeferral messageDeferral = args.GetDeferral();
                ICallsService cs;
                if (SharedData.Instance.isControlMode)
                    cs = ControlModeService.Instance;
                else
                    cs = CallService.Instance;

                int id = (int)args.Request.Message["ID"];
                addLog($"AppServiceConnection_RequestReceived(), id is: {id}");
                switch (id)
                {
                    case 1000:
                        addLog($"sessionLockedChanged, is lock: {(bool)args.Request.Message["isLocked"]}");
                        SharedData.Instance.isUWPSessionLocked = (bool)args.Request.Message["isLocked"];
                        break;
                    case 1001:
                        cs.answerCall(false);
                        break;
                    case 1002:
                        cs.terminateCall();
                        break;
                    case 1003:
                        await Dispatcher.RunAsync(CoreDispatcherPriority.Normal,
                               async () =>
                               {
                                   try
                                   {
                                       var clipBoardText = await Clipboard.GetTextAsync();
                                       if (clipBoardText != null && clipBoardText.Length > 0)
                                       {
                                           clipBoardText = FetchDigitsOnlyFromPhoneNumber(clipBoardText);
                                           addLog($"AppServiceConnection_RequestReceived(), trimedclipBoardText is: {clipBoardText}");
                                           CallService.Instance.callAsync(clipBoardText, clipBoardText, false);
                                           Clipboard.SetTextAsync("");
                                       }
                                       else
                                           AeonixInfoService.Instance.fireUiMessage("Nothing was selected, please highlight a phone number, and try again", "", 5, false);

                                   }
                                   catch (Exception e)
                                   {

                                   }

                               });
                        break;
                    case 1004:

                        var commamdArr = args.Request.Message["command"].ToString().Split(":");
                        addLog($"tapi command: {commamdArr[0]}");
                        if (LoginService.Instance.registrationProcess.CurrentState == MyRegistrationState.AfterAeonix)
                        {

                            switch (commamdArr[0])
                            {
                                case "CALL":
                                    await Dispatcher.RunAsync(CoreDispatcherPriority.High,
async () =>
{
    CallService.Instance.callAsync(commamdArr[1], commamdArr[1], false, commamdArr[1]);
});
                                    result = $"CALLREP:{commamdArr[2]}:OK";
                                    break;
                                case "CLOSE":
                                    await Dispatcher.RunAsync(CoreDispatcherPriority.High,
async () =>
{
    cs.terminateCall();
});
                                    result = $"CLOSEREP:{commamdArr[1]}:OK";
                                    break;
                                case "STATUS":
                                    await Dispatcher.RunAsync(CoreDispatcherPriority.High,
async () =>
{
    result = $"STATUSREP:{commamdArr[1]}:{cs.getStatus()}";
});
                                    //var status = cs.getStatus();
                                    //result = $"STATUSREP:{commamdArr[1]}:{status}";
                                    break;
                                case "HOLD":
                                    var s = cs.getStatus();
                                    if (s.Equals("CONNECTED"))
                                    {
                                        await Dispatcher.RunAsync(CoreDispatcherPriority.Normal,
async () =>
{
    cs.toggleHold();
});

                                        result = $"HOLDREP:{commamdArr[1]}:OK";
                                    }
                                    else if (s.Equals("HOLD"))
                                    {
                                        result = $"HOLDREP:{commamdArr[1]}:OK";
                                    }
                                    else
                                    {
                                        result = $"HOLDREP:{commamdArr[1]}:NO_CALL";
                                    }
                                    break;
                                case "RETRIVE":
                                    var s2 = cs.getStatus();
                                    if (s2.Equals("HOLD"))
                                    {
                                        await Dispatcher.RunAsync(CoreDispatcherPriority.Normal,
async () =>
{
    cs.toggleHold();
});

                                        result = $"RETRIVEREP:{commamdArr[1]}:OK";
                                    }
                                    else if (s2.Equals("CONNECTED"))
                                    {
                                        result = $"RETRIVEREP:{commamdArr[1]}:OK";
                                    }
                                    else
                                    {
                                        result = $"RETRIVEREP:{commamdArr[1]}:NO_CALL";
                                    }
                                    break;


                            }
                        }
                        else
                        {
                            switch (commamdArr[0])
                            {
                                case "CALL":
                                    result = $"CALLREP:{commamdArr[2]}:NO_AEONIX_CONNCT";
                                    break;
                                case "CLOSE":
                                    result = $"CLOSEREP:{commamdArr[1]}:NO_CALL";
                                    break;
                                case "STATUS":
                                    result = $"STATUSREP:{commamdArr[1]}:NO_CALL";
                                    break;
                                case "HOLD":
                                    result = $"HOLDREP:{commamdArr[1]}:NO_CALL";
                                    break;
                                case "RETRIVE":
                                    result = $"RETRIVEREP:{commamdArr[1]}:NO_CALL";
                                    break;
                            }
                        }
                        break;
                    default:
                        break;
                }
                ValueSet commandValueSet = new ValueSet();
                commandValueSet.Add("result", result);
                try
                {
                    await args.Request.SendResponseAsync(commandValueSet);
                }
                catch (Exception err)
                {
                    addLog(err.ToString());
                }
                finally
                {
                    messageDeferral.Complete();
                }

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
            finally
            {
                // we no longer need the connection
                addLog("com service deferral completed");
                App.AppServiceDeferral?.Complete();
                App.Connection = null;
            }


        }

        private bool isBusyLoadVideoView = false;

        public async Task onVideoStatusChangedAsync(bool isvideo)
        {
            addLog($"onVideoStatusChangedAsync(), should be video: {isvideo}, is video screen : {isVideoScreen}");
            if (isvideo)
            {
                if (!isVideoScreen)
                {
                    if (!isBusyLoadVideoView)
                    {
                        isBusyLoadVideoView = true;
                        isVideoScreen = await ApplicationViewSwitcher.TryShowAsStandaloneAsync(videoLayoutId);
                        isBusyLoadVideoView = false;
                    }
                    else
                        addLog($"Busy Load VideoView from last call");

                    addLog($"onVideoStatusChangedAsync() isVideoScreen: {isVideoScreen}");
                }
            }
            else
            {
                if (isVideoScreen)
                {
                    try
                    {
                        await videoView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                                            {
                                                videoView.CoreWindow.Close();
                                            });
                        isVideoScreen = false;
                        addLog($"onVideoStatusChangedAsync() isVideoScreen: {isVideoScreen}");
                        setPendingVideoViewLayout();
                    }
                    catch (Exception e)
                    {
                        addLog("onVideoStatusChanged: " + e);
                    }
                }
            }
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "MainAPPUWP");
        }

        public async Task setPendingVideoViewLayout()
        {
            try
            {
                addLog("setPendingVideoViewLayout()");
                videoView = CoreApplication.CreateNewView();

                await videoView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {

                    Grid r = new Grid();
                    // LayoutDesign(r);
                    r.Background = new SolidColorBrush(Colors.Black);
                    var lc = LinphoneBase.Instance.linphoneCore;
                    SwapChainPanel nativeVideoWindowId = new SwapChainPanel();

                    nativeVideoWindowId.HorizontalAlignment = HorizontalAlignment.Stretch;
                    nativeVideoWindowId.VerticalAlignment = VerticalAlignment.Stretch;

                    r.Children.Add(nativeVideoWindowId);
                    lc.NativeVideoWindowId = nativeVideoWindowId;
                    addLog($"video device is {lc.VideoDevice}");

                    if (lc.VideoDevice != "StaticImage: Static picture")
                    {
                        SwapChainPanel nativePreviewWindowId = new SwapChainPanel();
                        nativePreviewWindowId.Width = 180;
                        nativePreviewWindowId.Height = 180;
                        nativePreviewWindowId.Margin = new Thickness(5, 5, 5, 5);
                        nativePreviewWindowId.HorizontalAlignment = HorizontalAlignment.Left;
                        nativePreviewWindowId.VerticalAlignment = VerticalAlignment.Top;

                        r.Children.Add(nativePreviewWindowId);
                        lc.NativePreviewWindowId = nativePreviewWindowId;

                    }
                    Window.Current.Content = r;
                    // You have to activate the window in order to show it later.
                    Window.Current.Activate();
                    videoLayoutId = ApplicationView.GetForCurrentView().Id;
                });

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

    }
}
