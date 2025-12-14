using System;
using Linphone;
using LinphoneXamarin.Util;
using Xamarin.Forms;

namespace LinphoneXamarin.Entities
{
    public class CallInfo
    {
        public CallDirection callDirection { set; get; }
        public string callId { set; get; }
        public bool isRecorded { set; get; }
        public string duration { set; get; }
        public long time { set; get; }
        public string formattedTime { set; get; }
        public string formattedDate { set; get; }
        public string UIformattedDate { set; get; }


        public CallInfo(string callId, CallDirection callDirection, string duration, long time, bool isRecordedROD, bool isRecordedBRE)
        {
            this.callId = callId;
            this.callDirection = callDirection;
            this.isRecorded = isRecordedROD || isRecordedBRE;

            var th = TimeHelper.Instance;
            this.duration = TimeHelper.Instance.timeFromSec(duration);
            this.duration = th.timeFromSec(duration);
            this.time = time;
            var dt = th.FromUnixTime(time);
            formattedTime = dt.ToString(th.timeFormat);
            formattedDate = th.isSameDay(dt, DateTime.Now) ? (string)Application.Current.Resources["today"] : dt.ToString(th.dateFormat);
            UIformattedDate = formattedDate;
        }


    }
}
