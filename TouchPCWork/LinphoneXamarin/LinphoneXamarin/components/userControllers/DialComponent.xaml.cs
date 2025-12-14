using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using Plugin.Vibrate;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components.userControllers
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DialComponent : ContentView
    {
        StringBuilder phoneNumber = new StringBuilder("");
        RowDefinitionCollection bigRowDefinitions;
        RowDefinitionCollection smallRowDefinitions;

        public ICommand longPressCommand { get; private set; }
        public ICommand clearAllCommand { get; private set; }
        public DialComponent()
        {
            addLog("DialComponent()");
            InitializeComponent();

            longPressCommand = new Command<string>(onlongPressed);
            clearAllCommand = new Command<string>(onClearAll);
            zeroBtn.BindingContext = longPressCommand;
            clearBtn.BindingContext = clearAllCommand;

            search.CallCommand = new Command<string[]>(onCallPressed);
            search.ScrollCommand = new Command<bool>(onScrolled);
            search.ContactinfoCommand = new Command<string>(onContactInfoPressed);
            search.MessageCommand = new Command<string[]>(onMessagePressed);
            search.SMSCommand = new Command<string[]>(onSMSPressed);
            search.WhatsappCommand = new Command<string[]>(onWhatsappPressed);
            var smallRow = new RowDefinition();
            smallRow.Height = 30;
            var bigRow = new RowDefinition();
            bigRow.Height = 55;

            bigRowDefinitions = new RowDefinitionCollection
            {
                bigRow,
                bigRow,
                bigRow,
                bigRow,
                bigRow,
                smallRow,
                smallRow,
                smallRow,
                smallRow,
                smallRow,
                smallRow
            };
            this.configButtons();
        }

        ~DialComponent()
        {
            addLog("~DialComponent()");
        }

        public void focusEntry()
        {
            addLog("DialComponent appear");
            this.configButtons();
            Device.StartTimer(TimeSpan.FromMilliseconds(500), () =>
            {
                inumber.Focus();
                return false;
            });
        }

        void onContactInfoPressed(string userName)
        {
            var page = (Page)new contactDetail(userName);
            Navigation.PushAsync(page, false);
        }

        void onMessagePressed(string[] names)
        {
            var page = (Page)new Messages(names[0], names[1], ChatType.IM);
            Navigation.PushAsync(page, false);
        }

        void onSMSPressed(string[] names)
        {
            var page = (Page)new Messages(names[0], $"{names[1]} ({names[0]})", ChatType.SMS);
            Navigation.PushAsync(page, false);
        }

        void onWhatsappPressed(string[] names)
        {
            var page = (Page)new Messages(names[0], $"{names[1]} ({names[0]})", ChatType.WHATSAPP);
            Navigation.PushAsync(page, false);
        }

        void onlongPressed(string val)
        {
#if WINDOWS_UWP
            Xamarin.Forms.Device.BeginInvokeOnMainThread(() =>
            {
                doSetPhoneNumber(val.Equals("long") ? "+" : "0", true);
            });
#else
            doSetPhoneNumber("+", true);
#endif
        }

        void onCallPressed(string[] names)
        {
            CallService.Instance.callAsync(names[0], names[1], names[2].Equals("True") ? true : false, names[3]);
        }

        void onScrolled(bool val)
        {
            setdialPadVisbillty(false);
        }

        private void onDialPadBtn(object sender, EventArgs e)
        {
            setdialPadVisbillty(true);
        }

        private void setdialPadVisbillty(bool shouldDialPadVisible)
        {
            addLog("setdialPadVisbillty: " + shouldDialPadVisible);

            controlGrid.IsVisible = shouldDialPadVisible;
            dialPadBtn.IsVisible = !shouldDialPadVisible;
        }

        private void onDialEntryClicked(object sender, TextChangedEventArgs e)
        {
            addLog("TextChangedEventArg: " + e.NewTextValue);
            if (e.NewTextValue.Length > 0)
                doSetPhoneNumber(e.NewTextValue, false);
            else
                onClearAll();
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "DailPad");
            Console.WriteLine($"omer56: {message}");
        }

        void onClearAll(string val = "")
        {
#if WINDOWS_UWP
            if (val == "short")
                return;
#endif
            Xamarin.Forms.Device.BeginInvokeOnMainThread(() =>
            {
                this.phoneNumber.Clear();
                search.alias = phoneNumber.ToString();
                inumber.Text = phoneNumber.ToString();
                clearBtn.IsVisible = false;
                CrossVibrate.Current.Vibration();
            });
        }

        private void onDialPadClicked(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
#if WINDOWS_UWP
            if (btn.Text.ToString() == "0")
                return;
#endif
            doSetPhoneNumber(btn.Text, true);
        }

        private void onLabelClicked(object sender, EventArgs e)
        {
            Label lb = (Label)sender;
#if WINDOWS_UWP
            if (lb.TabIndex.ToString() == "0")
                return;
#endif
            doSetPhoneNumber(lb.TabIndex.ToString(), true);
        }

        public void onBackClicked(object sender, EventArgs e)
        {
            Navigation.PopAsync();
        }

        public void OnEnterPressed(object sender, EventArgs e)
        {
            doCall(false);
        }

        private void doSetPhoneNumber(string val, bool isFromDialPad)
        {
            closeMore(null, null);
            if (phoneNumber.Length == 0)
            {
                phoneNumber.Append(val);
                clearBtn.IsVisible = true;
                setdialPadVisbillty(true);
            }
            else
            {
                if (!isFromDialPad)
                {
                    phoneNumber.Clear();
                    phoneNumber.Append(val);
                }
                else
                    phoneNumber = phoneNumber.Insert(phoneNumber.Length, val);
            }

            search.alias = phoneNumber.ToString();
            inumber.Text = phoneNumber.ToString();
        }


        private void OnMoreClicked(object sender, EventArgs e)
        {
            moreContainer.IsVisible = !moreContainer.IsVisible;
        }

        private void closeMore(object sender, EventArgs e)
        {
            moreContainer.IsVisible = false;
        }

        private void OnCallClicked(object sender, EventArgs e)
        {
            doCall(false);
        }

        private void OnSMSClicked(object sender, EventArgs e)
        {
            if (phoneNumber.Length > 0)
            {
                var page = (Page)new Messages(phoneNumber.ToString(), phoneNumber.ToString(), ChatType.SMS);
                Navigation.PushAsync(page);
            }
        }

        private void OnWhatsappClicked(object sender, EventArgs e)
        {
            if (phoneNumber.Length > 0)
            {
                var page = (Page)new Messages(phoneNumber.ToString(), phoneNumber.ToString(), ChatType.WHATSAPP);
                Navigation.PushAsync(page);
            }
        }

        private void OnVideoCallClicked(object sender, EventArgs e)
        {
            doCall(true);
        }

        private void doCall(bool isVideo)
        {
            if (phoneNumber.ToString().Length > 0)
            {
                var contact = ContactService.Instance.getContactByAlias(phoneNumber.ToString());
                CallService.Instance.callAsync(phoneNumber.ToString(), contact != null ? contact.userName : "", isVideo, contact != null ? contact.displayName : "");
                onClearAll();
            }
        }

        private void configButtons()
        {
            var sd = SharedData.Instance;
            videoBtn.IsEnabled = !sd.isControlMode;
            videoBtn.Opacity = videoBtn.IsEnabled ? 1 : 0.5;
            smsBtn.IsEnabled = sd.smsSendAllowed;
            smsBtn.Opacity = smsBtn.IsEnabled ? 1 : 0.5;
            whatsappBtn.IsEnabled = sd.whatsappAllowed;
            whatsappBtn.Opacity = whatsappBtn.IsEnabled ? 1 : 0.5;
            setdialPadVisbillty(true);
            closeMore(null, null);
        }

        private void clear(object sender, EventArgs e)
        {
            if (phoneNumber.Length > 1)
            {
                phoneNumber = phoneNumber.Remove(phoneNumber.Length - 1, 1);
                search.alias = phoneNumber.ToString();
                inumber.Text = phoneNumber.ToString();
            }
            else
            {
                onClearAll();
            }

        }
    }
}
