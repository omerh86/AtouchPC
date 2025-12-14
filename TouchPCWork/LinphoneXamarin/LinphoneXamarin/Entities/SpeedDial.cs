using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Xamarin.Essentials;

namespace LinphoneXamarin.Entities
{
    public class SpeedDial : INotifyPropertyChanged, ISpeedDialAction
    {
        public int position { set; get; }
        private string _label;

        public string Label
        {
            get
            {
                return _label;
            }
            set
            {
                _label = value;
                OnPropertyChanged("Label");
            }
        }

        private string _number;
        public string Number
        {
            get
            {
                return _number;
            }
            set
            {
                _number = value;
                OnPropertyChanged("Number");
            }
        }


        private SpeedDialType _type;
        public SpeedDialType Type
        {
            get
            {
                return _type;
            }
            set
            {
                _type = value;
                OnPropertyChanged("Type");
            }
        }

        private FeatureButtonStatus _status;
        public FeatureButtonStatus Status
        {
            get
            {
                return _status;
            }
            set
            {
                _status = value;
                OnPropertyChanged("Status");
            }
        }

        public SpeedDial(int pos, SpeedDialType type, string label, string number)
        {
            this.Type = type;
            this.Label = label;
            this.Number = number;
            this.position = pos;
            this.Status = FeatureButtonStatus.Inactive;

        }


        private PropertyChangedEventHandler propertyChanged;
        event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
        {
            add
            {
                addLog($"propertyChanged added, {Label}, {value.GetHashCode()}");
                this.propertyChanged += value;

            }
            remove
            {
                addLog($"propertyChanged removed, {Label}, {value.GetHashCode()}");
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
            MyFileSystem.Instance.writeDebug(message, "SpeedDialModel");

        }

        public void onSpeedActionPressed()
        {

            var isDirectCallType = (Type & (SpeedDialType.Emergency | SpeedDialType.Speedial | SpeedDialType.VM)) != 0;

            if (isDirectCallType)
            {
                if (Type == SpeedDialType.VM)
                {
                    if (SharedData.Instance.isVMMessagesAllowed)
                    {
                        ((App)App.Current).goVMPage();
                    }
                    else
                    {
                        var VoiceMail = ContactService.Instance.VoicMail;
                        if (VoiceMail != null)
                        {
                            var cs = SharedData.Instance.getCallService();
                            cs.setIsVMPressed();
                            cs.setVM_DTMF(MyFileSystem.Instance.loadSettings().voiceMailPassword);
                            CallService.Instance.callAsync(VoiceMail.primaryAlias, this.Label, false, this.Label);
                        }
                        else
                            addLog("VoiceMail is null");
                    }
                }
                else
                {
                    CallService.Instance.callAsync(this.Number, this.Label, false, this.Label, Type == SpeedDialType.Emergency);
                }

            }
          
            else
                AeonixInfoService.Instance.onFeatureButtonAction(position);

        }
      
    }
}
