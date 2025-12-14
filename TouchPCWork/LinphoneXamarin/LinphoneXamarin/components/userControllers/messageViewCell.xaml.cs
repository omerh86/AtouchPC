using Acr.UserDialogs;
using Linphone;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel.Channels;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.UI.Xaml.Controls;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components.userControllers
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MessageViewCell : StackLayout
    {

        public ICommand longPressCommand { get; private set; }
        private bool isPendingDelete;


        public MessageViewCell()
        {
            InitializeComponent();
            longPressCommand = new Command<string>(onlongPressed);

            message_layout.BindingContext = longPressCommand;
            stack.BindingContext = this;

            setMessageColor();
            dateTitle.Text = formattedDate;

            if (isMine)
            {
                message_layout.HorizontalOptions = LayoutOptions.EndAndExpand;
                message_layout.Margin = new Thickness(20, 1, 1, 1);
            }
            else
            {
                message_layout.HorizontalOptions = LayoutOptions.StartAndExpand;
                message_layout.Margin = new Thickness(1, 1, 20, 1);
            }
            message_layout.IsVisible = true;


        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "MessageViewCell");
        }


        void onlongPressed(string val)
        {
#if WINDOWS_UWP
            if (val.Equals("long"))
            {

                Xamarin.Forms.Device.BeginInvokeOnMainThread(() =>
            {
                doLongPress();
            });
            }

#else
            doLongPress();
#endif
        }

        async void onShortPressed(object sender, EventArgs e)
        {
            if (isLocation)
            {
                try
                {
                    char[] a = { ':', ',' };
                    var p = messageText.Split(a);
                    var location = new Location(double.Parse(p[p.Length - 3]), double.Parse(p[p.Length - 1]));
                    //Launching Maps
                    await Map.OpenAsync(location);
                }
                catch (Exception error)
                {
                    UserDialogs.Instance.Alert("There was a problem showing map ");
                    addLog(error.ToString());
                }
            }
            else if (!String.IsNullOrEmpty(messageMedia) && !activityIndicator.IsRunning)
            {

                activityIndicator.IsRunning = true;
                var b = await MessagesService.Instance.getMediaAsync(messageMedia);
                activityIndicator.IsRunning = false;
                if (!b)
                    UserDialogs.Instance.Alert("There was a problem loading the file! ");


            }
        }

        private void doLongPress()
        {
            isPendingDelete = !isPendingDelete;
            setMessageColor();
            Execute(longActionPressedCommand, messageId);
        }


        public static readonly BindableProperty longActionPressedCommandProperty =
BindableProperty.Create("longActionPressedCommand", typeof(ICommand), typeof(MessageViewCell), null);
        public ICommand longActionPressedCommand
        {
            get { return (ICommand)GetValue(longActionPressedCommandProperty); }
            set { SetValue(longActionPressedCommandProperty, value); }
        }

        public static readonly BindableProperty agentNameProperty =
BindableProperty.Create("agentName", typeof(string), typeof(MessageViewCell), null);

        public string agentName
        {
            get
            {
                return (string)GetValue(agentNameProperty);

            }
            set
            {
                SetValue(agentNameProperty, value);

            }
        }

        public static readonly BindableProperty messageTextProperty =
BindableProperty.Create("messageText", typeof(string), typeof(MessageViewCell), null);

        public string messageText
        {
            get
            {
                string messageText = (string)GetValue(messageTextProperty);
                return messageText;
            }
            set
            {
                SetValue(messageTextProperty, value);

            }
        }

        public static readonly BindableProperty messageMediaProperty =
BindableProperty.Create("messageMedia", typeof(string), typeof(MessageViewCell), null);

        public string messageMedia
        {
            get
            {
                return (string)GetValue(messageMediaProperty); ;
            }
            set
            {
                SetValue(messageMediaProperty, value);

            }
        }

        public static readonly BindableProperty isLocationProperty =
BindableProperty.Create("isLocation", typeof(bool), typeof(MessageViewCell), null);

        public bool isLocation
        {
            get
            {
                return (bool)GetValue(isLocationProperty); ;
            }
            set
            {
                SetValue(isLocationProperty, value);

            }
        }


        public static readonly BindableProperty messageIdProperty =
BindableProperty.Create("messageId", typeof(string), typeof(MessageViewCell), null);

        public string messageId
        {
            get
            {
                string messageId = (string)GetValue(messageIdProperty);
                return messageId;
            }
            set
            {
                SetValue(messageIdProperty, value);

            }
        }

        public static readonly BindableProperty formattedTimeProperty =
BindableProperty.Create("formattedTime", typeof(string), typeof(MessageViewCell), null);

        public string formattedTime
        {
            get
            {
                string formattedTime = (string)GetValue(formattedTimeProperty);
                return formattedTime;
            }
            set
            {
                SetValue(formattedTimeProperty, value);

            }
        }

        public static readonly BindableProperty formattedDateProperty =
BindableProperty.Create("formattedDate", typeof(string), typeof(MessageViewCell), null);

        public string formattedDate
        {
            get
            {
                string formattedDate = (string)GetValue(formattedDateProperty);
                return formattedDate;
            }
            set
            {
                SetValue(formattedDateProperty, value);

            }
        }

        public static readonly BindableProperty isTempProperty =
BindableProperty.Create("isTemp", typeof(bool), typeof(MessageViewCell), true);

        public bool isTemp
        {
            get
            {
                bool isTemp = (bool)GetValue(isTempProperty);
                return isTemp;
            }
            set
            {
                SetValue(isTempProperty, value);

            }
        }

        public static readonly BindableProperty isMineProperty =
BindableProperty.Create("isMine", typeof(bool), typeof(MessageViewCell), true);

        public bool isMine
        {
            get
            {
                bool isMine = (bool)GetValue(isMineProperty);
                return isMine;
            }
            set
            {
                SetValue(isMineProperty, value);

            }
        }

        public static readonly BindableProperty isRedMessageProperty =
BindableProperty.Create("isRedMessage", typeof(bool), typeof(MessageViewCell), true);

        public bool isRedMessage
        {
            get
            {
                bool isRedMessage = (bool)GetValue(isRedMessageProperty);
                return isRedMessage;
            }
            set
            {
                SetValue(isRedMessageProperty, value);

            }
        }

        public static readonly BindableProperty searchResultTextProperty =
BindableProperty.Create("searchResultText", typeof(string), typeof(MessageViewCell), "bbb");

        public string searchResultText
        {
            get
            {
                string searchResultText = (string)GetValue(searchResultTextProperty);
                return searchResultText;
            }
            set
            {
                SetValue(searchResultTextProperty, value);

            }
        }

        public static void Execute(ICommand command, object val)
        {
            if (command == null) return;
            if (command.CanExecute(null))
            {
                command.Execute(val);
            }
        }

        private void setMessageColor()
        {
            if (isPendingDelete)
            {
                message_layout.BackgroundColor = Color.LightBlue;
                message_layout.Opacity = 0.5;
            }
            else if (searchResultText != null && searchResultText.Length > 0 && messageText != null && messageText.ToLower().IndexOf(searchResultText.ToLower()) > -1)
            {
                message_layout.BackgroundColor = Color.Yellow;
                message_layout.Opacity = 1;
            }
            else if (this.agentName != null)
                message_layout.BackgroundColor = Color.FromHex("#bfd3f5");
            else
            {
                message_layout.BackgroundColor = isMine ? Color.FromHex("#defae0") : Color.FromHex("#ede6e6");
                message_layout.Opacity = 1;
            }
        }

        protected override void OnPropertyChanged(string propertyName)
        {
            base.OnPropertyChanged(propertyName);

            switch (propertyName)
            {
                case "agentName":
                    addLog(this.agentName);
                    agentNameLbl.IsVisible = this.agentName != null;
                    this.setMessageColor();
                    break;
                case "searchResultText":
                    this.setMessageColor();
                    break;
                case "isMine":
                    this.setMessageColor();
                    if (isMine)
                    {
                        message_layout.HorizontalOptions = LayoutOptions.EndAndExpand;
                        message_layout.Margin = new Thickness(20, 1, 1, 1);
                    }
                    else
                    {
                        message_layout.HorizontalOptions = LayoutOptions.StartAndExpand;
                        message_layout.Margin = new Thickness(1, 1, 20, 1);
                    }
                    break;
                case "formattedDate":
                    dateTitle.Text = formattedDate;
                    break;
                case "messageText":
                    addLog($"messageTextChanged: {this.messageText}");
                    textLbl.Text = this.messageText;
                    break;
            }
        }

    }
}