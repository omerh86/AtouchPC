using System;
using System.ComponentModel;
using Linphone;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using SQLite;
using Xamarin.Forms;

namespace LinphoneXamarin.Entities
{
    public class MyMessage : INotifyPropertyChanged
    {
        [PrimaryKey]
        public string messageId { set; get; }   //Include messageId as kept in the Aeonix side
        public string chatId { set; get; }      //Include userId or groupId that the message belong to
        public string messageMedia { set; get; }
        public string agentId { set; get; }
        public long messageTime { set; get; }
        public string sender { set; get; }
        public string receiver { set; get; }
        public string messageType { set; get; }

        private string _messageText;
        public string messageText
        {
            get
            {
                return _messageText;
            }
            set
            {
                _messageText = value;
                OnPropertyChanged("messageText");
            }
        }

        private bool _isRedMessage;

        public bool isRedMessage
        {
            get
            {
                return _isRedMessage;
            }
            set
            {
                _isRedMessage = value;
                OnPropertyChanged("isRedMessage");
            }
        }
        private bool _isMine;

        public bool isMine
        {
            get
            {
                return _isMine;
            }
            set
            {
                _isMine = value;
                OnPropertyChanged("isMine");
            }
        }

        private bool _isLocationMessage;
        public bool isLocationMessage
        {
            get
            {
                return _isLocationMessage;
            }
            set
            {
                _isLocationMessage = value;
                OnPropertyChanged("isLocationMessage");
            }
        }
        public string formattedTime { set; get; }
        private string _formattedDate;
        public string formattedDate
        {
            get
            {
                return _formattedDate;
            }
            set
            {
                _formattedDate = value;
                OnPropertyChanged("formattedDate");
            }
        }


        private string _agentName;
        public string agentName
        {
            get
            {
                return _agentName;
            }
            set
            {
                _agentName = value;
                OnPropertyChanged("agentName");
            }
        }

        public bool isTemp { set; get; }

        public MyMessage() { }

        public MyMessage(string messageId, string chatId, string messageText, long messageTime, string sender, string receiver, bool isRedMessage, string messageType, string messageMedia)
        {
            this.messageId = messageId;
            this.chatId = chatId;
            this.messageType = messageType;
            this.messageText = messageText;
            this.messageTime = messageTime;
            this.sender = sender;
            this.receiver = receiver;
            this.isMine = sender.Equals(ContactService.Instance.myContact.userName) ? true : false;
            this.isLocationMessage = !String.IsNullOrEmpty(messageText) && messageText.IndexOf("geolocation:") > -1;

            this.isRedMessage = isRedMessage;
            this.messageType = messageType;
            this.messageMedia = messageMedia;
        }

        public string getMessageRemoteDestination()
        {
            return isMine ? receiver : sender;
        }

        public void setFormatedTime(DateTime dt, string timeFormat)
        {
            formattedTime = dt.ToLocalTime().ToString(timeFormat);
        }

        public void setFormatedDate(bool isToday, DateTime dt, string dateFormat)
        {
            formattedDate = isToday ? (string)Application.Current.Resources["today"] : dt.ToString(dateFormat);

        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string nameOfProperty)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(nameOfProperty));
        }


    }
}
