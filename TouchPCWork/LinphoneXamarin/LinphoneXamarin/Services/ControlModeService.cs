using Linphone;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xamarin.Forms;

namespace LinphoneXamarin.Services
{
    class ControlModeService : ICallsService, ICallEventListener
    {
        public MyConferenceCallListener myConferenceCallListener { set; get; }
        public CallViewInitiater callViewInitiater { set; get; }
        public List<MyCall> myCalls;
        MyFileSystem fileSystem;
        private bool isVMPressed;
        private string vmDTMF;
        private static ControlModeService instance = null;
        private static readonly object padlock = new object();
        private CallsListener callsListener;
        private CallsListener componentCallsListener1;
        private CallsListener componentCallsListener2;

        private MYAudioListener myAudioListener;
        ControlModeService()
        {
            myCalls = new List<MyCall>();
            fileSystem = MyFileSystem.Instance;

        }
        public static ControlModeService Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new ControlModeService();
                    }
                    return instance;
                }
            }
        }

        public void onTransferEvent(myTransfer myTransfer)
        {
            addLog("onTransferEvent()");
            var myContact = ContactService.Instance.myContact;
            var endpoint = myTransfer.endpoint1;
            if (extractUserNameFromDeviceID(myTransfer.endpoint1.deviceID).Equals(myContact.userName))
                endpoint = myTransfer.endpoint2;

            var relevantCall = myCalls.Find(delegate (MyCall c)
            {
                return c.callid.Equals(myTransfer.oldCallId1);
            });
            if (relevantCall == null)
            {
                relevantCall = myCalls.Find(delegate (MyCall c)
                {
                    return c.callid.Equals(myTransfer.oldCallId2);
                });
                if (relevantCall == null)
                {
                    // no call was found
                    if (myCalls.Count > 0 && myCalls[0] != null)
                    {
                        relevantCall = myCalls[0];
                    }

                }
            }
            relevantCall.callid = myTransfer.newCallId;
            relevantCall.isHeld = false;
            if (endpoint.restricted == null)
                updateMyCallParamsFromDeviceId(relevantCall, endpoint.deviceID, null);
            else
            {
                relevantCall.name = (string)Application.Current.Resources["anonymous"];
                addLog("onTransferEvent, not updating caller params because caller is restricted");
            }

            addLog($"onTransferEvent, new callId: {relevantCall.callid}, name: {relevantCall.name}");
            fireOnMycallsUpdated();
            if (this.callsListener != null)
                this.callsListener.onTransfered(myCalls);

        }

        private string extractUserNameFromDeviceID(string deviceId)
        {
            char[] splitChars = { '>', '/' };
            var a = deviceId.Split('>');
            if (a != null && a.Length > 1 && a[1] != null)
            {
                var b = a[1].Split('/');
                return b[0];
            }
            return "";
        }

        public void onHold(string callId)
        {
            addLog("onHold()");
            MyCall call = myCalls.Find(c => c.callid.Equals(callId));
            if (call != null)
            {
                call.state = CallState.Paused;
                fireOnMycallsUpdated();
            }
        }
        public void onHoldByRemote(string callId)
        {
            addLog("onHoldByRemote()");
            MyCall call = myCalls.Find(c => c.callid.Equals(callId));
            if (call != null)
            {
                call.isHeld = true;
                fireOnMycallsUpdated();
            }
        }

        public void onRetrieve(string callId)
        {
            addLog("onRetrieve()");
            MyCall call = myCalls.Find(c => c.callid.Equals(callId));
            if (call != null)
            {
                call.state = CallState.StreamsRunning;
                setCurrentCall(callId);
            }

        }

        public void onRetrieveByRemote(string callId)
        {
            addLog("onRetrieveByRemote()");
            MyCall call = myCalls.Find(c => c.callid.Equals(callId));
            if (call != null)
            {
                call.isHeld = false;
                fireOnMycallsUpdated();
            }
        }


        public void onDelivered(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, string originalCalledIdentifier, bool isRestricted)
        {
            addLog("onDelivered()");
            ContactService cs = ContactService.Instance;
            var isIncomingCall = calledDeviceIdentifier.IndexOf(cs.myContact.userName) == -1;
            var index = myCalls.FindIndex(c => c.callid.Equals(callId));
            MyCall relevantCall = myCalls.Find(c => c.callid.Equals(callId));

            if (relevantCall == null)
            {
                relevantCall = new MyCall("", "", "", "", isIncomingCall ? CallState.IncomingReceived : CallState.OutgoingRinging, false);
                myCalls.Insert(0, relevantCall);
            }

            if (!isRestricted)
                updateMyCallParamsFromDeviceId(relevantCall, isIncomingCall ? calledDeviceIdentifier : alertedDeviceIdentifier, originalCalledIdentifier);
            else
            {
                relevantCall.name = (string)Application.Current.Resources["anonymous"];
                addLog("onDelivered(), not updating caller params because caller is restricted");
            }

            relevantCall.callid = callId;

            callViewInitiater.onInitiateCallViewAsync();
            setCurrentCall(callId);

            if (myCalls[0].state == CallState.IncomingReceived)
            {
                var numberOfIncomingCalls = 0;
                foreach (MyCall c in myCalls)
                {
                    if (c.state.Equals(CallState.IncomingReceived))
                        numberOfIncomingCalls++;
                }
                if (String.IsNullOrEmpty(originalCalledIdentifier))
                    AlertHelper.Instance.ShowToast($"{(string)Application.Current.Resources["incoming_call_from"]} {myCalls[0].name} {myCalls[0].alias}", true, numberOfIncomingCalls);

            }
        }

        public void onEstablished(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, bool isRestricted)
        {
            addLog("onEstablished()");
            var index = myCalls.FindIndex(c => c.callid.Equals(callId));
            if (index > -1)
            {
                myCalls[index].state = CallState.StreamsRunning;
                if (myCalls[index].connectedTime == -1)
                    myCalls[index].connectedTime = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
                setCurrentCall(callId);
            }
            else
            {
                //establish without delivered
                addLog("established occurred without delivered before!");
                onDelivered(callId, calledDeviceIdentifier, alertedDeviceIdentifier, null, isRestricted);
                var result = myCalls.Find(c => c.callid.Equals(callId));
                if (result != null)
                {
                    result.state = CallState.StreamsRunning;
                    if (myCalls[index].connectedTime == -1)
                        myCalls[index].connectedTime = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
                    setCurrentCall(callId);
                }
            }
            AlertHelper.Instance.removeUWPToastNotification();
        }

        public void onCleared(string callId, string dropedDeviceIdentifier)
        {
            addLog($"onCleared(): {callId}, dropedDeviceIdentifier:{dropedDeviceIdentifier}");
            var call = myCalls.Find(c => c.callid.Equals(callId));
            if (call != null)
            {
                if (call.isInConference && call.conferenceParticipates != null)
                {
                    addLog("this is conference call");
                    var ep = SharedData.Instance.controlModeEP;
                    addLog($"this DeviceIdentifier is {ep}");
                    if (dropedDeviceIdentifier.IndexOf(ep) == -1)
                    {
                        addLog($"ignore this clear event");
                        return;
                    }
                    //var index = call.conferenceParticipates.FindIndex(p => p.Equals(ContactService.Instance.myContact.primaryAlias));
                    //if (index > -1 && call.conferenceParticipates.Count > 1)
                    //    return;
                }
                myCalls.Remove(call);
                addLog($"calls count: {myCalls.Count}");
                setCurrentCall(callId);
                if (myCalls.Count == 0)
                {
                    callViewInitiater.onDestroyCallView();
                    AlertHelper.Instance.removeUWPToastNotification();
                }

            }
        }

        public void onMute(bool isMute)
        {
            addLog($"onMute(): {isMute}");
            if (myCalls != null && myCalls.Count > 0 && myCalls[0] != null && isMute != myCalls[0].isMute)
            {
                myCalls[0].isMute = isMute;
                if (myAudioListener != null)
                {
                    myAudioListener.onMuteChanged(myCalls[0].isMute);
                }
            }
        }

        private void updateMyCallParamsFromDeviceId(MyCall call, string deviceId, string originalCalledIdentifier)
        {
            addLog("updateCallFromDeviceId(): " + deviceId);
            char[] splitChars1 = { '<', '>' };
            char splitChar2 = '/';
            var a = deviceId.Split(splitChars1);
            try
            {
                var b = a[1].Split(splitChar2);
                call.alias = b[0];
                var names = a[2].Split(splitChar2);
                call.userName = names[0];
                if (names.Length > 1 && names[1] != null)
                    call.name = names[1];

                if (!String.IsNullOrEmpty(originalCalledIdentifier))
                {
                    //this is ULA
                    names = originalCalledIdentifier.Split(splitChar2);
                    if (names != null && names.Length > 1 && names[1] != null)
                    {
                        call.name += $" calling {names[1]}";
                        call.alias = "";
                    }
                }
            }
            catch (Exception e)
            {
                addLog($"updateCallFromDeviceId failed: {e.ToString()}");
            }
        }

        private void fireOnMycallsUpdated()
        {
            if (this.callsListener != null)
            {
                this.callsListener.onListUpdated(myCalls);
                this.callsListener.onCurrentCallChanged(myCalls);
            }
            if (componentCallsListener1 != null)
                componentCallsListener1.onListUpdated(myCalls);
            if (componentCallsListener2 != null)
                componentCallsListener2.onListUpdated(myCalls);
        }

        private void addLog(string message)
        {
            fileSystem.writeDebug(message, "Control_Mode_Service");
            Console.WriteLine("omer420: " + message);
        }

        public void answerCallByCallId(string callId)
        {
            addLog("answerCallByCallId");
            new ControlMode().answerCall(callId, getEpID());
        }

        public void answerCall(bool isVideo)
        {
            addLog("answerCall");
            new ControlMode().answerCall(myCalls[0].callid, getEpID());
        }

        public void CreateConference()
        {
            addLog("CreateConference");
            try
            {
                if (myCalls.Count > 1 &&
               myCalls[0] != null &&
               myCalls[1] != null)
                {
                    myCalls[0].isInConference = true;
                    AeonixInfoService.Instance.setConference(myCalls[1].callid, myCalls[0].callid);
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        public void terminateCallByCallID(string callId)
        {
            addLog("terminateCallByCallID()");
            doTerminate(callId);
        }

        public void terminateCall()
        {
            addLog("terminateCall()");
            try
            {
                doTerminate(myCalls[0].callid);
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private void doTerminate(string callId)
        {
            MyCall call = myCalls.Find(c => c.callid.Equals(callId));
            if (call != null)
            {
                var reason = call.state == CallState.IncomingReceived ? "suspend" : null;
                new ControlMode().terminateCall(callId, getEpID(), reason);
            }
        }

        public void HoldByCallId(string callId)
        {
            addLog("HoldByCallId");
        }

        public void RetrieveByCallId(string callId)
        {
            addLog("RetrieveByCallId");
        }

        public void toggleHold()
        {
            addLog("toggleHold");
            try
            {
                if (myCalls[0].state == CallState.Paused)
                    new ControlMode().retrieveCall(myCalls[0].callid, getEpID());
                else
                    new ControlMode().holdCall(myCalls[0].callid, getEpID());
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        public void transfer(MyCall desiredCall)
        {
            addLog("transfer");
            new ControlMode().transferCall(myCalls[0].callid, desiredCall.callid, getEpID());
        }

        public void onMuteToggle()
        {
            addLog("onMuteToggle");
            if (myCalls != null && myCalls.Count > 0 && myCalls[0] != null)
            {
                myCalls[0].isMute = !myCalls[0].isMute;
                new ControlMode().muteCall($"N<>{MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix).userName}", myCalls[0].isMute);

                if (myAudioListener != null)
                {
                    myAudioListener.onMuteChanged(myCalls[0].isMute);
                }
            }
        }

        public void setMYAudioListener(MYAudioListener mYAudioListener)
        {
            this.myAudioListener = mYAudioListener;
        }

        public List<MyCall> getMyCalls()
        {
            return myCalls;
        }

        public void SendDtmf(string dtmf)
        {
            addLog("SendDtmf");
            new ControlMode().sendDtmf(myCalls[0].callid, getEpID(), dtmf);
        }

        public void switchCurrentCall()
        {
            addLog("switchCurrentCall()");
            try
            {
                new ControlMode().holdCall(myCalls[0].callid, getEpID());
                new Task(() =>
                {
                    Thread.Sleep(500);
                    new ControlMode().retrieveCall(myCalls[1].callid, getEpID());
                }).Start();

            }
            catch (Exception e)
            {
                addLog("switch failed: " + e);
            }
        }

        public void switchCurrentCallByCallid(string callid)
        {
            addLog("switchCurrentCallByCallid()");
            try
            {
                new ControlMode().holdCall(myCalls[0].callid, getEpID());
                new Task(() =>
                {
                    Thread.Sleep(500);
                    new ControlMode().retrieveCall(callid, getEpID());
                }).Start();

            }
            catch (Exception e)
            {
                addLog("switch failed: " + e);
            }
        }

        public void removeComponentCallsListener()
        {
            componentCallsListener1 = null;
            componentCallsListener2 = null;
        }


        public void setCallsListener(CallsListener callListener)
        {
            this.callsListener = callListener;
        }

        public void setMainComponentCallsListener(CallsListener callListener)
        {
            this.componentCallsListener1 = callListener;
        }

        public void setSecondaryComponentCallsListener(CallsListener callListener)
        {
            this.componentCallsListener2 = callListener;
        }

        public void setCallViewInitiater(CallViewInitiater callViewInitiater)
        {
            this.callViewInitiater = callViewInitiater;
        }

        public void setCallAddressUserName(string userName)
        {
            addLog("setCallAddressUserName()");

        }

        public string getStatus()
        {
            addLog("getStatus");

            if (myCalls.Count > 0 && myCalls[0] != null)
            {
                addLog($"call status is(1): {myCalls[0].state}");
                if (myCalls[0].state == CallState.StreamsRunning)
                    return "CONNECTED";
                if (myCalls[0].state == CallState.OutgoingRinging || myCalls[0].state == CallState.OutgoingProgress || myCalls[0].state == CallState.OutgoingInit || myCalls[0].state == CallState.OutgoingEarlyMedia)
                    return "RING";
                if (myCalls[0].state == CallState.Paused || myCalls[0].state == CallState.Pausing || myCalls[0].state == CallState.PausedByRemote)
                    return "HOLD";

            }
            return "NO_CALL";

        }


        public void SendDtmfByCallId(string dtmf, string callId)
        {
            addLog("SendDtmfByCallId() dtmf:" + dtmf);
            try
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i] != null && myCalls[i].callid.Equals(callId))
                    {
                        new ControlMode().sendDtmf(myCalls[0].callid, getEpID(), dtmf);
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                addLog("SendDtmfByCallId failed: " + e);
            }

        }

        public void setMyConferenceCallListener(MyConferenceCallListener myConferenceCallListener)
        {
            this.myConferenceCallListener = myConferenceCallListener;
        }

        public void onConferenceEstablished(string conferenceCallId, List<string> oldCallIds, List<string> participate)
        {
            try
            {
                addLog("onConferenceEstablished(), there are " + participate.Count + "conferenceParticipates ");
                var call = new MyCall("Conference", "Conference", "Conference", "", CallState.StreamsRunning, false);
                call.callid = conferenceCallId;
                call.isInConference = true;
                call.conferenceParticipates = participate;
                myCalls.Clear();
                myCalls.Insert(0, call);
                callViewInitiater.onInitiateCallViewAsync();
                fireOnMycallsUpdated();
                if (myConferenceCallListener != null)
                    myConferenceCallListener.onConferenceEstablished(conferenceCallId, oldCallIds, participate);

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        public void onParticipateDroped(string callId, string alias)
        {
            try
            {
                addLog($"onParticipateDroped, alias is {alias}, callId is {callId}");
                var result = myCalls.Find(delegate (MyCall c)
                {
                    return c.isInConference && c.callid == callId;
                });
                if (result != null && result.conferenceParticipates != null)
                {
                    addLog($"remove {alias} from participate list");
                    result.conferenceParticipates.Remove(alias);
                }
                if (myConferenceCallListener != null)
                    myConferenceCallListener.onParticipateDroped(callId, alias);

            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        public void setIsVMPressed()
        {
            this.isVMPressed = true;
        }

        public void setVM_DTMF(string dtmfs)
        {
            this.vmDTMF = dtmfs;
        }

        private void setCurrentCall(string callId)
        {
            addLog($"setCurrentCall() {callId}");
            foreach (var call in myCalls)
            {
                if (call.callid == callId)
                    call.isCurrentCall = true;
                else
                    call.isCurrentCall = false;
            }

            setCurrentCallOnTop();
            fireOnMycallsUpdated();
        }

        private void setCurrentCallOnTop()
        {
            myCalls.Sort(delegate (MyCall x, MyCall y)
            {
                int a = x.isCurrentCall ? -1 : 1;
                return a;
            });
        }

        private string getEpID()
        {
            return SharedData.Instance.controlModeDeviceID;
        }
    }
}
