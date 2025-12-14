using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Linphone;
using LinphoneXamarin.Util;
using Xamarin.Forms;
using static LinphoneXamarin.Util.MySendRequestHelper;

namespace LinphoneXamarin.Entities
{
    public class BaseContact : INotifyPropertyChanged
    {
        public string userName { set; get; }
        private string _displayName;
        public string displayName
        {
            get
            {
                return _displayName;
            }
            set
            {
                if ((value == null || value == "") && primaryAlias != null)
                    _displayName = primaryAlias.ToString();
                else
                {
                    var decodedName = System.Net.WebUtility.UrlDecode(value);
                    _displayName = decodedName;
                }
            }
        }
        public string firstName { set; get; }
        public string email { set; get; }
        public string primaryAlias { set; get; }
        public List<string> allAliases { set; get; }
        public List<ExtNumber> allExternalAliases { set; get; }
        public string company { get; set; }
        public string department { get; set; }
        public string description { get; set; }
        public string homeAddress { get; set; }
        public string phonebook { get; set; }
        private long _imageSignature;
        public long imageSignature
        {
            set
            {
                _imageSignature = value;
                hasImage = value > 0 ? true : false;
            }
            get
            {
                return _imageSignature;
            }
        }
        public bool hasImage { set; get; }
        public ContactType type { set; get; }

        private bool _isFav;
        public bool isFav
        {
            get
            {
                return _isFav;
            }
            set
            {
                _isFav = value;
                OnPropertyChanged("isFav");
            }
        }

        private Presence _presenceStatus;
        public Presence presenceStatus
        {
            get
            {
                return _presenceStatus;
            }
            set
            {
                _presenceStatus = value;
                OnPropertyChanged("presenceStatus");
            }
        }

        public string monitorCrossRefID { set; get; }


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
            this.propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameOfProperty));
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "BaseContact");

        }

    }
}
