using System;
using LinphoneXamarin.Entities;
using System.Collections.Generic;
using Linphone;

using System.Runtime.CompilerServices;
using LinphoneXamarin.Util;
using Xamarin.Forms;

using System.Threading.Tasks;
using System.Threading;
using Xamarin.Essentials;
using Newtonsoft.Json;
using static LinphoneXamarin.Util.LocationHelper;
using Microsoft.AppCenter.Analytics;

namespace LinphoneXamarin.Services
{
    public sealed class CallService : ICallsService
    {

        public List<MyCall> myCalls { set; get; }
        public Call tr87Call;
        private Tr87stateListener tr87StateListener;
        private static CallService instance = null;
        private static readonly object padlock = new object();
        private CallsListener callsListener;
        private CallsListener componentCallsListener1;
        private CallsListener componentCallsListener2;

        private MYAudioListener myAudioListener;
        private MyConferenceCallListener myConferenceCallListener;
        public CallViewInitiater callViewInitiater { set; get; }
        public UIVideoListener uIVideoListener { set; get; }
        public UIVideoListener UWPVideoListener { set; get; }
        private bool isVMPressed;
        private string vmDTMF;

#if __IOS__
        public bool isIOSAnswerWasPressed { set; get; }
#endif
        private Core LinphoneCore;
        private CoreListener Listener;
        private int counter = 0;
        private bool _shouldUpdateIOSCall;
        MyFileSystem fileSystem;


        CallService()
        {
            myCalls = new List<MyCall>();
            LinphoneCore = LinphoneBase.Instance.linphoneCore;
            Listener = LinphoneCore.Listener;
            Listener.OnCallStateChanged = OnCall;

            fileSystem = MyFileSystem.Instance;
            _shouldUpdateIOSCall = false;
        }

        public static CallService Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new CallService();
                    }
                    return instance;
                }
            }
        }

        private void addLog(string message)
        {
            fileSystem.writeDebug(message, "call_service");
            Console.WriteLine("omer400: " + message);
        }

        private void OnCall(Core lc, Call lcall, CallState state, string message)
        {
            counter++;
            addLog("OnCall() counter: " + counter + ", state: " + state + " message: " + message + " address: " + lcall.RemoteAddress.AsStringUriOnly());

            //this is tr87 call
            if (lcall.RemoteAddress.AsStringUriOnly().Contains("sip:1234"))
                handletr87Call(lc, lcall, state, message);
            else
                handleRegularCallChanged(lc, lcall, state, message);
        }

        private void handletr87Call(Core lc, Call lcall, CallState state, string message)
        {
            if (tr87Call == null && (state == CallState.PausedByRemote || state == CallState.StreamsRunning))
            {
                tr87Call = lcall;
                this.firetr87Established();
            }
            if (state == CallState.Released)
            {

                tr87Call = null;
                this.firetr87Released();
            }
        }

        private void handleRegularCallChanged(Core lc, Call lcall, CallState state, string message)
        {
            if (SharedData.Instance.isControlMode)
            {
                if (state == CallState.IncomingReceived && LinphoneCore.CallsNb > 1)
                {
                    LinphoneCore.StopRinging();
                    addLog("stop Ringing1");
                }
                if (state == CallState.End || state == CallState.Released)
                {
                    LinphoneCore.StopRinging();
                    addLog("stop Ringing2");
                }
            }
            else
            {


                this.updateMycalls(lcall, state);

                if (state == CallState.IncomingReceived)
                {
                    Analytics.TrackEvent("incoming call", null);
                    if (this.isSilence(lcall))
                        LinphoneCore.StopRinging();

                    if (lcall.AskedToAutoanswer())
                    {
                        new Task(() =>
                        {
                            try
                            {
                                var s = lcall.GetToHeader("Call-Info").Split("=");
                                var sec = Int32.Parse(s[s.Length - 1]);
                                sec = sec < 1 ? 1 : sec;

                                addLog($"should auto answer after {sec} sec!");

                                Thread.Sleep(sec * 1000);

                                if (lcall.State == CallState.IncomingReceived)
                                {
                                    addLog("do auto answer!");

                                    answerCall(false);
                                }
                                else
                                    addLog("cancel auto answer!");
                            }
                            catch (Exception e)
                            {
                                addLog(e.ToString());
                            }
                        }).Start();
                    }

                }

                if (state == CallState.Error)
                    AlertHelper.Instance.removeUWPToastNotification();

                if (state == CallState.End)
                {
                    LinphoneCore.StopRinging();
                    AlertHelper.Instance.removeUWPToastNotification();

                }


                if (state == CallState.Released)
                {
                    if (callsListener != null)
                        callsListener.onCallReleased();

                }


                if (state == CallState.Connected)
                {
                    addLog($"PlaybackDevice is {LinphoneCore.PlaybackDevice}");
                    addLog($"RingerDevice is {LinphoneCore.RingerDevice}");
                    addLog($"CaptureDevice is {LinphoneCore.CaptureDevice}");
                }

                if (state == CallState.StreamsRunning)
                {
                    AlertHelper.Instance.removeUWPToastNotification();

                    addLog("lcall.RemoteParams.VideoEnabled: " + lcall.RemoteParams.VideoEnabled + " lcall.Params.VideoEnabled: " + lcall.Params.VideoEnabled);
                    videoHandler(lcall, lcall.RemoteParams.VideoEnabled && lcall.Params.VideoEnabled);
                }

                if (state == CallState.UpdatedByRemote)
                {
                    //lcall.Params.VideoEnabled = !lcall.Params.VideoEnabled;
                    addLog("UpdatedByRemote: params: " + lcall.Params.VideoEnabled + " reomte params: " + lcall.RemoteParams.VideoEnabled);

                    for (int i = 0; i < myCalls.Count; i++)
                    {
                        if (myCalls[i].remoteAddress.Equals(lcall.RemoteAddress.AsStringUriOnly()) && lcall.RemoteParams.VideoEnabled)
                        {
                            if (myCalls[i].isPendingVideo || lcall.Params.VideoEnabled)
                            {
                                addLog("accept video");
                                lcall.Params.VideoEnabled = true;
                                lcall.AcceptUpdate(lcall.Params);
                            }
                            else
                            {
                                addLog("deffer video");
                                lcall.DeferUpdate();
                                ((App)App.Current).displayRemoteVideoRequest();
                            }
                            break;
                        }
                    }
                }

                this.fireOnMycallsUpdated();
            }
        }

        public void setTr87Listener(Tr87stateListener tr87StateListener)
        {
            this.tr87StateListener = tr87StateListener;
        }

        private void firetr87Established()
        {
            if (this.tr87StateListener != null)
            {
                this.tr87StateListener.onTr87Invited();
            }
        }

        private void firetr87Released()
        {
            if (this.tr87StateListener != null)
            {
                addLog("firetr87Released");
                this.tr87StateListener.onTr87Ended();
            }
        }

        public void inviteTr87Call()
        {
            addLog("inviteTr87Call()");
            LoginInfo l = MyFileSystem.Instance.loadLoginCardential(CardentialState.TR87);
            var addr = LinphoneCore.InterpretUrl("1234@" + l.sipAdresses[l.favoriteSipAdressIndex].ip + ":" + l.sipAdresses[l.favoriteSipAdressIndex].port);
            CallParams cp = LinphoneCore.CreateCallParams(null);
            cp.AddCustomHeader("Content-Disposition", "signal;handling=required");
            cp.AddCustomHeader("TR87-Mode", "true");
            //cp.AddCustomHeader("User-Agent", "Tadiran ATouch PC/1.0.201 (belle-sip/1.6.3)");
            cp.AddCustomHeader("User-Agent", SharedData.Instance.USER_AGENT);
            LinphoneCore.InviteAddressWithParams(addr, cp);
        }

        public bool isCallsNb()
        {
            return LinphoneCore.CallsNb > 0;
        }

        private void fireOnMycallsUpdated()
        {
            if (this.callsListener != null)
            {
                this.callsListener.onListUpdated(myCalls);
            }
            if (componentCallsListener1 != null)
                componentCallsListener1.onListUpdated(myCalls);
            if (componentCallsListener2 != null)
                componentCallsListener2.onListUpdated(myCalls);

        }


        private void callViewInitiaterHandler()
        {

            MainThread.BeginInvokeOnMainThread(() =>
            {
                addLog("callViewInitiaterHandler: " + callViewInitiater);
                if (LinphoneCore.CallsNb > 0)
                {
#if WINDOWS_UWP
                    AlertHelper.Instance.updateInACallBadge(true);
#endif
                    if (callViewInitiater != null)
                        callViewInitiater.onInitiateCallViewAsync();
                }
                else
                {
                    if (callViewInitiater != null)
                        callViewInitiater.onDestroyCallView();
                    else
                    {
#if ANDROID
                        addLog("do destroy since incoming call session ended!");
                        Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity.FinishAndRemoveTask();
#endif
#if WINDOWS_UWP
                        ((App)App.Current).goToRootPage();
#endif
                    }
#if WINDOWS_UWP
                    LinphoneCore.VideoDisplayEnabled = true;
                    LinphoneCore.VideoCaptureEnabled = true;
                    AlertHelper.Instance.updateInACallBadge(false);
                    if (this.UWPVideoListener != null)
                        this.UWPVideoListener.onVideoStatusChangedAsync(false);
#endif
                }
            });
        }

        private void doSetRegularCallAsCurrent()
        {
            addLog("doSetRegularCallAsCurrent()");
            Call call = LinphoneCore.CurrentCall;
            if (call != null)
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i].remoteAddress.Equals(call.RemoteAddress.AsStringUriOnly()))
                    {

                        if (!myCalls[i].isCurrentCall)
                        {
                            myCalls[i].isCurrentCall = true;
                            for (int k = i + 1; k < myCalls.Count; k++)
                            {
                                myCalls[k].isCurrentCall = false;
                            }
                            onCurrentCallChanged();

                        }
                        return;
                    }
                    else
                    {
                        addLog("doSetRegularCallAsCurrent3");
                        myCalls[i].isCurrentCall = false;
                    }
                }
            }
            else
            {
                if (myCalls.Count == 0)
                {
                    onCurrentCallChanged();
                }
                else
                {
                    if (!myCalls[0].isCurrentCall)
                    {
                        foreach (var t in myCalls)
                        {
                            t.isCurrentCall = false;
                        }
                        myCalls[0].isCurrentCall = true;
                        onCurrentCallChanged();
                    }

                }

            }
        }

        private void setCurrentCall(CallState state)
        {
            addLog("setCurrentCall()");
            var incomingCallIndex = myCalls.FindIndex(c => c.state == CallState.IncomingReceived);
            var isIncomingCallExists = incomingCallIndex > -1;
            if (isIncomingCallExists)
            {
                addLog("IncomingCallExists");
                foreach (var t in myCalls)
                {
                    t.isCurrentCall = false;
                    if (t.state == CallState.IncomingReceived)
                        t.isCurrentCall = true;
                }
                onCurrentCallChanged();
            }
            else
                doSetRegularCallAsCurrent();
        }

        private void setCurrentCallOnTop()
        {
            addLog("setCurrentCallOnTop");
            var i = myCalls.FindIndex(c => c.isCurrentCall);
            if (i > 0)
            {
                var item = myCalls[i];
                myCalls.RemoveAt(i);
                myCalls.Insert(0, item);
            }

        }

        private void onCurrentCallChanged()
        {
            addLog("onCurrentCallChanged()");
            setCurrentCallOnTop();
            muteHandler();
            callsListener?.onCurrentCallChanged(myCalls);
            callViewInitiaterHandler();
        }

        private void muteHandler()
        {

            try
            {
                if (myCalls.Count > 0 && myCalls[0] != null)
                {
                    LinphoneCore.MicEnabled = myCalls[0].isMute ? false : true;
                    addLog($"muteHandler(), is mute: {myCalls[0].isMute}");
                    if (myAudioListener != null)
                    {
                        myAudioListener.onMuteChanged(myCalls[0].isMute);
                    }
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        private void updateMycalls(Call call, CallState state)
        {
            int relevantIndex = -1;
            int progressCallCounter = 0;

            for (int i = 0; i < myCalls.Count; i++)
            {
                addLog($"remote address: {myCalls[i].remoteAddress}____ {call.RemoteAddress.AsStringUriOnly()} , is current call: ${myCalls[i].isCurrentCall}");
                if (myCalls[i].remoteAddress.Equals(call.RemoteAddress.AsStringUriOnly()))
                    relevantIndex = i;
                if (myCalls[i].state == CallState.IncomingReceived ||
                    myCalls[i].state == CallState.OutgoingInit ||
                    myCalls[i].state == CallState.OutgoingProgress ||
                    myCalls[i].state == CallState.OutgoingRinging)
                    progressCallCounter++;
            }

            if (relevantIndex > -1)
            {
                if (state == CallState.End || state == CallState.Released || state == CallState.Error)
                {
#if __IOS__
                    ProviderDelegate.Instance.reportEndCall(myCalls[relevantIndex].uuid);
#endif
                    myCalls.RemoveAt(relevantIndex);
                }
                else
                {
                    myCalls[relevantIndex].state = state;

                    if (state == CallState.StreamsRunning)
                    {
                        //myCalls[relevantIndex].isHeld = false;
                        if (myCalls[relevantIndex].connectedTime == -1)
                            myCalls[relevantIndex].connectedTime = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
                    }
                }
            }
            else
            {
                if (state != CallState.End && state != CallState.Released)
                {
                    var isPendingVideo = call.RemoteParams != null && call.RemoteParams.VideoEnabled;
                    char[] a = { '@', ':' };
                    var aliasPart = call.RemoteAddress.AsStringUriOnly().Split(a);
                    var alias = aliasPart[1];
                    var userName = "";
                    var displayName = "";
                    var c = ContactService.Instance.getContactByAlias(alias);
                    if (c != null)
                    {
                        userName = c.userName;
                        displayName = c.displayName;
                    }
                    else
                    {
                        string[] namesPart = { "", "" };
                        if (call.RemoteAddress.DisplayName != null)
                            namesPart = call.RemoteAddress.DisplayName.Split('/');

                        if (namesPart.Length > 1)
                        {
                            userName = namesPart[0];
                            displayName = namesPart[1];
                        }
                        else
                        {
                            userName = alias;
                            displayName = namesPart[0];
                        }

                    }
                    MyCall newCall = new MyCall(userName, displayName, alias, call.RemoteAddress.AsStringUriOnly(), state, isPendingVideo);
                    newCall.isRemotePendingVideo = isPendingVideo;
                    if (progressCallCounter > 0 && call.State == CallState.IncomingReceived)
                        newCall.isPendingIncoming = true;

                    myCalls.Insert(0, newCall);
                }
            }
            setCurrentCall(state);

        }

        public async Task callAsync(string address, string userName, bool isVideo, string displayName = "", bool isEmergencyCall = false)
        {
            var sd = SharedData.Instance;
            Analytics.TrackEvent(" make a call clicked", new Dictionary<string, string> { { "isVideo", isVideo.ToString() }, { "isControlMode", sd.isControlMode.ToString() } });
            if (sd.isControlMode)
                new ControlMode().makeCall(sd.controlModeDeviceID, address);
            else
            {
                if (displayName == null)
                    displayName = "";

                addLog($"call to: {address}, user name is {userName}, displayName is {displayName}");

                if (address == null || address.Length == 0)
                    return;

                if (callViewInitiater != null)
                {
                    callViewInitiater.onInitiateCallViewAsync();
                }
                var addr = LinphoneCore.InterpretUrl(address);
                if (addr == null)
                {
                    return;
                }
                if (!displayName.Trim().Equals(""))
                {
                    try
                    {
                        displayName = System.Net.WebUtility.UrlEncode(displayName);
                        addLog($"encoded display Name is :{displayName}");
                    }
                    catch (Exception e)
                    {
                        addLog(e.ToString());
                    }
                }
                addr.DisplayName = userName + "/" + displayName;
                string remoteAddress = "";
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i].alias.Equals(address))
                    {
                        if (remoteAddress.Equals(myCalls[i].remoteAddress))
                            return;
                    }
                }
                CallParams cp = LinphoneCore.CreateCallParams(null);
                if (isEmergencyCall || IsEmergencyCall(address))
                {
                    addLog("this is an emergency call!");

                    var location = await getCurrentEmergencyLocationAsync();
                    addLocationHeaders(cp, location);
                }
                cp.VideoEnabled = isVideo;
                LinphoneCore.VideoDisplayEnabled = isVideo;
                LinphoneCore.VideoCaptureEnabled = isVideo;
                LinphoneCore.InviteAddressWithParams(addr, cp);

            }
        }

        public MyCall getMyCallByCallId(string callId)
        {
            var result = myCalls.Find(delegate (MyCall c)
            {
                return c.callid.Equals(callId);
            });

            return result;
        }

        public void answerCallByCallId(string callId)
        {
            for (int i = 0; i < myCalls.Count; i++)
            {
                if (myCalls[i] != null && myCalls[i].callid.Equals(callId))
                {
                    Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                    if (call != null)
                    {
                        addLog("answerCallByCallId " + myCalls[i].callid);
                        CallParams CallParams = LinphoneCore.CreateCallParams(call);
                        call.AcceptWithParams(CallParams);
                    }
                    return;
                }
            }
        }

        public void answerCall(bool isVideo)
        {
            addLog("answerCall(), is video: " + isVideo);
            try
            {
                if (myCalls.Count > 0 && myCalls[0] != null && myCalls[0].state == CallState.IncomingReceived)
                {
                    addLog($"remoteAddress: {myCalls[0].remoteAddress}");
                    Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[0].remoteAddress);
                    if (call == null)
                    {
                        addLog($"cant find call, use current call");
                        call = LinphoneCore.CurrentCall;
                        addLog($"displayName: {call.RemoteAddress.DisplayName}");
                        call.RemoteAddress.DisplayName = call.RemoteAddress.DisplayName = "";
                    }
                    LinphoneCore.VideoDisplayEnabled = isVideo;
                    LinphoneCore.VideoCaptureEnabled = isVideo;
                    if (isVideo)
                    {
                        CallParams CallParams = LinphoneCore.CreateCallParams(call);
                        addLog($"params: {JsonConvert.SerializeObject(CallParams)}");
                        CallParams.VideoEnabled = isVideo;
                        call.AcceptWithParams(CallParams);
                    }
                    else
                        call.Accept();


                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

#if __IOS__
        public void answerCallByUUid(Foundation.NSUuid uuid, bool isVideo)
        {
       for (int i = 0; i < myCalls.Count; i++)
            {
                if (myCalls[i] != null) 
                {
                    if(myCalls[i].uuid==null)
                        myCalls[i].uuid = uuid;

                    
                    if (myCalls[i].uuid.Equals(uuid))
                    {
                        Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                        if (call != null)
                        {
                            Console.WriteLine("omer928:answerCallByUUid() uuid: " + myCalls[i].uuid);
                            CallParams CallParams = LinphoneCore.CreateCallParams(call);
                            CallParams.VideoEnabled = isVideo;
                            LinphoneCore.AcceptCallWithParams(call, CallParams);
                        }
                        return;
                    }
                }
                   
            }
            isIOSAnswerWasPressed = true;
       addLog("answer Was Pressed before registration");
        }
#endif

        public void CreateConference()
        {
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
            addLog("terminateCallByCallId()");
            try
            {
                var desiredCall = myCalls.Find(c => c.callid.Equals(callId));
                if (desiredCall != null)
                {
                    Call call = LinphoneCore.GetCallByRemoteAddress(desiredCall.remoteAddress);
                    if (call != null)
                    {
                        addLog($"do terminate {desiredCall.alias}");
                        LinphoneCore.StopRinging();
                        call.Terminate();
                    }
                }
            }
            catch (Exception e)
            {
                addLog("err: " + e);
            }
        }

        public void setCallAddressUserName(string userName)
        {
            addLog("setCallAddressUserName()");
            try
            {
                if (myCalls.Count > 0)
                {
                    Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[0].remoteAddress);
                    if (call != null)
                    {
                        call.RemoteAddress.Username = userName;
                        myCalls[0].remoteAddress = call.RemoteAddress.AsStringUriOnly();
                        addLog($"new CallAddress is {myCalls[0].remoteAddress}");
                    }
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        public void terminateCall()
        {
            addLog("terminateCall()");
            try
            {
                if (myCalls.Count > 0)
                {
                    Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[0].remoteAddress);
                    if (call != null)
                    {
                        addLog($"do terminate Call(), call state: {myCalls[0].state}");
                        if (myCalls[0].state == CallState.IncomingReceived)
                            call.Decline(Reason.Busy);
                        else
                            call.Terminate();
                    }
                    else
                    {
                        addLog("call is null");
                        callViewInitiaterHandler();
                    }
                }
                else
                {
                    addLog("no call in stack");
                    callViewInitiaterHandler();
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

#if __IOS__
        public void terminateCallByUUid(Foundation.NSUuid uuid)
        {
                addLog("terminateCallByUUid(), uuid is: " + uuid);
        try{
                for (int i = 0 ; i < myCalls.Count;i++){
                    if(myCalls[i]!= null)
                      {
                        if (myCalls[i].uuid == null || myCalls[i].uuid.Equals(uuid))
                        {
                            Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                            if (call != null)
                            {
                                addLog("doterminateCallByUUid() uuid: " + myCalls[i].uuid);
                                LinphoneCore.TerminateCall(call);
                            }
                            return;
                        }
                    }
                }
               

            }
          catch(Exception e){
                addLog("err: " + e);
          }
           }
#endif


#if __IOS__
        public void toggleHoldByUUid(Foundation.NSUuid uuid)
        {
            try
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i] != null && myCalls[i].uuid.Equals(uuid))
                    {
                        Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                        if (call != null)
                        {
                            if (call.State == CallState.Paused)
                            {
                                call.Resume();
                            }
                            else if (call.State == CallState.StreamsRunning || call.State == CallState.PausedByRemote)
                            {
                                call.Pause();
                            }
                        }
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                addLog("resume failed:" + e);
            }
        }
#endif


#if __IOS__
        public void toggleMuteByUUid(Foundation.NSUuid uuid)
        {
            try
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i] != null && myCalls[i].uuid.Equals(uuid))
                    {
                        Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                        if (call != null)
                        {
                            if (call.Params.AudioDirection == MediaDirection.RecvOnly)
                                call.Params.AudioDirection = MediaDirection.SendRecv;
                            else
                                call.Params.AudioDirection = MediaDirection.RecvOnly;

                            call.Update(call.Params);
                        }
                        return;
                    }
                }
            }  catch (Exception e)
            {
                addLog("failed:" + e);
            }

        }
#endif

        //public void pauseAllCallsButCurrent()
        //{
        //    addLog("omer40: ", "pauseAllCallsButCurrent()");
        //    foreach (var c in myCalls)
        //    {
        //        if (!c.isCurrentCall)
        //        {
        //            Call call = LinphoneCore.GetCallByRemoteAddress(c.remoteAddress);
        //            if (call != null && (call.State != CallState.Paused && call.State != CallState.Pausing))
        //            {
        //                addLog("omer40: ", "pausing " + c.alias);
        //                LinphoneCore.PauseCall(call);
        //            }

        //        }
        //    }

        //}

        public void HoldByCallId(string callId)
        {
            try
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i] != null && myCalls[i].callid.Equals(callId))
                    {
                        Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                        if (call != null)
                            call.Pause();

                        return;
                    }
                }
            }
            catch (Exception e)
            {
                addLog("HoldByCallId failed: " + e);
            }
        }

        public void RetrieveByCallId(string callId)
        {
            try
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i] != null && myCalls[i].callid.Equals(callId))
                    {
                        Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[i].remoteAddress);
                        if (call != null)
                            call.Resume();

                        return;
                    }
                }
            }
            catch (Exception e)
            {
                addLog("HoldByCallId failed: " + e);
            }
        }


        public void toggleHold()
        {

            if (myCalls != null && myCalls.Count > 0 && myCalls[0] != null)
            {
                try
                {
                    addLog("toggleHold()");
                    Call call = LinphoneCore.GetCallByRemoteAddress(myCalls[0].remoteAddress);
                    if (call != null)
                    {

                        if (call.State == CallState.Paused)
                        {
                            call.Resume();
                        }
                        else if (call.State == CallState.StreamsRunning || call.State == CallState.PausedByRemote)
                        {
                            call.Params.AudioDirection = MediaDirection.SendRecv;
                            call.Pause();
                        }
                    }
                }
                catch (Exception e)
                {
                    addLog("resume failed:" + e);
                }
            }
        }

        public void SendDtmf(string dtmf)
        {
            addLog("SendDtmf() dtmf:" + dtmf);
            if (myCalls != null && myCalls.Count > 0 && myCalls[0] != null)
                doSendDTMF(myCalls[0], dtmf);
        }


        public void SendDtmfByCallId(string dtmf, string callId)
        {
            addLog("SendDtmfByCallId() dtmf:" + dtmf);
            try
            {
                for (int i = 0; i < myCalls.Count; i++)
                {
                    if (myCalls[i].callid.Equals(callId))
                    {
                        doSendDTMF(myCalls[i], dtmf);
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                addLog("SendDtmfByCallId failed: " + e);
            }
        }

        private void doSendDTMF(MyCall call, string dtmf)
        {
            //MyFileSystem myFileSystem = MyFileSystem.Instance;
            //string userName = myFileSystem.loadLoginCardential(CardentialState.Aeonix).userName;
            //string endPoint = myFileSystem.loadEP();
            //string deviceObject = "N</" + endPoint + ">" + userName;
            //new ControlMode().sendDtmf(call.callid, deviceObject, dtmf);
            Call lcall = LinphoneCore.GetCallByRemoteAddress(call.remoteAddress);
            sbyte charDtmf = (sbyte)dtmf.ToCharArray()[0];
            LinphoneCore.PlayDtmf(charDtmf, 1000);
            lcall.SendDtmf(charDtmf);
        }

       

      

        public void switchCurrentCall()
        {
            addLog("switchCurrentCall()");
            try
            {
                var desiredCall = myCalls.Find(c => !c.isCurrentCall);
                if (desiredCall != null)
                {
                    Call call = LinphoneCore.GetCallByRemoteAddress(desiredCall.remoteAddress);
                    if (call != null)
                        call.Resume();
                }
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
                var desiredCall = myCalls.Find(c => c.callid == callid);
                if (desiredCall != null && !desiredCall.isCurrentCall)
                {
                    Call call = LinphoneCore.GetCallByRemoteAddress(desiredCall.remoteAddress);
                    if (call != null)
                        call.Resume();
                }
            }
            catch (Exception e)
            {
                addLog("switch failed: " + e);
            }
        }

        public void transfer(MyCall desiredCall)
        {
            try
            {
                addLog("transfer()");
                Call call = LinphoneCore.GetCallByRemoteAddress(desiredCall.remoteAddress);
                if (call != null)
                {
                    addLog($"transfer call {LinphoneCore.CurrentCall.RemoteAddress.AsStringUriOnly()} to {call.RemoteAddress.AsStringUriOnly()}");
                    if (LinphoneCore.CurrentCall.State == CallState.StreamsRunning)
                        LinphoneCore.CurrentCall.TransferToAnother(call);
                    else
                        call.TransferToAnother(LinphoneCore.CurrentCall);
                }
            }
            catch (Exception e)
            {
                addLog("transfer failed: " + e);
            }

        }

        public void videoHandler(Call call, bool isvideo)
        {
            addLog("videoHandler() isvideo:" + isvideo);
#if ANDROID
            var x = Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity as VideoListener;
            if (isvideo)
            {
                x.setVideo(call);
            }
            else
            {
                x.removeVideo();
            }
#endif
            var result = myCalls.Find(delegate (MyCall c)
            {
                return c.remoteAddress.Equals(call.RemoteAddress.AsStringUriOnly());
            });
            if (result != null)
            {
                result.isVideo = isvideo;
                if (isvideo)
                    result.isPendingVideo = false;

                if (this.uIVideoListener != null)
                    this.uIVideoListener.onVideoStatusChangedAsync(isvideo);
                if (this.UWPVideoListener != null)
                    this.UWPVideoListener.onVideoStatusChangedAsync(isvideo);
            }
        }

        public void OnVideoClicked(bool enableVideo)
        {
            Call call = LinphoneCore.CurrentCall;
            if (call != null)
            {
                addLog($"OnVideoClicked() call state is {call.State}, should enableVideo {enableVideo}");
                call.Params.VideoEnabled = enableVideo;
                LinphoneCore.VideoDisplayEnabled = call.Params.VideoEnabled;
                LinphoneCore.VideoCaptureEnabled = call.Params.VideoEnabled;
                if (call.State == CallState.StreamsRunning)
                {
                    addLog("update");
                    call.Update(call.Params);
                }

                else if (call.State == CallState.UpdatedByRemote)
                {
                    addLog("accept update");
                    call.AcceptUpdate(call.Params);
                }
            }

        }

        public void onDelivered(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, string originalCalledIdentifier, bool isRestricted)
        {
            onCallIdUpdated(callId, calledDeviceIdentifier, alertedDeviceIdentifier, originalCalledIdentifier, isRestricted);
            callsListener.onDelivered(myCalls);
            if (myCalls[0].state == CallState.IncomingReceived)
            {
                var numberOfIncomingCalls = 0;
                foreach (MyCall c in myCalls)
                {
                    if (c.state.Equals(CallState.IncomingReceived))
                        numberOfIncomingCalls++;
                }
                AlertHelper.Instance.ShowToast($"{(string)Xamarin.Forms.Application.Current.Resources["incoming_call_from"]} {myCalls[0].name} {myCalls[0].alias}", true, numberOfIncomingCalls);
            }
        }

        public void onEstablished(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, bool isRestricted)
        {
            onCallIdUpdated(callId, calledDeviceIdentifier, alertedDeviceIdentifier, null, isRestricted);
            callsListener.onEstablished(myCalls);
        }

        public void onCleared(string callId,string dropedDeviceIdentifier)
        {
            //TODO
        }

        private void onCallIdUpdated(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, string originalCalledIdentifier, bool isRestricted)
        {
            var myContact = ContactService.Instance.myContact;

            if (myCalls != null && myCalls.Count > 0)
            {
                var desiredCall = myCalls.Find(c => c.callid == null || c.callid == "" || c.callid == callId);
                if (desiredCall != null)
                {
                    desiredCall.callid = callId;
                    desiredCall.isHeld = false;
                    var deviceID = calledDeviceIdentifier;
                    if (extractUserNameFromDeviceID(calledDeviceIdentifier).Equals(myContact.userName))
                        deviceID = alertedDeviceIdentifier;

                    if (isRestricted)
                        addLog("onCallIdUpdated, not updating caller params because caller is restricted");
                    else
                        updateMyCallParamsFromDeviceId(desiredCall, deviceID, originalCalledIdentifier);

                    addLog($"onCallIdUpdated, callId: {callId}, name: {desiredCall.name}");
                }
            }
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

        private void updateMyCallParamsFromDeviceId(MyCall call, string deviceId, string originalCalledIdentifier)
        {
            addLog($"updateCallFromDeviceId(), deviceID: {deviceId}, originalCalledIdentifier: {originalCalledIdentifier}");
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
                        call.name += $" calls to {names[1]}";
                        call.alias = "";
                    }
                }
            }
            catch (Exception e)
            {
                addLog($"updateCallFromDeviceId failed: {e.ToString()}");
            }
        }

        public void onTransferEvent(myTransfer myTransfer)
        {
            addLog("onTransferEvent()");
            var myContact = ContactService.Instance.myContact;
            var endPoint = myTransfer.endpoint1;
            if (extractUserNameFromDeviceID(myTransfer.endpoint1.deviceID).Equals(myContact.userName))
                endPoint = myTransfer.endpoint2;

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
            if (endPoint.restricted == null)
                updateMyCallParamsFromDeviceId(relevantCall, endPoint.deviceID, null);
            else
            {
                var anonymous = (string)Application.Current.Resources["anonymous"];
                relevantCall.name = anonymous;
                relevantCall.alias = anonymous;
                addLog("onTransferEvent, not updating caller params because caller is restricted");
            }

            addLog($"onTransferEvent, new callId: {relevantCall.callid}, name: {relevantCall.name}");
            fireOnMycallsUpdated();
            if (this.callsListener != null)
                this.callsListener.onTransfered(myCalls);

        }

        public void onHoldByRemote(string callId)
        {
            addLog("onHoldByRemote()");
            MyCall call = getMyCallByCallId(callId);
            if (call != null)
            {
                call.isHeld = true;
                fireOnMycallsUpdated();
            }
        }

        public void onHold(string callId)
        {
            addLog("onHold()");
        }

        public string getStatus()
        {
            addLog("getStatus");
            var call = LinphoneCore.CurrentCall;
            if (call != null)
            {
                addLog($"call status is(1): {call.State}");
                if (call.State == CallState.StreamsRunning)
                    return "CONNECTED";
                if (call.State == CallState.OutgoingRinging || call.State == CallState.OutgoingProgress || call.State == CallState.OutgoingInit || call.State == CallState.OutgoingEarlyMedia)
                    return "RING";
                if (call.State == CallState.Paused || call.State == CallState.Pausing || call.State == CallState.PausedByRemote)
                    return "HOLD";

                return "NO_CALL";
            }
            else
            {
                if (myCalls.Count > 0 && myCalls[0] != null)
                {
                    addLog($"call status is(2): {myCalls[0].state}");
                    return "HOLD";
                }
                else
                {
                    addLog($"call status is(3): null");
                    return "NO_CALL";
                }
            }
        }

        public void onMuteToggle()
        {
            if (myCalls != null && myCalls.Count > 0 && myCalls[0] != null)
            {
                LinphoneCore.MicEnabled = !LinphoneCore.MicEnabled;
                myCalls[0].isMute = !LinphoneCore.MicEnabled;
                addLog($"onMuteToggle(), is mute: {myCalls[0].isMute}");
                if (myAudioListener != null)
                {
                    myAudioListener.onMuteChanged(myCalls[0].isMute);
                }
            }
        }

        public void onRetrieve(string callId)
        {
            addLog("onRetrieve()");

        }

        public void onRetrieveByRemote(string callId)
        {
            addLog("onRetrieveByRemote()");
            MyCall call = getMyCallByCallId(callId);
            if (call != null)
            {
                call.isHeld = false;
                fireOnMycallsUpdated();
            }
        }

        public void onConferenceEstablished(string conferenceCallId, List<string> oldCallIds, List<string> participate)
        {
            try
            {
                addLog("onConferenceEstablished(), there are " + participate.Count + "conferenceParticipates ");
                var call = myCalls[0];
                call.isInConference = true;
                call.callid = conferenceCallId;
                call.conferenceParticipates = participate;
                setCallAddressUserName($"conference_{conferenceCallId}");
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

        public void setMYAudioListener(MYAudioListener mYAudioListener)
        {
            this.myAudioListener = mYAudioListener;
        }

        public void removeComponentCallsListener()
        {
            componentCallsListener1 = null;
            componentCallsListener2 = null;
        }

        public void setMyConferenceCallListener(MyConferenceCallListener myConferenceCallListener)
        {
            this.myConferenceCallListener = myConferenceCallListener;
        }

        public List<MyCall> getMyCalls()
        {
            return myCalls;
        }

        public void onMute(bool isMute)
        {

        }

        public void setIsVMPressed()
        {
            this.isVMPressed = true;
        }

        public void setVM_DTMF(string dtmfs)
        {
            this.vmDTMF = dtmfs;
        }

        private bool isSilence(Call lcall)
        {
            try
            {
                return lcall.GetToHeader("Alert-Info").IndexOf("info=Silent") > -1;
            }
            catch (Exception e)
            {
                return false;
            }
        }
    }
}