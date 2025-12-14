using System;
using Xamarin.Forms;
using LinphoneXamarin.Services;
using LinphoneXamarin.Entities;

using Linphone;
using LinphoneXamarin.styles;
using System.Diagnostics;
using System.Collections.Generic;
using LinphoneXamarin.Util;
#if __IOS__
using LinphoneXamarin.MyCallKit;
#endif
using static LinphoneXamarin.Util.MySendRequestHelper;
using System.Threading.Tasks;
using System.Threading;
using Xamarin.Forms.Xaml;
using Plugin.Vibrate;
using System.Runtime.CompilerServices;
using Device = Xamarin.Forms.Device;
using Xamarin.Essentials;
using Acr.UserDialogs;
using ImageCircle.Forms.Plugin.Abstractions;
using System.Windows.Input;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MainPage : GradientView, CallsListener, MyConferenceCallListener, UIVideoListener, MYAudioListener, UIMessageListener, LoginRegistrationListener
    {
        ICallsService callService;
        public ICommand endCallClickedCommand { get; private set; }
        public ICommand answerCallClickedCommand { get; private set; }
        List<MyCall> callsList;
        List<Entities.Contact> conferenceParticipates;
        DateTime dt;
        string phoneNumber = "";
        private bool isLoadingConference = false;


        public MainPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            endCallClickedCommand = new Command<string>(OnTerminateByCallId);
            answerCallClickedCommand = new Command<string>(answerCallByCallId);
            stack_layout.BindingContext = this;
            dt = new DateTime(1970, 1, 1);
            callService = SharedData.Instance.getCallService();
            if (SharedData.Instance.isControlMode)
                video.IsEnabled = false;

            callsList = callService.getMyCalls();
            conferenceParticipates = new List<Entities.Contact>();
            conferenceParticipates.Add(new Entities.Contact("", "", "", "", null, null, 0, ContactType.Unknown));

        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            addLog("OnAppearing callview page");
            var aeonixInfoService = AeonixInfoService.Instance;
            var loginService = LoginService.Instance;
            loginService.loginRegistrationUiListener2 = this;
            if (loginService.registrationProcess.CurrentState != MyRegistrationState.AfterAeonix)
                this.onLoginFailed(LoginError.Reconnect);

            MyAudioManager.Instance._MYAudioListener = this;
            var cs = CallService.Instance;
            cs.uIVideoListener = this;
            callService.setMyConferenceCallListener(this);
            callService.setCallsListener(this);
            callService.setMYAudioListener(this);
            aeonixInfoService.uIInfoListener2 = this;
            SharedData.Instance.isCallView = true;
            onAudioChanged(MyAudioManager.Instance.myAudioState);
            this.setActionsStatus();
            updateCallTimer();
            updateInfoLbls();
            updateImagesPanel();
#if __IOS__
            if (callsList.Count > 0 && callsList[0] != null)
                setMuteColor(callsList[0].isMute);
#endif

#if WINDOWS_UWP
            Windows.UI.Xaml.Window.Current.Content.KeyDown += Window_KeyDown;
            Windows.UI.Xaml.Window.Current.SizeChanged += onWindoSizeChanged;
#endif
        }



#if WINDOWS_UWP

        private void Window_KeyDown(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (!dialPad.IsVisible)
            {
                addLog("you pressed: " + e.OriginalKey);

                switch (e.OriginalKey)
                {
                    case Windows.System.VirtualKey.Number0:
                    case Windows.System.VirtualKey.NumberPad0:
                        number.Text = "0";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number1:
                    case Windows.System.VirtualKey.NumberPad1:
                        number.Text = "1";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number2:
                    case Windows.System.VirtualKey.NumberPad2:
                        number.Text = "2";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number3:
                    case Windows.System.VirtualKey.NumberPad3:
                        number.Text = "3";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number4:
                    case Windows.System.VirtualKey.NumberPad4:
                        number.Text = "4";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number5:
                    case Windows.System.VirtualKey.NumberPad5:
                        number.Text = "5";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number6:
                    case Windows.System.VirtualKey.NumberPad6:
                        number.Text = "6";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number7:
                    case Windows.System.VirtualKey.NumberPad7:
                        number.Text = "7";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number8:
                    case Windows.System.VirtualKey.NumberPad8:
                        number.Text = "8";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Number9:
                    case Windows.System.VirtualKey.NumberPad9:

                        number.Text = "9";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Multiply:
                        number.Text = "*";
                        onShowDialPad(null, null);
                        break;
                    case Windows.System.VirtualKey.Shift:
                        onShowDialPad(null, null);
                        break;
                }

            }
        }

        public void onWindoSizeChanged(Object sender, Windows.UI.Core.WindowSizeChangedEventArgs args)
        {
            addLog("SizeChanged(): " + args.Size.Width + " , " + args.Size.Height); ;

            if (args.Size.Height > 550 && callsList != null && callsList.Count > 0 && callsList[0] != null)
                imagesPanel.IsVisible = true;

            else
                imagesPanel.IsVisible = false;
        }
#endif

        protected override void OnDisappearing()
        {
            addLog("OnDisappearing callview page");
            base.OnDisappearing();
            this.BindingContext = null;
            callsList = null;
#if WINDOWS_UWP
            Windows.UI.Xaml.Window.Current.Content.KeyDown -= Window_KeyDown;
            Windows.UI.Xaml.Window.Current.SizeChanged -= onWindoSizeChanged;
#endif

            var aeonixInfoService = AeonixInfoService.Instance;
            aeonixInfoService.uIInfoListener2 = null;
            var loginService = LoginService.Instance;
            var cs = CallService.Instance;
            cs.uIVideoListener = null;
            callService.setMYAudioListener(null);
            callService.setCallsListener(null);
            callService.setMyConferenceCallListener(null);
            MyAudioManager.Instance._MYAudioListener = null;
            LoginService.Instance.loginRegistrationUiListener2 = null;
            SharedData.Instance.isCallView = false;
            stopProximity();
#if ANDROID
            if (callsList != null && callsList.Count > 0 && callsList[0] != null && callsList[0].state == CallState.StreamsRunning && callsList[0].isVideo)
            {
                //active video call
                OnVideoClicked(null, null);
            }
            else
            {
                //just to make sure
                var x = Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity as VideoListener;
                x.removeVideo();
            }
#endif
        }

        void startProximity()
        {
#if ANDROID
            var x = Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity as MySensorListener;
            x.startProximity();
#endif

#if __IOS__
            AppDelegate.startProximity();
#endif
        }

        void stopProximity()
        {
#if ANDROID
            var y = Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity as MySensorListener;
            y.stopProximity();
#endif
#if __IOS__
            AppDelegate.stopProximity();
#endif
        }

        public void onListUpdated(List<MyCall> list)
        {
            addLog($"onListUpdated");
            this.callsList = list;
            Device.BeginInvokeOnMainThread(() =>
            {
                this.updateInfoLbls();
                this.setActionsStatus();
            });
        }

        public void onTransfered(List<MyCall> list)
        {
            addLog("onTransfered ");
            this.callsList = list;
            Device.BeginInvokeOnMainThread(() =>
            {
                updateImagesPanel();
                updateInfoLbls();
            });
        }

        public void onBackClicked(object sender, EventArgs e)
        {
            Navigation.PopAsync();
        }

        public void onEstablished(List<MyCall> list)
        {
            addLog("onEstablished ");
            this.callsList = list;
            Device.BeginInvokeOnMainThread(() =>
            {
                updateInfoLbls();
            });
        }

        public void onDelivered(List<MyCall> list)
        {
            addLog("onDelivered ");
            this.callsList = list;
            Device.BeginInvokeOnMainThread(() =>
            {
                updateInfoLbls();
                updateImagesPanel();
                setActionsStatus();
            });
        }

        public void onCurrentCallChanged(List<MyCall> list)
        {
            addLog("onCurrentCallChanged");
            this.callsList = list;
            Device.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    updateInfoLbls();
                    updateImagesPanel();
                }
                catch (Exception e)
                {
                    addLog(e.ToString());
                }
            });
        }

        private void setConfImagePanel()
        {
            if (conferenceParticipates != null && conferenceParticipates.Count > 1)
            {
                addLog($"conferenceParticipates length {conferenceParticipates.Count}");
                imagesPanel.WidthRequest = conferenceParticipates.Count * 70;
                for (var i = 0; i < conferenceParticipates.Count; i++)
                {
                    addLog($"conferenceParticipates {conferenceParticipates[i].displayName}");
                    addLog($"conferenceParticipates index {i}");
                    if (i == 3)
                    {
                        Image image = new Image();
                        image.HeightRequest = 80;
                        image.WidthRequest = 80;
                        image.Source = "confframe.png";
                        Label label = new Label();
                        if (conferenceParticipates != null)
                            label.Text = $"+{conferenceParticipates.Count - i}";

                        label.FontSize = 28;
                        label.TextColor = Color.White;
                        label.FontAttributes = FontAttributes.Bold;
                        label.VerticalTextAlignment = TextAlignment.Center;
                        label.HorizontalTextAlignment = TextAlignment.Center;
                        label.GestureRecognizers.Add(
                 new TapGestureRecognizer()
                 {
                     Command = new Command(() =>
                     {
                         onConfPanelToggled(null, null);
                     })
                 });
                        imagesPanel.Children.Add(image, i, i + 2, 0, 1);
                        imagesPanel.Children.Add(label, i, i + 2, 0, 1);
                        break;
                    }

                    CircleImage contacImage = new CircleImage();
                    contacImage.Source = conferenceParticipates[i].image;

                    contacImage.WidthRequest = 80;
                    contacImage.HeightRequest = 80;
                    contacImage.BorderColor = Color.FromHex("#142665");
                    contacImage.BorderThickness = 1;
                    contacImage.Margin = 8;
                    contacImage.GestureRecognizers.Add(
      new TapGestureRecognizer()
      {
          Command = new Command(() =>
          {
              onConfPanelToggled(null, null);
          })
      });
                    imagesPanel.Children.Add(contacImage, i, i + 2, 0, 1);

                    var displayName = new Label();

                    var trimmedName = conferenceParticipates[i].displayName.Length > 6 ? conferenceParticipates[i].displayName.Substring(0, 6) + ".." : conferenceParticipates[i].displayName;
                    displayName.Text = $"{trimmedName}";
                    displayName.FontSize = 16;
                    displayName.TextColor = Color.White;
                    displayName.VerticalOptions = LayoutOptions.End;
                    displayName.HorizontalOptions = LayoutOptions.Center;
                    imagesPanel.Children.Add(displayName, i, i + 2, 0, 1);
                }
            }
            else
            {
                Image image = new Image();

                image.HeightRequest = 100;
                image.WidthRequest = 100;
                image.Source = "confframe.png";
                Label label = new Label();
                if (callsList[0].conferenceParticipates != null)
                    label.Text = $"{(string)Application.Current.Resources["conference"]}\n{callsList[0].conferenceParticipates.Count}";

                label.FontSize = 22;
                label.TextColor = Color.White;
                label.FontAttributes = FontAttributes.Bold;
                label.VerticalTextAlignment = TextAlignment.Center;
                label.HorizontalTextAlignment = TextAlignment.Center;
                label.GestureRecognizers.Add(
         new TapGestureRecognizer()
         {
             Command = new Command(() =>
             {
                 onConfPanelToggled(null, null);
             })
         });

                imagesPanel.Children.Add(image, 0, 0);
                imagesPanel.Children.Add(label, 0, 0);

            }
        }

        private void setSingleImagePanel()
        {
            CircleImage contacImage = new CircleImage();
            contacImage.Source = callsList[0].image;
            contacImage.WidthRequest = 90;
            contacImage.HeightRequest = 90;
            imagesPanel.Children.Add(contacImage, 0, 0);
        }

        private void setMuliImagePanel()
        {
            imagesPanel.WidthRequest = callsList.Count * 70;
            for (var i = callsList.Count - 1; i >= 0; i--)
            {
                CircleImage contacImage = new CircleImage();
                if (callsList[i].isInConference)
                    contacImage.Source = "confframe.png";
                else
                    contacImage.Source = callsList[i].image;

                contacImage.WidthRequest = 80;
                contacImage.HeightRequest = 80;
                contacImage.BorderColor = Color.FromHex("#142665");
                contacImage.BorderThickness = 1;
                contacImage.Margin = 8;
                if (!callsList[i].isCurrentCall)
                {
                    contacImage.TabIndex = i;
                    contacImage.GestureRecognizers.Add(
       new TapGestureRecognizer()
       {
           Command = new Command(() =>
           {
               onSwap(contacImage.TabIndex);
           })
       });
                }
                if (callsList[i].isCurrentCall && callsList[i].isInConference)
                {
                    contacImage.GestureRecognizers.Add(
      new TapGestureRecognizer()
      {
          Command = new Command(() =>
          {
              onConfPanelToggled(null, null);
          })
      });
                }

                imagesPanel.Children.Add(contacImage, i, i + 2, 0, 1);

                var callStateImage = new Image();
                switch (callsList[i].state)
                {
                    case CallState.Paused:
                        callStateImage.Source = "hold_dark.png";
                        break;
                    case CallState.StreamsRunning:
                    case CallState.Resuming:
                        callStateImage.Source = "current_call.png";
                        break;
                    default:
                        callStateImage.Source = "";
                        break;
                }
                callStateImage.HeightRequest = 20;
                callStateImage.WidthRequest = 20;
                callStateImage.VerticalOptions = LayoutOptions.Start;
                callStateImage.HorizontalOptions = LayoutOptions.Center;
                imagesPanel.Children.Add(callStateImage, i, i + 2, 0, 1);


                var displayName = new Label();
                if (callsList[i].isInConference)
                    displayName.Text = $"{(string)Application.Current.Resources["conference"]}";
                else
                {
                    var trimmedName = callsList[i].name.Length > 6 ? callsList[i].name.Substring(0, 6) + ".." : callsList[i].name;
                    displayName.Text = $"{trimmedName}";
                }
                displayName.FontSize = 16;
                displayName.TextColor = callsList[i].isCurrentCall ? Color.White : Color.WhiteSmoke;
                displayName.VerticalOptions = LayoutOptions.End;
                displayName.HorizontalOptions = LayoutOptions.Center;
                imagesPanel.Children.Add(displayName, i, i + 2, 0, 1);
            }
        }

        private void updateImagesPanel()
        {
            try
            {
                addLog("updateImagesPanel()");
                imagesPanel.Children.Clear();
                if (callsList != null && callsList.Count > 0)
                {
                    if (callsList.Count == 1)
                    {
                        if (callsList[0].isInConference)
                        {
                            setConfImagePanel();
                        }
                        else
                        {
                            setSingleImagePanel();
                        }
                    }
                    else
                    {
                        setMuliImagePanel();
                    }
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private void updateInfoLbls()
        {
            addLog("updateInfoLbls");
            if (callsList != null && callsList.Count > 0 && callsList[0] != null)
            {
                if (callsList[0].isInConference)
                {
                    statelbl.Text = "";
                    namelbl.Text = "";
                    aliaslbl.Text = "";
                }
                else
                {
                    if (callsList.Count > 1 && callsList[0].state == CallState.IncomingReceived)
                        return;

                    statelbl.Text = MyEnumHelper.Instance.getCallStateAsString(callsList[0].state);
                    if (callsList[0].isHeld)
                        statelbl.Text = (string)Application.Current.Resources["held"];

                    namelbl.Text = callsList[0].name;

                    if (callsList[0].alias.IndexOf("MSG") == -1)//handle voice message display
                        aliaslbl.Text = callsList[0].alias;

                }
            }
        }

        private void setActionsStatus()
        {
            if (callsList != null && callsList.Count > 0 && callsList[0] != null)
            {
                addLog($"setActionsStatus, state is: {callsList[0].state}");
                moreContainer.IsVisible = false;
                if (callsList[0].isInConference)
                {
                    setconferenceMode();
                    componentVisibiltyHandler(ActionBarComponent.Conference);
                }
                else
                {
                    this.BindingContext = callsList[0];
                    Console.WriteLine("omer407: status:  " + callsList[0].state);
                    switch (callsList[0].state)
                    {
                        case CallState.IncomingReceived:
                        case CallState.IncomingEarlyMedia:
                            setAnswerMode();
                            componentVisibiltyHandler(ActionBarComponent.Default);
                            break;
                        case CallState.OutgoingProgress:
                        case CallState.OutgoingRinging:
                        case CallState.OutgoingEarlyMedia:
                            setOutgoingMode();
                            componentVisibiltyHandler(ActionBarComponent.Default);
                            break;
                        case CallState.StreamsRunning:
                        case CallState.Paused:
                        case CallState.PausedByRemote:
                            incomingCallPanel.IsVisible = false;
                            setStreamMode();
                            componentVisibiltyHandler(ActionBarComponent.Default);
                            break;
                    }
                }
            }

        }

        private void OnAnswerClicked(object sender, EventArgs e)
        {

            addLog("OnAnswerClicked");
            callService.answerCall(false);
            CrossVibrate.Current.Vibration();
        }

        private void OnAnswerTerminateClicked(object sender, EventArgs e)
        {
            try
            {
                callService.answerCall(false);
                if (callsList.Count > 1)
                    callService.terminateCallByCallID(callsList[1].callid);
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
        }

        private void OnVideoAnswerClicked(object sender, EventArgs e)
        {
            callService.answerCall(true);
            CrossVibrate.Current.Vibration();
        }

        private void OnMoreClicked(object sender, EventArgs e)
        {
            moreContainer.IsVisible = !moreContainer.IsVisible;
        }

        private void OnTerminateClicked(object sender, EventArgs e)
        {
            addLog("OnTerminateClicked()");
            callService.terminateCall();
            CrossVibrate.Current.Vibration();
        }

        public void OnTerminateByCallId(string callid)
        {
            addLog($"OnTerminateByCallId(), {callid}");
            callService.terminateCallByCallID(callid);
        }

        public void answerCallByCallId(string callid)
        {
            addLog($"answerCallByCallId(), {callid}");
            callService.answerCallByCallId(callid);
        }

        private void componentVisibiltyHandler(ActionBarComponent actionBarComponent)
        {

            Device.BeginInvokeOnMainThread(() =>
            {
                switch (actionBarComponent)
                {
                    case ActionBarComponent.Conference:
                        controlGrid.IsVisible = true;
                        dialPad.IsVisible = false;
                        break;
                    case ActionBarComponent.DialPad:
                        dialPad.IsVisible = !dialPad.IsVisible;
                        controlGrid.IsVisible = !dialPad.IsVisible;
                        if (dialPad.IsVisible)
                        {
                            Device.StartTimer(TimeSpan.FromMilliseconds(400), () =>
                                                        {
                                                            number.Focus();
                                                            return false;
                                                        });
                        }
                        break;
                    default:


                        confPanel.IsVisible = false;
                        dialPad.IsVisible = false;
                        controlGrid.IsVisible = true;
#if WINDOWS_UWP

                        if (Windows.UI.Xaml.Window.Current.CoreWindow.Bounds.Height < 510)
                        {
                            infoPanel.IsVisible = false;

                        }
                        else
                        {
                            infoPanel.IsVisible = true;

                        }
#else

#endif
                        break;
                }
            });
        }

        private void onDoTransfer(object sender, ItemTappedEventArgs e)
        {
            MyCall selected = e.Item as MyCall;
            if (!selected.isCurrentCall)
                callService.transfer(selected);
            componentVisibiltyHandler(ActionBarComponent.Default);
        }

        private void onConferenceClicked(object sender, EventArgs e)
        {
            moreContainer.IsVisible = false;
            if (callsList.Count > 1)
            {
                if (!isLoadingConference)
                {
                    statelbl.Text = (string)Application.Current.Resources["connecting"];
                    isLoadingConference = true;
                    callService.CreateConference();
                    if (!SharedData.Instance.isControlMode)
                    {
                        new Task(() =>
                        {
                            Thread.Sleep(7000);
                            try
                            {
                                if (isLoadingConference)
                                {
                                    Device.BeginInvokeOnMainThread(() =>
                                     {
                                         if (callsList.Count > 1)
                                         {
                                             statelbl.Text = "conference Can't Initiate";
                                             callsList[0].isInConference = false;
                                             isLoadingConference = false;
                                             componentVisibiltyHandler(ActionBarComponent.Default);
                                         }
                                     });

                                }
                            }
                            catch (Exception err)
                            {
                                addLog(err.ToString());
                            }

                        }).Start();
                    }
                }
            }
            else
            {
                addLog("conference button should not appear when call list length is " + callsList.Count);
            }

        }

        private void onTransfer(object sender, EventArgs e)
        {
            moreContainer.IsVisible = false;
            var result = callsList.Find(delegate (MyCall c)
         {
             return !c.isCurrentCall;
         });
            if (result != null)
            {
                callService.transfer(result);
            }

        }

        private void onSwap(object sender, EventArgs e)
        {
            moreContainer.IsVisible = false;
            callService.switchCurrentCall();
        }

        private void onSwap(int index)
        {
            try
            {
                addLog($"tabIndex is: {index}");
                moreContainer.IsVisible = false;
                callService.switchCurrentCallByCallid(callsList[index].callid);
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        private void OnVideoClicked(object sender, EventArgs e)
        {
            moreContainer.IsVisible = false;
            if (callsList[0].isVideo)
            {
                callsList[0].isPendingVideo = false;
                CallService.Instance.OnVideoClicked(false);
            }
            else
            {
                callsList[0].isPendingVideo = !callsList[0].isPendingVideo;
                CallService.Instance.OnVideoClicked(true);
            }
            setVideoColor();
        }

        private void onMute(object sender, EventArgs e)
        {

#if __IOS__
            ProviderDelegate.Instance.reportMuteCall(callsList[0].uuid);
#else
            callService.onMuteToggle();
#endif

        }

        private void OnCollaborationClicked(object sender, EventArgs e)
        {
            AeonixInfoService.Instance.startCollaboration("CALL", null, callsList[0].callid);
        }

        private void OnHoldClicked(object sender, EventArgs e)
        {
            callService.toggleHold();
        }

        private void onBT(object sender, EventArgs e)
        {
            audioContainer.IsVisible = false;
            if (MyAudioManager.Instance.myAudioState != MYAudioState.BT)
                MyAudioManager.Instance.setAudioState(MYAudioState.BT, true);
            else
                MyAudioManager.Instance.setAudioState(MYAudioState.HEARPEACE, true);
        }

        private void onSpeaker(object sender, EventArgs e)
        {
            audioContainer.IsVisible = false;
            var am = MyAudioManager.Instance;
            if (am.myAudioState != MYAudioState.SPEAKER)
                am.setAudioState(MYAudioState.SPEAKER, true);
        }

        private void onHearPeace(object sender, EventArgs e)
        {
            audioContainer.IsVisible = false;
            var am = MyAudioManager.Instance;
            if (am.myAudioState != MYAudioState.HEARPEACE)
                am.setAudioState(MYAudioState.HEARPEACE, true);
        }

        private void onSpeakerClicked(object sender, EventArgs e)
        {
            audioContainer.IsVisible = !audioContainer.IsVisible;
        }

        private void setMuteColor(bool isMute)
        {
            muteBtn.Source = isMute ? "mute_active.png" : "mute.png";
        }

        private void setVideoColor()
        {
            if (callsList != null && callsList[0] != null)
            {
                if (callsList[0].isVideo)
                {
                    // video.TextColor = Color.DarkBlue;
                    video.Source = "video_active.png";
                    videoLbl.Text = (string)Application.Current.Resources["video"];
                }
                else if (callsList[0].isPendingVideo)
                {
                    // video.TextColor = Color.Orange;
                    video.Source = "video_active.png";
                    videoLbl.Text = (string)Application.Current.Resources["pending"];
                }
                else
                {
                    //  video.TextColor = Color.White;
                    video.Source = "video.png";
                    videoLbl.Text = (string)Application.Current.Resources["video"];
                }
            }
        }

        private void setHoldColor()
        {
            if (callsList != null && callsList[0] != null)
            {
                hold.Source = callsList[0].state == CallState.Paused ? "hold_active.png" : "hold.png";
                if (callsList.Count > 1)
                    updateImagesPanel();
            }
        }

        private void onAddcall(object sender, EventArgs e)
        {

            Navigation.PopToRootAsync();
        }

        private void onShowDialPad(object sender, EventArgs e)
        {
            componentVisibiltyHandler(ActionBarComponent.DialPad);
        }

        private void onConfPanelToggled(object sender, EventArgs e)
        {
            confPanel.IsVisible = !confPanel.IsVisible;
        }

        private void onCancelDialPad(object sender, EventArgs e)
        {
            componentVisibiltyHandler(ActionBarComponent.Default);
        }

        private void onDialPadBtnClicked(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            number.Text += btn.Text;
        }

        private void onDialEntryChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (e.OldTextValue != null && e.NewTextValue != null)
                {
                    addLog($"onDialEntryChanged(),old value: {e.OldTextValue}, new value: {e.NewTextValue}");
                    if (e.NewTextValue.Length > e.OldTextValue.Length)
                        callService.SendDtmf(e.NewTextValue.Substring(e.NewTextValue.Length - 1));
                }
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }

        }
        private void clear(object sender, EventArgs e)
        {
            if (phoneNumber.Length > 0)
            {
                phoneNumber = phoneNumber.Substring(0, phoneNumber.Length - 1);
                number.Text = phoneNumber;

            }

        }

        private void setAnswerMode()
        {
            addLog("setAnswerMode");
            try
            {
                controlGrid.Children.Clear();
                var allIncomingCalls = new List<MyCall>();
                foreach (var i in callsList)
                {
                    if (i.state == CallState.IncomingReceived)
                        allIncomingCalls.Add(i);
                }
                if (allIncomingCalls.Count > 1)
                {
                    incomingCallPanel.IsVisible = true;
                    incomingListView.ItemsSource = allIncomingCalls;
                    foreach (var i in callsList)
                        addLog($"alias:{i.alias}, callid: {i.callid}");
                }
                else
                {
                    incomingCallPanel.IsVisible = false;
#if __IOS__
                if (callsList.Count > 1 && !callsList[0].isPendingIncoming && !callsList[1].isPendingIncoming)
                {
                    controlGrid.Children.Add(Answer, 1, 2);
                    controlGrid.Children.Add(Terminate, 3, 2);
                    controlGrid.Children.Add(AnswerAndTerminate, 0, 2);
                    controlGrid.Children.Add(AnswerAndTerminateLbl, 0, 2);
                    controlGrid.Children.Add(AnswerAndHoldLbl, 1, 2);
                  
                }
#else

                    if (callsList[0].isRemotePendingVideo)
                        controlGrid.Children.Add(videoAnswer, 1, 1);

                    Answer.Source = "answer.png";
                    controlGrid.Children.Add(Answer, 0, 2);
                    controlGrid.Children.Add(Terminate, 2, 2);
                    if (callsList.Count > 1)
                    {
                        controlGrid.Children.Add(AnswerAndTerminate, 1, 2);
                        Answer.Source = "answerhold.png";
                        controlGrid.Children.Add(answerLbl, 0, 2);
                        controlGrid.Children.Add(endLbl, 1, 2);
                        var incomingTitle = new Label();
                        incomingTitle.Text = $"Incoming Call from {callsList[0].alias}";
                        incomingTitle.TextColor = Color.White;
                        incomingTitle.FontSize = 30;
                        incomingTitle.HorizontalOptions = LayoutOptions.Center;
                        incomingTitle.VerticalTextAlignment = TextAlignment.Center;
                        controlGrid.Children.Add(incomingTitle, 0, 3, 0, 1);
                    }
#endif
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private void setStreamMode()
        {
            try
            {
                setVideoColor();
                setHoldColor();
                setMuteColor(callsList[0].isMute);
                controlGrid.Children.Clear();
                if (SharedData.Instance.isCollaborateAllowed)
                {
                    controlGrid.Children.Add(collaboration, 1, 0);
                    controlGrid.Children.Add(collaborationLbl, 1, 0);
                }

                controlGrid.Children.Add(muteBtn, 0, 1);
                controlGrid.Children.Add(mutelbl, 0, 1);

                controlGrid.Children.Add(addCall, 1, 1);
                controlGrid.Children.Add(addlbl, 1, 1);

                controlGrid.Children.Add(hold, 2, 1);
                controlGrid.Children.Add(holdlbl, 2, 1);

                if (callsList.Count > 1 && callsList[1].state != CallState.IncomingReceived)
                {
                    controlGrid.Children.Add(moreBtn, 2, 2);
                    controlGrid.Children.Add(moreLbl, 2, 2);
                }
                else
                {
                    controlGrid.Children.Add(video, 2, 2);
                    controlGrid.Children.Add(videoLbl, 2, 2);
                }

                controlGrid.Children.Add(dialPadBtn, 0, 2);
                controlGrid.Children.Add(dialpadlbl, 0, 2);
                controlGrid.Children.Add(Terminate, 1, 2);

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private void updateCallTimer()
        {
            addLog("update time start");
            Device.StartTimer(TimeSpan.FromSeconds(1), () =>
            {
                try
                {
                    if (SharedData.Instance.isCallView)
                    {

                        if (callsList != null &&
                callsList.Count > 0 &&
                callsList[0] != null &&
               (callsList[0].state == CallState.StreamsRunning ||
                callsList[0].state == CallState.PausedByRemote ||
                callsList[0].state == CallState.Paused) &&
                callsList[0].connectedTime > -1)
                        {
                            var s = "";
                            long diff = (long)(DateTime.UtcNow - dt).TotalSeconds - callsList[0].connectedTime;
                            if (diff > 0)
                            {
                                s = GetTime(diff);
                                timeLbl.Text = s;
                            }

                            timeLbl.Text = s;
                        }
                        return true;
                    }
                    else
                    {
                        addLog("update time finish1");
                        return false;
                    }
                }
                catch (Exception e)
                {
                    addLog($"update time finish2, {e.ToString()}");
                    return false;
                }
            });
        }

        private string GetTime(long Time)
        {
            long Hrs = 0;    //number of hours
            long Min = 0;    //number of Minutes
            long Sec = 0;    //number of Sec

            //Seconds
            Sec = Time % 60;

            //Minutes
            Min = ((Time - Sec) / 60) % 60;

            //Hours
            Hrs = ((Time - (Sec + (Min * 60))) / 3600) % 60;
            return string.Format("{0:D2}:{1:D2}:{2:D2}", Hrs, Min, Sec);
            //return Hrs + ":" + Min + ":" + Sec;
        }

        private void setOutgoingMode()
        {
            controlGrid.Children.Clear();
            if (callsList.Count > 1)
            {
                controlGrid.Children.Add(transfer, 2, 2);
                controlGrid.Children.Add(transferlbl, 2, 2);
            }

            controlGrid.Children.Add(dialPadBtn, 0, 2);
            controlGrid.Children.Add(dialpadlbl, 0, 2);
            controlGrid.Children.Add(Terminate, 1, 2);

        }

        private void setconferenceMode()
        {
            Console.WriteLine("omer110: setconferenceMode");
            controlGrid.Children.Clear();
            controlGrid.Children.Add(muteBtn, 0, 1);
            controlGrid.Children.Add(mutelbl, 0, 1);

            controlGrid.Children.Add(addCall, 1, 1);
            controlGrid.Children.Add(addlbl, 1, 1);

            controlGrid.Children.Add(hold, 2, 1);
            controlGrid.Children.Add(holdlbl, 2, 1);

            controlGrid.Children.Add(dialPadBtn, 0, 2);
            controlGrid.Children.Add(dialpadlbl, 0, 2);

            controlGrid.Children.Add(Terminate, 1, 2);

            if (callsList.Count > 1)
            {
                controlGrid.Children.Add(moreBtn, 2, 2);
                controlGrid.Children.Add(moreLbl, 2, 2);
            }

            this.populateConferenceParticipates(callsList[0].conferenceParticipates);
            callsList[0].isInConference = true;
        }

        public void onConferenceEstablished(string conferenceCallId, List<string> oldCallIds, List<string> participate)
        {
            isLoadingConference = false;

            addLog("conference callId is: " + conferenceCallId);
            this.populateConferenceParticipates(participate);
            setconferenceMode();
            componentVisibiltyHandler(ActionBarComponent.Conference);
            updateInfoLbls();
        }

        public void onParticipateDroped(string callId, string alias)
        {

            var result = callsList.Find(delegate (MyCall c)
            {
                return c.isInConference && c.callid == callId;
            });
            if (result != null)
            {

                Device.BeginInvokeOnMainThread(() =>
                {
                    populateConferenceParticipates(result.conferenceParticipates);
                });
            }

        }

        private void populateConferenceParticipates(List<string> participate)
        {
            if (participate != null)
            {
                addLog($"populateConferenceParticipates, count is {participate.Count}");
                Device.BeginInvokeOnMainThread(() =>
                {
                    namelbl.Text = $"{(string)Application.Current.Resources["conference"]} {participate.Count} {(string)Application.Current.Resources["participants"]}";
                    ContactService contactService = ContactService.Instance;
                    this.conferenceParticipates = new List<Entities.Contact>();
                    foreach (var p in participate)
                    {
                        var c = contactService.getContactByAlias(p);
                        if (c != null)
                        {
                            this.conferenceParticipates.Add(c);
                            addLog($"participate {p} replaced with {c.displayName}");
                        }
                        else
                        {
                            var myContact = contactService.myContact;
                            if (myContact != null && myContact.primaryAlias.Equals(p))
                                this.conferenceParticipates.Add(myContact);
                            else
                                this.conferenceParticipates.Add(new Entities.Contact("", p, "", "", new List<string>(), new List<ExtNumber>(), 0, ContactType.Aeonix));
                        }
                    }

                    callsListView.ItemsSource = this.conferenceParticipates;
                    this.updateImagesPanel();
                });
            }
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "call page");
            Console.WriteLine($"omer156: {message}");
        }

        public async Task onVideoStatusChangedAsync(bool isvideo)
        {
            setVideoColor();
        }


        public void onAudioChanged(MYAudioState state)
        {
            addLog("onAudioChanged: " + state);

            Device.BeginInvokeOnMainThread(() =>
            {
                switch (state)
                {
                    case MYAudioState.BT:
                        speakerBtn.Source = "bluetooth.png";
                        stopProximity();
                        break;
                    case MYAudioState.HEARPEACE:
                        speakerBtn.Source = "hearpeace.png";
                        startProximity();
                        break;
                    case MYAudioState.SPEAKER:
                        speakerBtn.Source = "speaker.png";
                        stopProximity();
                        break;
                }
            });

        }

        public void onBTConnectionFailed()
        {
            Console.WriteLine("omer428: onBTConnectionFailed");
        }

        CancellationTokenSource cancelToken;
        public async Task DisplayCollabAlert(string title, string message, bool isYesNo, string link)
        {
            if (isYesNo)
            {
                cancelToken = new CancellationTokenSource();
                MyAudioManager.Instance.playFile("notification_sound.mp3");
                bool answer = await UserDialogs.Instance.ConfirmAsync(title, message, (string)Application.Current.Resources["yes"], (string)Application.Current.Resources["no"], cancelToken.Token);
                //bool answer = await DisplayAlert(title, message, (string)Application.Current.Resources["yes"], (string)Application.Current.Resources["no"]);
                if (answer)
                {
                    AeonixInfoService.Instance.sendCollaborationOfferStatus("ACCEPTED");
                    //go to link
                    Browser.OpenAsync(new Uri(link), BrowserLaunchMode.SystemPreferred);
                }
                else
                {
                    AeonixInfoService.Instance.sendCollaborationOfferStatus("REJECTED");
                }
            }
            else
            {
                if (cancelToken != null)
                    cancelToken.Cancel();

                //await DisplayAlert(title, message, "OK");
            }

        }

        public void onMuteChanged(bool isMute)
        {
            addLog($"onMuteChanged, isMute {isMute}");
            setMuteColor(isMute);
        }

        public void onCallReleased()
        {
            updateImagesPanel();
        }

        public void onCallFailed(string reason)
        {
            infoLbl.Text = $"{reason}";
            infoLbl.IsVisible = true;
            Device.StartTimer(TimeSpan.FromSeconds(3), () =>
            {
                infoLbl.IsVisible = false;
                return false;
            });
        }

        public void onInfoEvent(string title, string body, int duration, bool isCollab)
        {
            infoLbl.Text = $"{title} {body}";
            infoLbl.IsVisible = true;
            Device.StartTimer(TimeSpan.FromSeconds(duration), () =>
            {
                infoLbl.IsVisible = false;
                return false;
            });
        }

        public void setCollaborationMessage(string message)
        {
            infoLbl.Text = $"{message}";
            infoLbl.IsVisible = true;
            Device.StartTimer(TimeSpan.FromSeconds(3), () =>
            {
                infoLbl.IsVisible = false;
                return false;
            });
        }

        public void onLoginFailed(LoginError loginError)
        {
            infoLbl.Text = (string)Application.Current.Resources["tryconnect"];
            infoLbl.IsVisible = true;
        }

        public void onLoginSuccsses()
        {
            infoLbl.IsVisible = false;
        }

        public void onLoginLevelUp(int precent, MyRegistrationState registrationState)
        {

        }

        public Task setPendingVideoViewLayout()
        {
            return null;
           // throw new NotImplementedException();
        }

        public void onAutoLoginRequest()
        {
        }

        public void onInfoProccessStarted()
        {
        }

        public void onInfoProccessFinished()
        {
           // throw new NotImplementedException();
        }

        public enum ActionBarComponent
        {
            DialPad,
            Conference,
            Default
        }
    }
}