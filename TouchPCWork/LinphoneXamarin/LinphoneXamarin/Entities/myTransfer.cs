using System;
using Linphone;
using LinphoneXamarin.Util;
using static LinphoneXamarin.Util.MySendRequestHelper;

namespace LinphoneXamarin.Entities
{
    public class myTransfer
    {
        public string oldCallId1 { set; get; }
        public string oldCallId2 { set; get; }
        public string newCallId { set; get; }
        public Endpoint endpoint1 { set; get; }
        public Endpoint endpoint2 { set; get; }



        public myTransfer(string oldCallId1, string oldCallId2, string newCallId, Endpoint deviceId1, Endpoint deviceId2)
        {
            this.oldCallId1 = oldCallId1;
            this.oldCallId2 = oldCallId2;
            this.newCallId = newCallId;
            this.endpoint1 = deviceId1;
            this.endpoint2 = deviceId2;
        }

    }
}
