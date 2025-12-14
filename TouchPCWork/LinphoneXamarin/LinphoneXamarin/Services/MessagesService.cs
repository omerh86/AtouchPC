using System;
using LinphoneXamarin.Entities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Linphone;
using System.Threading.Tasks;
using System.Diagnostics.Contracts;
using System.Text.RegularExpressions;
using LinphoneXamarin.Util;
using static LinphoneXamarin.Util.MySendRequestHelper;
using Plugin.Vibrate;
using Xamarin.Forms;
using System.Linq;
using Windows.ApplicationModel.Contacts;
using Xamarin.Essentials;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.ServiceModel.Channels;

namespace LinphoneXamarin.Services
{
    public sealed class MessagesService : MYImMessagesListener
    {
        public string currentChatId { set; get; }

        private messageDBRepository _messageDBRepository = messageDBRepository.Instance;

        public MyMessage currentMessage;
        public ChatType chatTypeList = ChatType.All;
        public MYImMessagesListener mYImMessagesListener1 { set; get; }
        public MYImMessagesListener mYImMessagesListener2 { set; get; }
        public IMissedCounterListener missedCounterListener { set; get; }
        private static MessagesService instance = null;
        private static readonly object padlock = new object();
        const string GET_MEDIA_PREFIX = "ExternalServices/msg/getMedia/";
        const string POST_MEDIA_PREFIX = "ExternalServices/msg/putMedia/";


        MessagesService() { }

        public static MessagesService Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new MessagesService();
                    }
                    return instance;
                }
            }
        }

        public ObservableCollection<MyChat> getAllChats(ChatType chatType)
        {
            var c = _messageDBRepository.getAllChats();
            var res = new ObservableCollection<MyChat>();
            foreach (var i in c)
            {
                addLog($"chat id: {i.chatId}, chat name: {i.chatName}, chat remoteD: {i.chatRemoteDestination} ");
                if (chatType == ChatType.All || chatType.Equals(i.chatType))
                    res.Add(i);

            }

            return res;
        }

        public ObservableCollection<MyMessage> getAllMessages()
        {
            addLog("getAllMessages()");
            var c = _messageDBRepository.getAllMessagesByChatId(currentChatId);
            addLog("found " + c.Count + " relevant messages");
            var res = new ObservableCollection<MyMessage>();
            if (c != null)
            {
                var th = TimeHelper.Instance;
                int maxMessages = 1500;
                if (c.Count <= maxMessages)
                {
                    foreach (var i in c)
                    {
                        var date = th.FromUnixTime(i.messageTime);
                        i.setFormatedTime(date, th.timeFormat);
                        i.setFormatedDate(th.isSameDay(date, DateTime.Now), date, th.dateFormat);
                        res.Add(i);
                    }
                }
                else
                {
                    for (int k = c.Count - maxMessages; k < c.Count; k++)
                    {
                        var date = th.FromUnixTime(c[k].messageTime);
                        c[k].setFormatedTime(date, th.timeFormat);
                        c[k].setFormatedDate(th.isSameDay(date, DateTime.Now), date, th.dateFormat);
                        res.Add(c[k]);
                    }
                }
            }

            return res;
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "Message_Service");

        }

        public void enterChat(string chatId)
        {
            addLog("enterChat() chatId :" + chatId);
            this.currentChatId = chatId;
            readAllMessages();
        }

        public void leaveChat()
        {
            this.currentChatId = null;
        }

        public void sendMessage(string rawText, string text, ChatType chatType, string to)
        {
            addLog("sendMessage() current chatId :" + currentChatId);
            string messageType = MyEnumHelper.Instance.getMessageTypeFromChatType(chatType);
            this.currentMessage = new MyMessage(null, currentChatId, rawText, TimeHelper.Instance.ToUnixTime(DateTime.Now.ToUniversalTime()), MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix).userName, to, false, messageType, null);
            AeonixInfoService.Instance.sendMessage(text, to, messageType);
        }

        public async void sendMessageMedia(string filename, byte[] messageMedia, ChatType chatType, string to)
        {
            addLog($"sendMessageMedia() current chatId {currentChatId} , file size: {messageMedia.Length} bytes");

            if (SharedData.Instance.serverUrl == null)
            {
                addLog("no server url found");
                onMessageSendErr(InfoErr.NOT_SUPPORTED);
            }
            try
            {
                string messageType = MyEnumHelper.Instance.getMessageTypeFromChatType(chatType);
                this.currentMessage = new MyMessage(null, currentChatId, "", TimeHelper.Instance.ToUnixTime(DateTime.Now.ToUniversalTime()), MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix).userName, to, false, messageType, null);
                Uri uri = new Uri($"{SharedData.Instance.serverUrl}{POST_MEDIA_PREFIX}{filename}?type={messageType.ToLower()}&target={to}&device={MyFileSystem.Instance.loadEP()}");
                ByteArrayContent byteContent = new ByteArrayContent(messageMedia);
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (request, cert, chain, errors) =>
                    {
                        // DEV ONLY: accept anything
                        return true;
                    }
                };
                var client = new HttpClient(handler);

                string svcCredentials = Convert.ToBase64String(ASCIIEncoding.ASCII.GetBytes(MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix).userName + ":" + MyFileSystem.Instance.loadLoginCardential(CardentialState.TR87).password));
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", svcCredentials);
                addLog($"url: {uri}");
                client.Timeout = TimeSpan.FromSeconds(20);

                var response = await client.PostAsync(uri, byteContent);
                if (!response.IsSuccessStatusCode)
                {
                    onMessageSendErr(InfoErr.NO_DATA);
                    addLog("failed "+ response.StatusCode);
                }

            }
            catch (Exception ex)
            {
                onMessageSendErr(InfoErr.NO_DATA);
                addLog(ex.ToString());
            }

        }

        public async Task<bool> getMediaAsync(string mediaFileName)
        {
            addLog("getMediaAsync");
            if (SharedData.Instance.serverUrl == null)
            {
                addLog("no server url found");
                return false;
            }
            try
            {
                Uri uri = new Uri($"{SharedData.Instance.serverUrl}{GET_MEDIA_PREFIX}{mediaFileName}");

                var client = new HttpClient();
                string svcCredentials = Convert.ToBase64String(ASCIIEncoding.ASCII.GetBytes(MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix).userName + ":" + MyFileSystem.Instance.loadLoginCardential(CardentialState.TR87).password));
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", svcCredentials);
                addLog($"url: {uri}");
                HttpResponseMessage response = await client.GetAsync(uri);
                addLog($"IsSuccessStatusCode: {response.IsSuccessStatusCode}");
                if (response.IsSuccessStatusCode)
                {
                    byte[] content = await response.Content.ReadAsByteArrayAsync();
                    MyFileSystem.Instance.saveMessageMedia(mediaFileName, content);
                    // var b = await Launcher.TryOpenAsync(new Uri(MyFileSystem.Instance.getMessageMediaFilePath(mediaFileName)));

                    await Launcher.OpenAsync(new OpenFileRequest
                    {
                        File = new ReadOnlyFile(MyFileSystem.Instance.getMessageMediaFilePath(mediaFileName))
                    });
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                addLog(ex.ToString());
                return false;
            }

        }

        public void onMessageRecieved(MyMessage myMessage, Destination d)
        {
            addLog("onMessageRecieved() is read: " + myMessage.isRedMessage + ", isMine: " + myMessage.isMine);
            if (myMessage.messageId == null || myMessage.messageId.Length == 0)
                return;

            var i = _messageDBRepository.getMessageByMessageId(myMessage.messageId);
            if (i != null)
            {
                addLog("message exists in DB, update message");
                if (i.isRedMessage != true)//message that was read cannt be unread
                    i.isRedMessage = myMessage.isRedMessage;

                bool isTextChanged = myMessage.messageText != null && !myMessage.messageText.Equals(i.messageText);
                if (isTextChanged)
                {
                    addLog($"replacing message text from {i.messageText} to {myMessage.messageText}");
                    i.messageText = myMessage.messageText;
                }

                this._messageDBRepository.updateMessage(i);
                mYImMessagesListener1?.onMessageChanged(myMessage.messageId, myMessage.isRedMessage, isTextChanged ? myMessage.messageText : null);
                mYImMessagesListener2?.onMessageChanged(myMessage.messageId, myMessage.isRedMessage, isTextChanged ? myMessage.messageText : null);
            }
            else
            {
                addLog("this is a new message");
                myMessage.chatId = getChatIdFromRemoteDestination(myMessage.getMessageRemoteDestination(), myMessage.messageType);
                string chatName = this.getChatNameFromMessage(myMessage);
                this._messageDBRepository.addMessage(myMessage, chatName, MyEnumHelper.Instance.getChatTypeFromMessageType(myMessage.messageType));
                var th = TimeHelper.Instance;
                var date = th.FromUnixTime(myMessage.messageTime);
                myMessage.setFormatedTime(date, th.timeFormat);
                myMessage.setFormatedDate(th.isSameDay(date, DateTime.Now), date, th.dateFormat);

                handleMessageAlarm(myMessage, chatName, date);
                addLog($"message placed under chatId {myMessage.chatId}, while current chatId room is {currentChatId}");
                if (myMessage.chatId != currentChatId && !myMessage.isMine)
                    fireOnMessageCounterchanged();
                else
                    this.readAllMessages();

                mYImMessagesListener1?.onMessageRecieved(myMessage, null);
                mYImMessagesListener2?.onMessageRecieved(myMessage, null);

            }


        }
        public void test()
        {
            this.deleteChat("2009");
            for (var i = 0; i < 1000; i++)
            {
                this._messageDBRepository.addMessage(new MyMessage("id" + i, "2009", "" + i, 1515151, "2009", "2009", true, "IM", null), "2009", ChatType.IM);

            }
        }

        private void handleMessageAlarm(MyMessage myMessage, string chatName, DateTime time)
        {
            addLog("handleMessageAlarm");
            if (myMessage.isMine || myMessage.isRedMessage)
                return;

            if (SharedData.Instance.isUWPForground)
            {
                if (myMessage.chatId != currentChatId)
                {
                    var settings = MyFileSystem.Instance.loadSettings();
                    if (settings.isMessageSound)
                        MyAudioManager.Instance.playFile("notification_sound.mp3");
                    if (settings.isMessageVibrate)
                        CrossVibrate.Current.Vibration();
                }
            }
            else
            {
                var alertHelper = AlertHelper.Instance;
                alertHelper.ShowToast($"New message from {chatName}", false);
            }

        }

        public void onMessageIdRecieved(string messageId)
        {
            addLog("onMessageIdRecieved()");
            if (currentMessage != null)
            {
                var i = _messageDBRepository.getMessageByMessageId(messageId);
                if (i == null)
                {
                    //new message
                    currentMessage.messageId = messageId;
                    string chatName = this.getChatNameFromMessage(currentMessage);
                    this._messageDBRepository.addMessage(currentMessage, chatName, MyEnumHelper.Instance.getChatTypeFromMessageType(currentMessage.messageType));
                    var th = TimeHelper.Instance;
                    var date = th.FromUnixTime(currentMessage.messageTime);
                    currentMessage.setFormatedTime(date, th.timeFormat);
#if WINDOWS_UWP
                    currentMessage.setFormatedDate(th.isSameDay(date, DateTime.Now), date, th.dateFormat);
#endif
                    mYImMessagesListener1?.onMessageRecieved(currentMessage, null);
                    mYImMessagesListener2?.onMessageRecieved(currentMessage, null);

                }
            }
        }

        private void readAllMessages()
        {
            addLog("readAllMessages()");
            var c = _messageDBRepository.getAllMessagesByChatId(currentChatId);
            List<MyMessage> unredMessages = new List<MyMessage>();
            if (c != null)
            {
                for (int i = c.Count - 1; i >= 0; i--)
                {
                    if (!c[i].isRedMessage && !c[i].isMine)
                        unredMessages.Add(c[i]);
                }
            }
            _messageDBRepository.setAllMessagesAsRed(this.currentChatId);
            fireOnMessageCounterchanged();
            fireOnMessagesRead();
            AeonixInfoService.Instance.updateRedMessages(unredMessages);
        }

        private string getChatNameFromMessage(MyMessage myMessage)
        {
            var remoteD = myMessage.getMessageRemoteDestination();
            string chatName = remoteD;
            Entities.Contact c;
            var chatType = MyEnumHelper.Instance.getChatTypeFromMessageType(myMessage.messageType);
            if (chatType == ChatType.IM)
            {
                c = ContactService.Instance.getContactByUserName(remoteD);
                if (c != null)
                    chatName = c.displayName;
            }
            else
            {
                c = ContactService.Instance.getContactByAlias(remoteD);
                if (c != null)
                    chatName = $"{c.displayName} ({remoteD})";
            }
            addLog("getChatNameFromMessage() is " + chatName);
            return chatName;
        }

        public void fireOnMessageCounterchanged()
        {
            var unRedChatCounter = _messageDBRepository.countAllUnRedMessages();
            addLog($"fireOnMessageCounterchanged {unRedChatCounter}");
            missedCounterListener?.onMessageCounterchanged(unRedChatCounter);
        }

        public void onMessageSendErr(InfoErr err)
        {
            mYImMessagesListener1?.onMessageSendErr(err);
            mYImMessagesListener2?.onMessageSendErr(err);

        }

        public string getChatIdFromRemoteDestination(string to, string type)
        {
            if (to.Length > 8 && type != "IM")
            {
                return to.Substring(to.Length - 8) + "_" + type;
            }
            else
                return to + "_" + type;
        }

        public void deleteChat(string chatId)
        {
            _messageDBRepository.deleteAllChatMessages(chatId);
            fireOnMessageDeleted();
            fireOnMessageCounterchanged();
        }

        public void deleteMessages(List<MyMessage> messages)
        {
            addLog("deleteMessages()");
            foreach (var m in messages)
                _messageDBRepository.DeleteMessageItem(m, currentChatId, ChatType.IM);

            fireOnMessageDeleted();
        }



        public void onMessageChanged(string myMessageId, bool isRead, string newText)
        {

        }



        public void fireOnMessageDeleted()
        {
            mYImMessagesListener1?.onMessageDeleted();
            mYImMessagesListener2?.onMessageDeleted();
        }

        public void fireOnMessagesRead()
        {
            mYImMessagesListener1?.onMessagesRead();
            mYImMessagesListener2?.onMessagesRead();
        }

        public void onMessageDeleted()
        {

        }

        public void onMessagesRead()
        {

        }
    }
}