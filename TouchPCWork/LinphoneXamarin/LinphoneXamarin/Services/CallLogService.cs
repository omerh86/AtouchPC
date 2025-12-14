using System;
using LinphoneXamarin.Entities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Linphone;
using System.Threading.Tasks;
using System.Diagnostics.Contracts;
using LinphoneXamarin.Util;
using Xamarin.Forms;

namespace LinphoneXamarin.Services
{
    public sealed class CallLogService : CalllogListener
    {
        public int missedCallcounter { set; get; }
        public List<MyCallLog> allCallsLog { set; get; }
        private static CallLogService instance = null;
        private static readonly object padlock = new object();
        private int callLogChunkNumber;
        public IMissedCounterListener missedCounterListener { set; get; }
        public IVMCounterListener featureMissedCounterListener { set; get; }
        public CalllogListener calllogListener { set; get; }

        CallLogService()
        {
            missedCallcounter = 0;
            allCallsLog = new List<MyCallLog>();
            AeonixInfoService.Instance.calllogListener = this;
        }


        public static CallLogService Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new CallLogService();
                    }
                    return instance;
                }
            }
        }


        public void setMissedCounter(int counter)
        {
            addLog("setMissedCounter, counter is:  " + counter);
            missedCallcounter = counter;
            if (missedCounterListener != null)
            {
                missedCounterListener.onCallCounterchanged(counter);
            }

#if WINDOWS_UWP
            AlertHelper.Instance.updateCallLogBadge(counter);
#endif

        }

        public void setVMCounter(int counter, bool shouldInformUser)
        {
            addLog("setVMCounter, counter is:  " + counter);
            featureMissedCounterListener?.onVMCounterChanged(counter);
            if (shouldInformUser && counter > 0)
                AlertHelper.Instance.ShowToast((string)Application.Current.Resources["new_vm_message"],false);
        }

        public void clearCallLogs()
        {
            addLog("clearCallLogs()");
            allCallsLog.Clear();
        }

        private void addLog(string message)
        {
            Console.WriteLine("omer3232: " + message);
            MyFileSystem.Instance.writeDebug(message, "calllog_service");
        }

        public void getCallLog(bool isInfoStateMachineOperation = false)
        {
            callLogChunkNumber = 0;
            allCallsLog.Clear();
            AeonixInfoService.Instance.getCallLogs(callLogChunkNumber, isInfoStateMachineOperation);
        }

        public void getMoreCallLog()
        {
            callLogChunkNumber++;
            AeonixInfoService.Instance.getCallLogs(callLogChunkNumber);
        }

        public void onCallLogListChanged(List<MyCallLog> cl)
        {
            allCallsLog.AddRange(cl);
            this.calllogListener?.onCallLogListChanged(cl);
        }

        public bool shouldRefresh()
        {
            addLog($"callLogChunkNumber is {callLogChunkNumber}");
            return callLogChunkNumber == 0;
        }

        public void onCallLogRequestError(InfoErr err)
        {
            if (callLogChunkNumber > 0)
                callLogChunkNumber--;

            this.calllogListener?.onCallLogRequestError(InfoErr.NO_DATA);
        }
    }
}