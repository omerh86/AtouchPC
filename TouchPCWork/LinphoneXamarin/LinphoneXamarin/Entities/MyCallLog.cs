using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Linphone;
using LinphoneXamarin.Util;
using Xamarin.Forms;

namespace LinphoneXamarin.Entities
{
    public class MyCallLog
    {
        public string id { set; get; }
        public string displayName { set; get; }
        public ImageSource image { set; get; }
        public string alias { set; get; }
        public List<CallInfo> callsInfo { set; get; }
        public Contact contact { set; get; }
        public string contactUserName { set; get; }
        public bool hasImage { set; get; }
        public bool isRecorded { set; get; }
        public bool hasFav { set; get; }
        public MyCallLog(string id, string alias, List<CallInfo> callsInfo, Contact contact, bool isRecorded)
        {
            this.id = id;
            this.isRecorded = isRecorded;
            this.alias = alias;
            this.callsInfo = callsInfo;
            this.contact = contact;
            this.contactUserName = contact.userName;
            this.displayName = contact.displayName;
            this.image = contact.image;
            this.hasImage = contact.hasImage;
            this.hasFav = (contact.type & (ContactType.Aeonix | ContactType.External | ContactType.Group)) != 0;
        }

    }
}
