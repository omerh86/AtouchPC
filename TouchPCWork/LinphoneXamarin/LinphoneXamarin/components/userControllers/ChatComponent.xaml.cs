using Acr.UserDialogs;
using Linphone;
using LinphoneXamarin.components.userControllers;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.ServiceModel.Channels;
using System.Windows.Input;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using static LinphoneXamarin.Util.MySendRequestHelper;
using Device = Xamarin.Forms.Device;

namespace LinphoneXamarin.components.userControllers
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ChatComponent : ContentView, MYImMessagesListener
    {
        public ObservableCollection<MyChat> allChats;
        public ICommand searchFieldNotEmptyCommand { get; private set; }

        public ChatComponent()
        {
            addLog("ChatComponent()");
            InitializeComponent();

            //    selectedChatTypeIcon.BindingContext = this.chatType;
            searchFieldNotEmptyCommand = new Command<bool>(onSearchFieldChanged);
            MessagesService.Instance.mYImMessagesListener1 = this;



            selectedChatTypeLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => chatTypeList.IsVisible = !chatTypeList.IsVisible)
            });
            all.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => onChatTypeChanged(ChatType.All)) });
            sms.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => onChatTypeChanged(ChatType.SMS)) });
            web.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => onChatTypeChanged(ChatType.WEB)) });
            whatsapp.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => onChatTypeChanged(ChatType.WHATSAPP)) });
            im.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => onChatTypeChanged(ChatType.IM)) });
            onChatTypeChanged(MessagesService.Instance.chatTypeList);
        }

        private void onChatTypeChanged(ChatType chatType)
        {
            chatTypeList.IsVisible = false;
            MessagesService.Instance.chatTypeList = chatType;
            all.Opacity = 0.6;
            sms.Opacity = 0.6;
            web.Opacity = 0.6;
            whatsapp.Opacity = 0.6;
            im.Opacity = 0.6;
            switch (chatType)
            {
                case ChatType.SMS:
                    selectedChatTypeLbl.Text = (string)Application.Current.Resources["sms"];
                    selectedChatTypeIcon.Source = MyEnumHelper.Instance.getIconFromChatType(chatType);
                    sms.Opacity = 1;
                    break;
                case ChatType.IM:
                    selectedChatTypeLbl.Text = (string)Application.Current.Resources["chat"];
                    selectedChatTypeIcon.Source = MyEnumHelper.Instance.getIconFromChatType(chatType);
                    im.Opacity = 1;
                    break;
                case ChatType.WEB:
                    selectedChatTypeLbl.Text = (string)Application.Current.Resources["webchat"];
                    selectedChatTypeIcon.Source = MyEnumHelper.Instance.getIconFromChatType(chatType);
                    web.Opacity = 1;
                    break;
                case ChatType.WHATSAPP:
                    selectedChatTypeLbl.Text = (string)Application.Current.Resources["whatsapp"];
                    selectedChatTypeIcon.Source = MyEnumHelper.Instance.getIconFromChatType(chatType);
                    whatsapp.Opacity = 1;
                    break;
                case ChatType.All:
                    selectedChatTypeLbl.Text = (string)Application.Current.Resources["all_messages"];
                    selectedChatTypeIcon.Source = MyEnumHelper.Instance.getIconFromChatType(chatType);
                    all.Opacity = 1;
                    break;
            }

            this.updateChatList();
        }




        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "MyChatsPage");
            Console.WriteLine($"omer56: {message}");
        }


        private void updateChatList()
        {
            addLog("updateChatList()");
            allChats = MessagesService.Instance.getAllChats(MessagesService.Instance.chatTypeList);
            if (allChats.Count == 0)
            {
                AddChatContainer.IsVisible = true;
                chatListView.IsVisible = false;
            }
            else
            {
                AddChatContainer.IsVisible = false;
                chatListView.IsVisible = true;
                TimeHelper th = TimeHelper.Instance;
                foreach (MyChat c in allChats)
                {
                    if (c.lastMessageText == null)
                        c.lastMessageText = "";

                    c.formattedTime = getChatFormattedDate(th, c.lastMessageTime);
                    if (c.lastMessageText.Length > 12)
                        c.lastMessageText = c.lastMessageText.Substring(0, 12) + "...";
                    c.isUnRedMessagesVisible = c.unRedMessages > 0 ? true : false;
                }
                chatListView.BindingContext = allChats;
                chatListView.ItemsSource = allChats;
            }
        }

        private string getChatFormattedDate(TimeHelper th, long lastMessageTime)
        {

            DateTime messageTime = th.FromUnixTime(lastMessageTime).ToLocalTime(); ;

            if (th.isSameDay(messageTime, DateTime.Now))
            {
                return messageTime.ToString(th.timeFormat);
            }
            else
            {
                return messageTime.ToLocalTime().ToShortDateString();
            }
        }

        private void OnCollectionItemClicked(object sender, EventArgs e)
        {
            StackLayout sl = (StackLayout)sender;
            var item = (TapGestureRecognizer)sl.GestureRecognizers[0];
            string chatId = item.CommandParameter.ToString();
            addLog($"OnCollectionItemClicked {chatId}");
            for (var i = 0; i < allChats.Count; i++)
            {
                if (allChats[i].chatId == chatId)
                {
                    var page = (Page)new Messages(allChats[i].chatRemoteDestination, allChats[i].chatName, allChats[i].chatType);
                    Navigation.PushAsync(page, false);
                    return;
                }
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            Button sl = (Button)sender;
            var item = (TapGestureRecognizer)sl.GestureRecognizers[0];
            string chatId = item.CommandParameter.ToString();
            addLog($"OnDeleteClicked {chatId}");
            bool answer = await UserDialogs.Instance.ConfirmAsync("Are you sure you want to delete this chat?", "", (string)Application.Current.Resources["yes"], (string)Application.Current.Resources["no"]);
            if (answer)
                MessagesService.Instance.deleteChat(chatId);
        }



        void onSearchFieldChanged(bool isEmpty)
        {
            Device.BeginInvokeOnMainThread(() =>
            {
                chatListView.IsVisible = isEmpty;
            });
        }

        public void onMessageRecieved(MyMessage myMessage, Destination d)
        {
            updateChatList();
        }

        public void onMessageIdRecieved(string messageId)
        {
            updateChatList();
        }

        public void onAddChatClicked(object sender, EventArgs e)
        {
            // ((App)App.Current).doSearch();
        }

        public void onMessageSendErr(InfoErr err)
        {

        }

        public void onMessageChanged(string myMessageId, bool isRead, string newText)
        {
            updateChatList();
        }

        public void onMessageDeleted()
        {
            updateChatList();
        }

        public void onMessagesRead()
        {
            updateChatList();
        }
    }
}