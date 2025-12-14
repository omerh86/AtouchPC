using LinphoneXamarin.components.userControllers;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components.userControllers
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class RecentComponent : ContentView, CalllogListener, INotifyPropertyChanged
    {
        CallLogService callLogService;
        private ObservableCollection<MyCallLog> allCallsLog;
        private bool isMissedCall;
        public List<RecentGroup> groupedCallsLog { get; private set; } = new List<RecentGroup>();
        public ICommand searchFieldNotEmptyCommand { get; private set; }
        public ICommand ContactinfoCommand { get; private set; }
        private bool _isRefreshing = false;
        private bool isMoreDataEnabled;
        public bool IsRefreshing
        {
            get { return _isRefreshing; }
            set
            {
                _isRefreshing = value;
                OnPropertyChanged(nameof(IsRefreshing));
            }
        }
        public ICommand RefreshCommand
        {
            get
            {
                return new Command(() =>
                {
                    IsRefreshing = true;
                    getCallLogs(true);
                });
            }
        }

        public ICommand MessageCommand { get; private set; }

        public void refresherGurd()
        {
            Thread.Sleep(5000);
            Device.BeginInvokeOnMainThread(() =>
            {
                IsRefreshing = false;
                addLog("refresherGurd");
            });
        }

        public RecentComponent()
        {
            addLog("RecentComponent()");
            callLogService = CallLogService.Instance;
            BindingContext = this;
            InitializeComponent();
            allCallsLog = new ObservableCollection<MyCallLog>();
            Binding myBinding = new Binding("allCallsLog");
            callsLog.SetBinding(ListView.ItemsSourceProperty, myBinding);
            callsLog.ItemsSource = allCallsLog;
            callsLog.Scrolled += OnCollectionViewScrolled;
            isMissedCall = false;
            ContactinfoCommand = new Command<string>(onContactInfoPressed);
            callLogService.calllogListener = this;

            //callsLog.BindingContext = this;
            isMoreDataEnabled = true;
            loadingLbl.IsVisible = false;
            onCallLogListChanged(callLogService.allCallsLog);
        }

        ~RecentComponent()
        {
            addLog("~RecentComponent()");
        }

        void onContactInfoPressed(string id)
        {
            addLog($"onContactInfoPressed() {id}");
            //  AeonixInfoService.Instance.getPlayRecordingLink(id);
            for (var i = 0; i < allCallsLog.Count; i++)
            {
                if (allCallsLog[i].id.Equals(id))
                {
                    var page = (Page)new contactDetail(allCallsLog[i].contactUserName, allCallsLog[i].callsInfo);
                    Navigation.PushAsync(page, false);
                    return;
                }
            }
        }

        void switcher_Toggled(object sender, ToggledEventArgs e)
        {
            onCallLogListChanged(callLogService.allCallsLog);
        }

        public void onCallLogListChanged(List<MyCallLog> cl)
        {
            if (callLogService.shouldRefresh())
                allCallsLog.Clear();

            addLog($"onCallLogListChanged, calllog count is {cl.Count}");
            try
            {
                Xamarin.Essentials.MainThread.BeginInvokeOnMainThread(() =>
                {
                    loadingLbl.IsVisible = false;
                    updateCallLog(cl);
                    isMoreDataEnabled = true;
                    IsRefreshing = false;
                });
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        void OnCollectionViewScrolled(object sender, ItemsViewScrolledEventArgs e)
        {
            if (isMoreDataEnabled && e.LastVisibleItemIndex == allCallsLog.Count - 1)
            {
                addLog($"OnCollectionViewScrolled(), should get callLogs!");
                getCallLogs(false);
            }
        }

        public void updateCallLog(List<MyCallLog> cl)
        {

            if (isMissedCall)
            {
                cl = cl.FindAll(delegate (MyCallLog c)
                {
                    List<CallInfo> callInfoArr = c.callsInfo.FindAll(delegate (CallInfo i)
                    {
                        return i.callDirection == CallDirection.Missed;
                    });
                    if (callInfoArr != null && callInfoArr.Count > 0)
                    {
                        c.callsInfo = callInfoArr;
                        return true;
                    }
                    return false;

                });
            }
            if (cl != null && cl.Count > 0)
            {
                TimeHelper th = TimeHelper.Instance;
                cl[0].callsInfo[0].UIformattedDate = cl[0].callsInfo[0].formattedDate;
                var currentFormatedDate = cl[0].callsInfo[0].formattedDate;
                for (int i = 1; i < cl.Count; i++)
                {
                    if (currentFormatedDate.Equals(cl[i].callsInfo[0].formattedDate))
                        cl[i].callsInfo[0].UIformattedDate = "";
                    else
                    {
                        cl[i].callsInfo[0].UIformattedDate = cl[i].callsInfo[0].formattedDate;
                        currentFormatedDate = cl[i].callsInfo[0].formattedDate;
                    }
                }
                foreach (var l in cl)
                    allCallsLog.Add(l);

                addLog("call log count is " + allCallsLog.Count);
                OnPropertyChanged("allCallsLog");
            }

            noRecentContainer.IsVisible = allCallsLog.Count == 0;

            if (isMoreDataEnabled && allCallsLog.Count < 5)
            {
                addLog($"calllog is not scrollable should get more callLogs!");
                getCallLogs(false);
            }


        }

        //public void resetCallLog()
        //{
        //    callsLog.Scrolled -= OnCollectionViewScrolled;
        //    allCallsLog = new List<MyCallLog>(callLogService.allCallsLog);
        //    addLog("call log count is " + allCallsLog.Count);
        //    noRecentContainer.IsVisible = allCallsLog.Count == 0;
        //    if (isMissedCall)
        //    {
        //        allCallsLog = allCallsLog.FindAll(delegate (MyCallLog c)
        //        {
        //            List<CallInfo> callInfoArr = c.callsInfo.FindAll(delegate (CallInfo i)
        //            {
        //                return i.callDirection == CallDirection.Missed;
        //            });
        //            if (callInfoArr != null && callInfoArr.Count > 0)
        //            {
        //                c.callsInfo = callInfoArr;
        //                return true;
        //            }
        //            return false;

        //        });
        //    }
        //    if (allCallsLog != null && allCallsLog.Count > 0)
        //    {
        //        TimeHelper th = TimeHelper.Instance;
        //        allCallsLog[0].callsInfo[0].UIformattedDate = allCallsLog[0].callsInfo[0].formattedDate;
        //        var currentFormatedDate = allCallsLog[0].callsInfo[0].formattedDate;
        //        for (int i = 1; i < allCallsLog.Count; i++)
        //        {
        //            if (currentFormatedDate.Equals(allCallsLog[i].callsInfo[0].formattedDate))
        //                allCallsLog[i].callsInfo[0].UIformattedDate = "";
        //            else
        //            {
        //                allCallsLog[i].callsInfo[0].UIformattedDate = allCallsLog[i].callsInfo[0].formattedDate;
        //                currentFormatedDate = allCallsLog[i].callsInfo[0].formattedDate;
        //            }
        //        }
        //    }

        //    callsLog.ItemsSource = allCallsLog;
        //    callsLog.Scrolled += OnCollectionViewScrolled;
        //    if (isMoreDataEnabled && allCallsLog.Count < 5)
        //    {
        //        addLog($"calllog is not scrollable should get more callLogs!");
        //        getCallLogs(false);
        //    }


        //}

        public void onRecentSwitch(object sender, EventArgs e)
        {
            isMissedCall = !isMissedCall;
            missedCallContainer.Children.Clear();
            if (isMissedCall)
            {
                missedCallContainer.Children.Add(switchOff);
                missedCallContainer.Children.Add(switchOn);
                switchOff.Text = (string)Application.Current.Resources["recent"];
                switchOn.Text = (string)Application.Current.Resources["missed"];
            }
            else
            {
                missedCallContainer.Children.Add(switchOn);
                missedCallContainer.Children.Add(switchOff);
                switchOff.Text = (string)Application.Current.Resources["missed"];
                switchOn.Text = (string)Application.Current.Resources["recent"];
            }
            allCallsLog.Clear();
            onCallLogListChanged(callLogService.allCallsLog);
        }

        private string getDateTitle(DateTime date)
        {
            return date.ToShortDateString();
        }

        public class RecentGroup : List<MyCallLog>
        {
            public string Title { get; set; }

            public RecentGroup(string title)
            {
                Title = title;

            }

            public static IList<Contact> All { private set; get; }
        }

        private void itemAppearing(object sender, ItemVisibilityEventArgs e)
        {
#if __IOS__ || ANDROID
            if (isMoreDataEnabled)
            {
                var cl = e.Item as MyCallLog;

                if (cl != null &&
                    cl.id != null &&
                    allCallsLog.Count > 0 &&
                    cl.id.Equals(allCallsLog[allCallsLog.Count - 1].id))
                {
                    Console.WriteLine("omer458: last item");
                    getCallLogs(false);
                }
            }
#endif
        }

        private void getCallLogs(bool isRefresh)
        {
            if (isRefresh)
            {
                IsRefreshing = true;
                callLogService.getCallLog();
            }
            else
                callLogService.getMoreCallLog();

            loadingLbl.Text = "  " + (string)Application.Current.Resources["loading"] + "  ";
            loadingLbl.IsVisible = true;
            isMoreDataEnabled = false;
            new Thread(refresherGurd).Start();
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "Recent");
            Console.WriteLine($"omer5226: {message}");
        }

        public void onCallLogRequestError(InfoErr err)
        {
            addLog($"onCallLogRequestError: {err}");
            Device.BeginInvokeOnMainThread(() =>
            {
                IsRefreshing = false;
                loadingLbl.Text = MyEnumHelper.Instance.getInfoErrAsString(err);

                if (err == InfoErr.NO_DATA)
                    isMoreDataEnabled = false;
                else
                    isMoreDataEnabled = true;

                Device.StartTimer(TimeSpan.FromMilliseconds(1500), () =>
                {
                    loadingLbl.IsVisible = false;
                    Console.WriteLine("omer929: busyLbl");
                    return false;
                });
            });

        }
        private PropertyChangedEventHandler propertyChanged;
        event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
        {
            add
            {
                // addLog($"propertyChanged added, {userName}, {value.GetHashCode()}");
                this.propertyChanged += value;

            }
            remove
            {
                // addLog($"propertyChanged removed, {userName}, {value.GetHashCode()}");
                this.propertyChanged -= value;

            }
        }
        // public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string nameOfProperty)
        {
            if (propertyChanged != null)
            {
                addLog($"notify that {nameOfProperty} has changed");
                propertyChanged(this, new PropertyChangedEventArgs(nameOfProperty));
            }
            //this.propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameOfProperty));
        }
    }
}