using LinphoneXamarin.components.userControllers;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using Plugin.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class contactDetail : ContentPage, MySearchListener
    {

        public Contact contact { set; get; }
        List<PhoneNumber> phoneNumbers { set; get; }
        public string userName { set; get; }
        public ICommand CallClickedCommand { get; private set; }
        public ICommand VideoCallClickedCommand { get; private set; }
        public ICommand SMSClickedCommand { get; private set; }
        public ICommand WhatsappClickedCommand { get; private set; }
        public ICommand RecordClickedCommand { get; private set; }

        public contactDetail(string userName, List<CallInfo> callInfo = null)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            try
            {
                addLog("contactDetail() " + userName);
                this.userName = userName;
                contact = ContactService.Instance.getContactByUserName(userName);
                if (contact == null)
                {
                    contact = new Contact("", userName, "", userName, new List<string>(), new List<MySendRequestHelper.ExtNumber>() { new MySendRequestHelper.ExtNumber("EXTERNAL", userName) }, 0, ContactType.Unknown);
                    AeonixInfoService.Instance.getContact(this, userName);
                }
                phoneNumbers = new List<PhoneNumber>();
                foreach (var i in this.contact.allAliases)
                    phoneNumbers.Add(new PhoneNumber("OFFICE", i, true, false, false));

                foreach (var e in this.contact.allExternalAliases)
                    phoneNumbers.Add(new PhoneNumber(e.phoneNumberType == null ? "" : e.phoneNumberType, e.phoneNumber, false, SharedData.Instance.smsSendAllowed, SharedData.Instance.whatsappAllowed));

                phoneNumbers = phoneNumbers
  .GroupBy(p => p.number)
  .Select(g => g.First())
  .ToList();

                CallClickedCommand = new Command<string>(onCallClicked);
                VideoCallClickedCommand = new Command<string>(onVideoCallClicked);
                SMSClickedCommand = new Command<string>(onSMSClicked);
                WhatsappClickedCommand = new Command<string>(onWhatsappClicked);
                RecordClickedCommand = new Command<string>(onRecordClicked);


                this.BindingContext = this;
                this.allAliases.BindingContext = phoneNumbers;
                this.allAliases.ItemsSource = phoneNumbers;
                this.allAliases.HeightRequest = 60 * phoneNumbers.Count;
#if WINDOWS_UWP
                allAliases.VerticalScrollBarVisibility = ScrollBarVisibility.Never;
#endif
                onContactUpdated();

                if (callInfo != null && callInfo.Count > 0 && callInfo[0] != null)
                {
                    callLogListContainer.IsVisible = true;
                    callLogList.ItemsSource = callInfo;
                    callLogList.HeightRequest = callInfo.Count > 1 ? 80 : 40;
                    TimeHelper th = TimeHelper.Instance;
                    var currentDate = th.FromUnixTime(callInfo[0].time);
                    callLogListTitle.Text = th.isSameDay(currentDate, DateTime.Now) ? (string)Application.Current.Resources["today"] : getDateTitle(currentDate);
                }
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }

        }

        private string getDateTitle(DateTime date)
        {
            return date.ToShortDateString();
        }

        public void onBackClicked(object sender, EventArgs e)
        {
            Navigation.PopAsync();
        }

        private void onContactUpdated()
        {

            info_layout.BindingContext = contact;
            allAliases.IsVisible = phoneNumbers.Count > 0;
            favBtn.IsVisible = (contact.type & (ContactType.Aeonix | ContactType.External | ContactType.Group)) != 0;
            if (favBtn.IsVisible)
            {
                favBtn.GestureRecognizers.Add(
         new TapGestureRecognizer()
         {
             Command = new Command(() =>
             {
                 onToggleContactFavStatus();
             })
         });
            }
            messageBtn.IsVisible = contact.type == ContactType.Aeonix;
            setFavColor();

            emailBtn.IsVisible = contact.email != null && contact.email.Length > 0;
        }

        private void setFavColor()
        {
            addLog($"setFavColor {contact.isFav}");
            favBtn.TextColor = contact.isFav ? Color.FromRgb(255, 209, 4) : Color.DimGray;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
        }

        public void onToggleContactFavStatus()
        {
            addLog($"onToggleContactFavStatus");
            if (contact.type == ContactType.Group)
                contact.isFav = ContactService.Instance.toggleContactFavStatus(contact.primaryAlias, true);
            else
                contact.isFav = ContactService.Instance.toggleContactFavStatus(contact.userName, false);

            setFavColor();
        }

        public void onMessageClicked(object sender, EventArgs args)
        {
            var page = (Page)new Messages(contact.userName, contact.displayName, ChatType.IM);
            Navigation.PushAsync(page);
        }

        public void onCallClicked(object sender, EventArgs args)
        {
            onCallClicked(contact.primaryAlias);
        }

        public void onEmailpressed(object sender, EventArgs args)
        {
#if WINDOWS_UWP
            Windows.ApplicationModel.Email.EmailMessage emailMessage = new Windows.ApplicationModel.Email.EmailMessage();
            emailMessage.To.Add(new Windows.ApplicationModel.Email.EmailRecipient(contact.email));
            Windows.ApplicationModel.Email.EmailManager.ShowComposeNewEmailAsync(emailMessage);
#else
            var emailTask = CrossMessaging.Current.EmailMessenger;
            if (emailTask.CanSendEmail)
            {
                var email = new EmailMessageBuilder()
                         .To(contact.email).Build();
                emailTask.SendEmail(email);
            }
#endif
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "contactDetail");
            Console.WriteLine($"omer56: {message}");
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
        }

        public void onCallClicked(string alias)
        {
            CallService.Instance.callAsync(alias, contact.userName, false, contact.displayName);
        }
        public void onRecordClicked(string callId)
        {
            addLog($"onRecordClicked, callId: {callId}");
            AeonixInfoService.Instance.getPlayRecordingLink(callId);
        }

        public void onVideoCallClicked(string alias)
        {
            CallService.Instance.callAsync(alias, contact.userName, true, contact.displayName);
        }

        public void onSMSClicked(string alias)
        {
            var page = (Page)new Messages(alias, $"{contact.displayName} ({alias})", ChatType.SMS);
            Navigation.PushAsync(page);
        }

        public void onWhatsappClicked(string alias)
        {
            var page = (Page)new Messages(alias, $"{contact.displayName} ({alias})", ChatType.WHATSAPP);
            Navigation.PushAsync(page);
        }

        public void onSearchResponse(List<Contact> contacts)
        {
            if (contacts != null && contacts.Count > 0 && contacts[0] != null)
            {
                this.contact = contacts[0];
                onContactUpdated();
            }
        }

        public void onSearchResponse(Contact contact)
        {
            if (contact != null)
            {
                this.contact = contact;
                addLog("onSearchResponse(), current user is: " + this.contact.userName);
                onContactUpdated();
            }
        }

        private class PhoneNumber
        {
            public string number { get; set; }
            public string type { get; set; }
            public bool isVideo { get; set; }
            public bool isSMS { get; set; }
            public bool isWhatsapp { get; set; }

            public PhoneNumber(string type, string number, bool isVideo, bool isSMS, bool isWhatsapp)
            {
                this.type = type;
                this.number = number;
                this.isVideo = isVideo;
                this.isSMS = isSMS;
                this.isWhatsapp = isWhatsapp;
            }
        }
    }
}