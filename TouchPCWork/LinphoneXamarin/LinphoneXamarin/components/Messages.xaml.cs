
using Acr.UserDialogs;
using LinphoneXamarin.components.userControllers;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using Microsoft.AppCenter.Analytics;
using Plugin.Clipboard;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.ServiceModel.Channels;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.System;
using Windows.UI.ViewManagement.Core;
using Xamarin.CommunityToolkit.Extensions;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using static LinphoneXamarin.Util.MySendRequestHelper;
using static System.Net.Mime.MediaTypeNames;
using Device = Xamarin.Forms.Device;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Messages : ContentPage, MYImMessagesListener
    {
        public ICommand longPressedCommand { get; private set; }
        public ObservableCollection<MyMessage> allMessages;
        public string searchResultText { set; get; }
        private List<string> messageIDToDelete;

        private MessagesService messagesService;

        private List<int> searchResult;
        private int searchIndex = 0;
        private string chatId;
        private string destination;
        private ChatType chatType;
        private bool isShiftpressed;

        public Messages(string destination, string chatName, ChatType chatType)
        {
            InitializeComponent();
            if ((FlowDirection)Xamarin.Forms.Application.Current.Resources["FlowDirection"] == FlowDirection.RightToLeft)
                sendBtn.Rotation = 180;

            this.destination = destination;
            this.chatId = MessagesService.Instance.getChatIdFromRemoteDestination(destination, MyEnumHelper.Instance.getMessageTypeFromChatType(chatType));
            this.chatType = chatType;
            this.typeIcon.Source = MyEnumHelper.Instance.getIconFromChatType(chatType);
            this.nameLbl.Text = chatName;
            addLog($"chatId: {chatId}, destination: {destination}");
            searchInput.BindingContext = searchResultText;
            longPressedCommand = new Command<string>(onlongPressed);
            messageListView.BindingContext = longPressedCommand;
            addingLabelsGestures();



#if WINDOWS_UWP || ANDROID
            messageEntry.AutoSize = EditorAutoSizeOption.TextChanges;
#endif

        }

        void onlongPressed(string val)
        {
            addLog("onlongPressed: " + val);
            var index = messageIDToDelete.FindIndex(i => i.Equals(val));
            if (index > -1)
                messageIDToDelete.RemoveAt(index);
            else
                messageIDToDelete.Add(val);
            addLog("messageIDToDelete count: " + messageIDToDelete.Count);
            toolbarIconHandler();
        }

        private void toolbarIconHandler()
        {
            if (messageIDToDelete.Count == 0)
            {
                this.searchLbl.IsVisible = true;
                this.copyLbl.IsVisible = false;
            }
            else
            {
                this.searchLbl.IsVisible = false;
                this.copyLbl.IsVisible = true;
            }
        }

        private void copyToClipBoard()
        {
            var textToCopy = "";
            if (messageIDToDelete.Count == 1)
            {
                for (var i = 0; i < allMessages.Count; i++)
                {
                    if (allMessages[i].messageId.Equals(messageIDToDelete[0]))
                    {
                        textToCopy = allMessages[i].messageText;
                        break;
                    }

                }

            }
            else
            {

                foreach (var messageId in messageIDToDelete)
                {
                    for (var i = 0; i < allMessages.Count; i++)
                    {
                        if (allMessages[i].messageId.Equals(messageId))
                        {
                            textToCopy += "\n" + allMessages[i].messageText;
                            break;
                        }

                    }
                }
            }
            CrossClipboard.Current.SetText(textToCopy);
            messageIDToDelete.Clear();
            toolbarIconHandler();
            //TO DO erase highlited messages
            searchResultText = "";
            searchInput.BindingContext = searchResultText;
            //updateMessageList();
        }

        private void addingLabelsGestures()
        {
            copyLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(copyToClipBoard)
            });
            deleteLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(alertDeleteMessage)
            });

            searchLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(i => searchComponent.IsVisible = !searchComponent.IsVisible)
            });

            upLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => onUp()),
            });
            downLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => onDown()),
            });
            clearLbl.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => onClearSearch()),
            });

        }

        protected override void OnAppearing()
        {
            base.OnAppearing();


            Windows.UI.Xaml.Window.Current.Content.KeyDown += Window_KeyDown;
            messageIDToDelete = new List<string>();

            messagesService = MessagesService.Instance;
            messagesService.mYImMessagesListener2 = this;
            messagesService.enterChat(chatId);
            new Task(() =>
            {
                allMessages = messagesService.getAllMessages();
                if (allMessages.Count > 0)
                    updateMessageList(allMessages);
            }).Start();
            Device.StartTimer(TimeSpan.FromMilliseconds(200), () =>
            {
                Device.BeginInvokeOnMainThread(() =>
                {

                    messageIDToDelete.Clear();
                    toolbarIconHandler();

                    if (chatType == ChatType.SMS && !SharedData.Instance.smsSendAllowed)
                        disableSend(false);

                    else if (chatType == ChatType.WHATSAPP && !SharedData.Instance.whatsappAllowed)
                        disableSend(false);
                    else
                        enableSend();
                });
                return false;
            });

            SharedData.Instance.getCallService().setSecondaryComponentCallsListener(((CallsListener)_CallListView));
            AeonixInfoService.Instance.uIInfoListener2 = _CallListView;
            LoginService.Instance.loginRegistrationUiListener2 = _CallListView;
        }

        protected override void OnDisappearing()
        {
            Windows.UI.Xaml.Window.Current.Content.KeyDown -= Window_KeyDown;
            messageIDToDelete.Clear();
            messagesService.mYImMessagesListener2 = null;
            messagesService.leaveChat();
            NavigationPage.SetHasNavigationBar(this, false);
            SharedData.Instance.getCallService().setSecondaryComponentCallsListener(null);
            AeonixInfoService.Instance.uIInfoListener2 = null;
            LoginService.Instance.loginRegistrationUiListener2 = null;
            base.OnDisappearing();
        }

        private void Window_KeyDown(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs e)
        {

            isShiftpressed = e.OriginalKey.Equals(VirtualKey.Shift);
            addLog("isShiftpressed: " + isShiftpressed);
        }

        void EditorTextChanged(object sender, TextChangedEventArgs e)
        {

            try
            {
                if (isShiftpressed) return;
                string currentText = e.NewTextValue.Replace("\r", "\r\n");

                string lastText = "";

                if (!String.IsNullOrEmpty(e.OldTextValue))
                {
                    lastText = e.OldTextValue.Replace("\r", "\r\n");
                }

                var currentNumb = currentText.Length - currentText.Replace(Environment.NewLine, string.Empty).Length;
                var lastNumb = lastText.Length - lastText.Replace(Environment.NewLine, string.Empty).Length;

                if (currentNumb > lastNumb)
                {
                    messageEntry.Text = e.OldTextValue;
                    messageEntry.Unfocus();
                    onSend(null, null);
                }
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
        }

        async void alertDeleteMessage()
        {
            var title = "Are you sure you want to delete this message?";
            bool answer;
            if (messageIDToDelete.Count == 0)
            {
                title = "Are you sure you want to delete all messages?";
                answer = await DisplayAlert("", title, "Yes", "No");
                addLog("alertDeleteMessage: " + answer);
                if (answer)
                    messagesService.deleteChat(this.chatId);
            }
            else
            {
                if (messageIDToDelete.Count > 1)
                    title = "Are you sure you want to delete these " + messageIDToDelete.Count + " messages?";

                answer = await DisplayAlert("", title, "Yes", "No");
                addLog("alertDeleteMessage: " + answer);
                if (answer)
                {
                    var messagesToDelete = new List<MyMessage>();
                    foreach (var messageID in messageIDToDelete)
                    {
                        for (var i = 0; i < allMessages.Count; i++)
                        {
                            if (allMessages[i].messageId.Equals(messageID))
                            {
                                messagesToDelete.Add(allMessages[i]);
                                break;
                            }

                        }
                    }
                    messagesService.deleteMessages(messagesToDelete);

                    messageIDToDelete.Clear();
                    toolbarIconHandler();
                }

            }
        }

        async void sendMediaMessage(object sender, EventArgs e)
        {
            this.attacmentContainer.IsVisible = false;
            try
            {
                var options = new PickOptions
                {
                    FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>{{ DevicePlatform.UWP,
                        new[] { ".jpg", ".jpeg", ".wav", ".ac3", ".png", ".gif", ".bmp", ".mp4", ".avi", ".txt",".amr" }}})
                };

                var result = await FilePicker.PickAsync(chatType == ChatType.SMS ? options : null);
                if (result != null)
                {
                    addLog($"file: {result.FileName}");
                    var stream = await result.OpenReadAsync();
                    var b = UseBinaryReader(stream);
                    addLog($"file size: {b.Length}");
                    if (result.FileName.EndsWith("txt", StringComparison.OrdinalIgnoreCase) && b.Length > 64000)
                    {
                        DisplayAlert("File is too large", "Text file cannot exceed 64kb", "ok");
                    }
                    else
                    {
                        retrySendCounter = 0;
                        disableSend(true);
                        MessagesService.Instance.sendMessageMedia(result.FileName, b, this.chatType, this.destination);

                    }
                }

            }
            catch (Exception ex)
            {
                addLog(ex.ToString());
                DisplayAlert("Bad file format!", "Cannot send this type of file ", "ok");
            }


        }

        void toggleAttacmentContainer(object sender, EventArgs e)
        {
            this.attacmentContainer.IsVisible = !this.attacmentContainer.IsVisible;
        }

        async void sendLocationMessage(object sender, EventArgs e)
        {
            this.attacmentContainer.IsVisible = false;
            addLog("sendLocationMessage");
            this.disableSend(true);
            var location = await LocationHelper.getCurrentLocationAsync();
            this.enableSend();
            if (location == null || location.lat == -1)
                LocationHelper.LocationPermissionHandlerAsync();
            else
            {
                this.doSend(null, $"geolocation: acc:{location.accuracy}, lat:{location.lat}, lng: {location.lon}");
            }
        }

        private void onSend(object sender, EventArgs e)
        {
            if (!String.IsNullOrEmpty(messageEntry.Text))
            {
                retrySendCounter = 0;
                disableSend(true);
                doSend(null, messageEntry.Text.TrimEnd().Replace("\r", "\r\n"));
                Device.StartTimer(TimeSpan.FromMilliseconds(8000), () =>
                {
                    if (pending.IsVisible)
                    {
                        enableSend();
                        errorLblHandler();
                    }

                    return false;
                });
            }

        }

        private void onLayoutPressed(object sender, EventArgs e)
        {
            attacmentContainer.IsVisible = false;
            searchComponent.IsVisible = false;
        }

        private void openEmojyTrace(object sender, EventArgs e)
        {
            messageEntry.Focus();
            CoreInputView.GetForCurrentView().TryShow(CoreInputViewKind.Emoji);
        }

        private void doSend(string rawText, string text)
        {
            addLog("doSend(): " + text);
            messagesService.sendMessage(rawText != null ? rawText : text, text, this.chatType, this.destination);
            Analytics.TrackEvent("send message", null);
        }

        private void updateMessageList(ObservableCollection<MyMessage> allMessages)
        {
            addLog("updateMessageList()");
            string date = allMessages[0].formattedDate;
            for (var i = 1; i < allMessages.Count; i++)
            {
                if (allMessages[i].formattedDate.Equals(date))
                    allMessages[i].formattedDate = "";
                else
                    date = allMessages[i].formattedDate;
            }
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // populateGroupedMessages();
                messageListView.ItemsSource = allMessages;
                messageListView.ScrollTo(allMessages.Count - 1, -1, ScrollToPosition.MakeVisible, false);
            });
        }

        private void addMessage(MyMessage myMessage)
        {
            addLog("addMessage(): " + myMessage.agentName);

            try
            {
                if (allMessages.Count == 0)
                {
                    allMessages.Add(myMessage);
                    updateMessageList(allMessages);
                }
                else if (allMessages[allMessages.Count - 1].messageTime > myMessage.messageTime)
                {

                    addLog("the message is older then the last message");
                    new Task(() =>
                    {
                        allMessages = messagesService.getAllMessages();
                        if (allMessages.Count > 0)
                            updateMessageList(allMessages);
                    }).Start();
                }
                else
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        TimeHelper th = TimeHelper.Instance;
                        if (th.isSameDay(th.FromUnixTime(allMessages[allMessages.Count - 1].messageTime), th.FromUnixTime(myMessage.messageTime)))
                            myMessage.formattedDate = "";

                        allMessages.Add(myMessage);
                        Device.StartTimer(TimeSpan.FromMilliseconds(200), () =>
                        {
                            messageListView.ScrollTo(allMessages.Count - 1, -1, ScrollToPosition.MakeVisible, false);

                            return false;
                        });
                    });
                }
            }

            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "message_page");
            Console.WriteLine("omer222: " + message);
        }

        public void onMessageRecieved(MyMessage myMessage, Destination d)
        {
            addLog("onMessageRecieved()");
            try
            {
                if (myMessage.chatId != this.chatId)
                    return;

                messageIDToDelete.Clear();
                toolbarIconHandler();
                if (myMessage.isMine)
                {
                    enableSend();
                    if (string.IsNullOrEmpty(myMessage.messageMedia) && !myMessage.isLocationMessage)
                        messageEntry.Text = "";
                }


                if (allMessages.Count == 0 || !myMessage.messageId.Equals(allMessages[allMessages.Count - 1].messageId))
                    addMessage(myMessage);

                if (!myMessage.isMine && this.chatType.Equals(ChatType.WHATSAPP))
                    enableSend();

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        private void enableSend()
        {

            pending.IsVisible = false;

            attachmentBtn.IsEnabled = true;
            attachmentBtn.Opacity = 1;

            messageEntry.IsEnabled = true;
            messageEntry.Opacity = 1;
            
            messageEntry.Focus();

            sendBtn.IsEnabled = true;
            sendBtn.Opacity = 1;

            if (this.chatType.Equals(ChatType.WHATSAPP))
            {
                templateBtn.IsVisible = true;

                for (var i = 0; i < allMessages.Count; i++)
                {
                    if (!allMessages[i].isMine)
                        return;

                }
                messageEntry.IsEnabled = false;
                messageEntry.Opacity = 0.8;
                attachmentBtn.IsEnabled = false;
                attachmentBtn.Opacity = 0.5;
            }

        }


        private void disableSend(bool withPending)
        {
            this.attacmentContainer.IsVisible = false;
            pending.IsVisible = withPending;

            attachmentBtn.IsEnabled = false;
            attachmentBtn.Opacity = 0.5;

            sendBtn.IsEnabled = false;
            sendBtn.Opacity = 0.5;

            messageEntry.IsEnabled = false;
            messageEntry.Opacity = 0.8;

            templateBtn.IsVisible = false;
        }


        private string getDateTitle(TimeHelper th, DateTime date)
        {
            if (th.isSameDay(date, DateTime.Now))
                return (string)Xamarin.Forms.Application.Current.Resources["today"];
            else
                return date.ToShortDateString();
        }

        private void onSearchedClicked(object sender, TextChangedEventArgs e)
        {
            if (searchInput != null)
            {
                searchResultText = searchInput.Text;
                searchInput.BindingContext = searchResultText;
                doSearch(searchResultText);
            }
        }

        private void onClearSearch()
        {
            searchInput.Text = "";
            searchComponent.IsVisible = false;
        }

        private void onDown()
        {
            if (searchResult != null && searchResult.Count > 0)
            {
                searchIndex++;
                if (searchIndex >= searchResult.Count)
                    searchIndex = 0;

                addLog($"onDown count: {searchResult.Count}, index: {searchIndex}");
                messageListView.ScrollTo(searchResult[searchIndex]);
            }
        }

        private void onUp()
        {
            if (searchResult != null && searchResult.Count > 0)
            {
                searchIndex--;
                if (searchIndex < 0)
                    searchIndex = searchResult.Count - 1;

                addLog($"onUp count: {searchResult.Count}, index: {searchIndex}");

                messageListView.ScrollTo(searchResult[searchIndex]);

            }
        }

        private void doSearch(string text)
        {
            searchResult = new List<int>();

            for (var i = 0; i < this.allMessages.Count; i++)
            {
                if (this.allMessages[i].messageText.ToLower().IndexOf(text.ToLower()) > -1)
                    searchResult.Add(i);
            }
            if (searchResult.Count > 0)
            {
                searchIndex = 0;
                messageListView.ScrollTo(0);
            }

        }

        public void onMessageIdRecieved(string messageId)
        {

        }


        int retrySendCounter = 0;
        public void onMessageSendErr(InfoErr err)
        {
            addLog("onMessageSendErr() reason: " + err.ToString());

            if (err == InfoErr.BUSY)
            {
                Device.StartTimer(TimeSpan.FromMilliseconds(8000), () =>
                {
                    Device.BeginInvokeOnMainThread(() =>
                        {
                            try
                            {
                                if (retrySendCounter == 0)
                                {
                                    doSend(null, messageEntry.Text.TrimEnd().Replace("\r", "\r\n"));
                                }
                                else
                                {
                                    //todo
                                    enableSend();
                                    errorLblHandler();
                                }
                                retrySendCounter++;
                            }
                            catch (Exception e)
                            {
                                addLog(e.ToString());
                            }

                        });
                    return false;
                });

            }
            else
            {
                enableSend();
                errorLblHandler();
            }
        }

        private void errorLblHandler()
        {
            errorLbl.IsVisible = true;
            Device.StartTimer(TimeSpan.FromMilliseconds(5000), () =>
            {
                errorLbl.IsVisible = false;
                return false;
            });

        }

        private void OnPickerButtonClicked(object sender, EventArgs e)
        {
            var popup = new PickerModal(SharedData.Instance.whatsAppTemplates,
                selectedOption =>
                {
                    var text = selectedOption.description;
                    var rawText = selectedOption.description;
                    var template = SharedData.Instance.whatsAppTemplates.Find(t => t.description.Equals(text));
                    if (template != null)
                        text = "@@" + template.id;

                    disableSend(true);
                    this.doSend(rawText, text);
                },
                new Size(stack_layout.Width * 0.8, stack_layout.Height * 0.5));

            this.ShowPopup(popup);
        }



        private byte[] UseBinaryReader(Stream stream)
        {
            byte[] bytes;
            using (var binaryReader = new BinaryReader(stream))
            {
                bytes = binaryReader.ReadBytes((int)stream.Length);
            }
            return bytes;
        }

        public void onMessageChanged(string myMessageId, bool isRead, string newText)
        {
            for (var i = 0; i < allMessages.Count; i++)
            {
                if (allMessages[i].messageId.Equals(myMessageId))
                {
                    addLog("onMessageRead " + allMessages[i].messageId);
                    allMessages[i].isRedMessage = isRead;
                    if (newText != null)
                        allMessages[i].messageText = newText;

                    return;
                }

            }

        }

        public void onMessageDeleted()
        {

            allMessages = messagesService.getAllMessages();
            if (allMessages.Count > 0)
                updateMessageList(allMessages);
            else
            {
                Device.BeginInvokeOnMainThread(() =>
                {
                    Navigation.PopAsync(false);
                });

            }

        }

        public void onMessagesRead()
        {

        }
    }
}