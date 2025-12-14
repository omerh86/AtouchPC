using Acr.UserDialogs;
using LinphoneXamarin.components.userControllers;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class RootPage : ContentPage, IMissedCounterListener, CallViewInitiater, IControlModeAlertListener, ICollabAlertListener
    {
        public ICommand SelectPresenceCommand { get; private set; }
        SpeedDialComponent speedDialComponent;
        UrlActionsComponent urlActionsComponent;
        CancellationTokenSource cancelToken;

        public RootPage()
        {
            addLog("RootPage()");
            InitializeComponent();
            ICallsService callService;
            callService = SharedData.Instance.getCallService();
            callService.setCallViewInitiater(this);
            callService.setMainComponentCallsListener(((CallsListener)_CallListView));
            LoginService.Instance.loginRegistrationUiListener1 = _CallListView;
            var aeonixInfoService = AeonixInfoService.Instance;
            aeonixInfoService.uIInfoListener1 = _CallListView;
            aeonixInfoService.controlModeAlertListener = this;
            aeonixInfoService.collabAlertListener = this;
            BindingContext = this;
            //NavigationPage.SetHasNavigationBar(this, false);
            speedDialComponent = new SpeedDialComponent();
            speedDialComponent.visibiltyCommand = new Command<bool>(onActionComponentVisibilityChanged);
            speedDialComponent.HeightRequest = 100;
            speedDialComponent.MinimumHeightRequest = 100;
            speedDialComponent.HorizontalOptions = LayoutOptions.FillAndExpand;
            speedDialComponent.VerticalOptions = LayoutOptions.Fill;
            speedDialComponent.ToggleActionsComponentCommand = new Command<SpeedDial>(urlActionTapped);
            if (MyFileSystem.Instance.loadSettings().isActionComponentVisble)
                onActionComponentVisibilityChanged(true);

            tabHandler(0, true);
            topBarComponent.SelectPresenceCommand = new Command<object>(onChangePresence);
            topBarComponent.SearchCommand = new Command<object>(goToSearch);
            myPresenceComponent.SelectedCommand = new Command<object>(onSelectedPresence);

            urlActionsComponent = new UrlActionsComponent();
            urlActionsComponent.Margin = new Thickness(0, 55, 0, 0);
            urlActionsComponent.ActionsComponentTappedCommand = new Command<UrlAction>(onUrlActionSelected);

            MessagesService.Instance.missedCounterListener = this;
            CallLogService.Instance.missedCounterListener = this;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            addLog("OnAppearing RootPage page");
            NavigationPage.SetHasNavigationBar(this, false);
        }

        protected override void OnDisappearing()
        {
            addLog("OnDisappearing RootPage page");
            myPresenceComponent.IsVisible = false;
            absLayout.Children.Remove(urlActionsComponent);
            base.OnDisappearing();
        }

        public void onlayoutTapped(object sender, EventArgs e)
        {
            myPresenceComponent.IsVisible = false;
            absLayout.Children.Remove(urlActionsComponent);
        }

        public async Task onInitiateCallViewAsync()
        {
            addLog("onInitiateCallView");

            if (!SharedData.Instance.isCallView)
            {
                addLog("goToCallView");
                var page = (Page)new MainPage();
                SharedData.Instance.isCallView = true;
                await Navigation.PushAsync(page, false);
                MyAudioManager.Instance.setAudioState(MYAudioState.BT, false);

            }
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        public void onDestroyCallView()
        {
            addLog("onDestroyCallView: current page:" + Navigation.NavigationStack[Navigation.NavigationStack.Count - 1].ClassId);
            SharedData.Instance.isCallView = false;

            if (Navigation.NavigationStack[Navigation.NavigationStack.Count - 1].ClassId != null && Navigation.NavigationStack[Navigation.NavigationStack.Count - 1].ClassId.Equals("inACallPage"))
            {
#if WINDOWS_UWP
                Navigation.PopAsync(false);

#else
                if (((App)App.Current).isForeground)
                {
                    addLog("removing call view from foreground");
                    Detail.Navigation.PopToRootAsync(false);
                }
                else
                {
                    addLog("removing call view from background");
                    Detail.Navigation.PopAsync(false);
                }
#endif
            }
            CallLogService.Instance.getCallLog();
            MyAudioManager myAudioManager = MyAudioManager.Instance;
            myAudioManager.setAudioState(MYAudioState.DEFAULT, false);
            myAudioManager.setCommunicationMode(AudioMode.DEFAULT);

        }

        void goToSearch(object obj)
        {
            Navigation.PushAsync(new searchPage());
        }

        void onChangePresence(object obj)
        {
            addLog("onChangePresence");
            myPresenceComponent.IsVisible = !myPresenceComponent.IsVisible;

        }
        void onSelectedPresence(object obj)
        {
            addLog("onSelectedPresence");
            myPresenceComponent.IsVisible = !myPresenceComponent.IsVisible;
        }

        void urlActionTapped(SpeedDial speedDial)
        {
            addLog("urlActionTapped");
            if (absLayout.Children.Contains(urlActionsComponent))
            {
                absLayout.Children.Remove(urlActionsComponent);
            }
            else
            {
                double xx = (Convert.ToDouble(speedDial.position) + 0.4) / DialSpeedService.Instance.SPEED_DIALS_COLUMS;
                addLog($"urlActionTapped position x is: {xx}");
                if ((FlowDirection)Application.Current.Resources["FlowDirection"] == FlowDirection.RightToLeft)
                {
                    xx = 1 - xx;
                    addLog($"this is rtl so position x is: {xx}");

                }
                urlActionsComponent.urlSpeedDial = speedDial;
                AbsoluteLayout.SetLayoutBounds(urlActionsComponent, new Rectangle(xx, 0, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
                AbsoluteLayout.SetLayoutFlags(urlActionsComponent, AbsoluteLayoutFlags.PositionProportional);
                absLayout.Children.Add(urlActionsComponent);
            }
        }

        void onUrlActionSelected(UrlAction urlAction)
        {
            addLog("onUrlActionSelected");
            absLayout.Children.Remove(urlActionsComponent);
        }

        private void onFavClicked(object sender, EventArgs e)
        {
            tabHandler(0);
        }

        private void onRecentClicked(object sender, EventArgs e)
        {
            tabHandler(1);
        }
        private void onChatClicked(object sender, EventArgs e)
        {
            tabHandler(2);
        }
        private void onMoreClicked(object sender, EventArgs e)
        {
            tabHandler(4);
        }
        private void onDialClicked(object sender, EventArgs e)
        {
            tabHandler(3);
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "RootPage");
            Console.WriteLine($"omer56: {message}");
        }

        private void onActionComponentVisibilityChanged(bool isVisible)
        {
            addLog($"onActionComponentVisibilityChanged(),isVisible: {isVisible}");
            if (isVisible)
                rootContainer.Children.Insert(0, speedDialComponent);
            else
                rootContainer.Children.RemoveAt(0);
        }

        private void tabHandler(int newTabIndex, bool force = false)
        {
            var tabIndex = SharedData.Instance.tabIndex;
            if (!force && tabIndex == newTabIndex) return;
            var color = Color.FromRgb(0, 145, 211);
            switch (newTabIndex)
            {
                case 0:
                    SharedData.Instance.tabIndex = newTabIndex;
                    resetAllTabs();
                    favLbl.TextColor = color;
                    favTab.Source = "favtab_active.png";
                    listcontainer.Children.Clear();
                    _DialComponent.IsVisible = false;
                    var favotireComponent = new FavotireComponent();
                    favotireComponent.VerticalOptions = LayoutOptions.FillAndExpand;
                    listcontainer.Children.Add(favotireComponent);
                    break;
                case 1:
                    SharedData.Instance.tabIndex = newTabIndex;
                    resetAllTabs();
                    recentLbl.TextColor = color;
                    recentTab.Source = "recenttab_active.png";
                    listcontainer.Children.Clear();
                    _DialComponent.IsVisible = false;
                    var recentComponent = new RecentComponent();
                    recentComponent.VerticalOptions = LayoutOptions.FillAndExpand;
                    listcontainer.Children.Add(recentComponent);
                    AeonixInfoService.Instance.sendDismissMissedCalls();
                    CallLogService.Instance.setMissedCounter(0);

                    break;
                case 2:
                    SharedData.Instance.tabIndex = newTabIndex;
                    resetAllTabs();
                    chatLbl.TextColor = color;
                    ChatTab.Source = "chattab_active.png";
                    listcontainer.Children.Clear();
                    _DialComponent.IsVisible = false;
                    var chatComponent = new ChatComponent();
                    chatComponent.VerticalOptions = LayoutOptions.FillAndExpand;
                    listcontainer.Children.Add(chatComponent);
                    break;
                case 3:
                    SharedData.Instance.tabIndex = newTabIndex;
                    resetAllTabs();
                    dialLbl.TextColor = color;
                    DialPadTab.Source = "dialpadtab_active.png";
                    _DialComponent.IsVisible = true;
                    _DialComponent.focusEntry();
                    break;
                case 4:
                    Navigation.PushAsync(new MorePage());
                    break;
            }

            topBarComponent.IsVisible = !_DialComponent.IsVisible;
        }

        private void resetAllTabs()
        {
            var color = Color.FromRgb(150, 177, 191);
            favTab.Source = "favtab.png";
            favLbl.TextColor = color;

            recentTab.Source = "recenttab.png";
            recentLbl.TextColor = color;

            ChatTab.Source = "chattab.png";
            chatLbl.TextColor = color;

            DialPadTab.Source = "dialpadtab.png";
            dialLbl.TextColor = color;
            moreLbl.TextColor = color;
        }

        public void onMessageCounterchanged(int counter)
        {
            addLog($"onMessageCounterchanged() {counter}");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (counter > 0)
                {
                    chatCounter1.IsVisible = true;
                    chatCounter2.Text = counter.ToString();
                }
                else
                {
                    chatCounter1.IsVisible = false;
                }

            });
        }

        public void onCallCounterchanged(int counter)
        {
            addLog($"onCallCounterchanged, counter: {counter}");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (counter > 0 && SharedData.Instance.tabIndex != 1)
                {
                    recentCounter1.IsVisible = true;
                    recentCounter2.Text = counter.ToString();
                }
                else
                {
                    recentCounter1.IsVisible = false;
                }
            });
        }

        public async Task DisplayCollabAlert(string title, string message)
        {
            AlertHelper.Instance.ShowToast($"Collaboration Request From {title}", false);
            cancelToken = new CancellationTokenSource();
            MyAudioManager.Instance.playFile("notification_sound.mp3");
            bool answer = await UserDialogs.Instance.ConfirmAsync(title, message, (string)Application.Current.Resources["yes"], (string)Application.Current.Resources["no"], cancelToken.Token);
            AeonixInfoService.Instance.sendCollaborationOfferStatus(answer ? "ACCEPTED" : "REJECTED");

        }

        public void CancelCollabAlert()
        {
            cancelToken?.Cancel();
        }

        async void OnToastNotificationEnabledPopup()
        {
            bool answer = await DisplayAlert("Incoming call notification is disabled in Windows settings", "", "Enable Now", "Later");
            if (answer)
                Launcher.OpenAsync(new Uri("ms-settings:notifications"));
        }


        public async Task DisplayControlModeAlert()
        {
            bool answer = await DisplayAlert((string)Application.Current.Resources["ControlledDeskPhoneNotDefined"], (string)Application.Current.Resources["ctrlSelectText"], (string)Application.Current.Resources["openSettings"], (string)Application.Current.Resources["cancel"]);
            if (answer)
                Navigation.PushAsync(new Settings());
        }

        public void DisplayControlModeAlert2()
        {
            DisplayAlert((string)Application.Current.Resources["CTRL_NO_PHONE_TITLE"], (string)Application.Current.Resources["CTRL_NO_PHONE_TEXT"], (string)Application.Current.Resources["ok"]);
        }
    }
}