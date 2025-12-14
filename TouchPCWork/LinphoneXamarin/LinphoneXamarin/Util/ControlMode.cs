using LinphoneXamarin.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace LinphoneXamarin.Util
{
    public class ControlMode
    {
        public void makeCall(string callingDevice, string calledDirectoryNumber)
        {
            MakeCallObj makeCallObj = new MakeCallObj(callingDevice, calledDirectoryNumber);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getMakeCallRequest(makeCallObj));
        }
        public void muteCall(string deviceId, bool microphoneMuteOn)
        {
            MuteCallObj muteCallObj = new MuteCallObj(deviceId, microphoneMuteOn);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getMuteRequest(muteCallObj));
        }

        public void answerCall(string callId, string deviceId)
        {
            BaseCallObj baseCallObj = new BaseCallObj(callId, deviceId);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getAnswerCallRequest(baseCallObj));
        }

        public void transferCall(string activecallId, string heldCallId, string deviceId)
        {
            BaseCallObj activecall = new BaseCallObj(activecallId, deviceId);
            BaseCallObj heldcall = new BaseCallObj(heldCallId, deviceId);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getTransferCallRequest(activecall, heldcall));
        }

        public void terminateCall(string callId, string deviceId, string reason = null)
        {
            BaseCallObj baseCallObj = new BaseCallObj(callId, deviceId);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getTerminateCallRequest(baseCallObj, reason));
        }

        public void sendDtmf(string callId, string deviceId, string dtmf)
        {
            BaseCallObj baseCallObj = new BaseCallObj(callId, deviceId);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getDtmfRequest(baseCallObj, dtmf));
        }

        public void holdCall(string callId, string deviceId)
        {
            BaseCallObj baseCallObj = new BaseCallObj(callId, deviceId);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getHoldCallRequest(baseCallObj));
        }

        public void retrieveCall(string callId, string deviceId)
        {
            BaseCallObj baseCallObj = new BaseCallObj(callId, deviceId);
            AeonixInfoRepository.Instance.sendSubscribeInfo(getRetrieveCallRequest(baseCallObj));
        }

        private struct MakeCallObj
        {
            public string callingDevice { get; set; }
            public string calledDirectoryNumber { get; set; }

            public MakeCallObj(string callingDevice, string calledDirectoryNumber)
            {
                this.callingDevice = callingDevice;
                this.calledDirectoryNumber = calledDirectoryNumber;

            }
        }

        private struct MuteCallObj
        {
            public string device { get; set; }
            public bool microphoneMuteOn { get; set; }

            public MuteCallObj(string deviceID, bool microphoneMuteOn)
            {
                this.device = deviceID;
                this.microphoneMuteOn = microphoneMuteOn;
            }
        }

        private struct MuteCallRequest
        {
            public MuteCallObj SetMicrophoneMute;

            public MuteCallRequest(MuteCallObj obj)
            {
                SetMicrophoneMute = obj;
            }
        }

        private struct BaseCallObj
        {
            public string callID { get; set; }
            public string deviceID { get; set; }

            public BaseCallObj(string callID, string deviceID)
            {
                this.callID = callID;
                this.deviceID = deviceID;
            }
        }

        private struct MakeCallRequest
        {
            public MakeCallObj MakeCall;

            public MakeCallRequest(MakeCallObj obj)
            {
                MakeCall = obj;
            }
        }

        private struct AnswerCallRequest
        {
            public BaseCallObj callToBeAnswered;

            public AnswerCallRequest(BaseCallObj obj)
            {
                callToBeAnswered = obj;
            }
        }

        private struct AnswerCallRequestWrapper
        {
            public AnswerCallRequest AnswerCall;

            public AnswerCallRequestWrapper(AnswerCallRequest answerCallRequest)
            {
                this.AnswerCall = answerCallRequest;
            }
        }

        private struct TransferCallRequest
        {
            public BaseCallObj activeCall;
            public BaseCallObj heldCall;

            public TransferCallRequest(BaseCallObj activeCall, BaseCallObj heldCall)
            {
                this.activeCall = activeCall;
                this.heldCall = heldCall;
            }
        }

        private struct TransferCallRequestWrapper
        {
            public TransferCallRequest TransferCall;

            public TransferCallRequestWrapper(TransferCallRequest transferCallRequest)
            {
                this.TransferCall = transferCallRequest;
            }
        }

        private struct HoldCallRequest
        {
            public BaseCallObj callToBeHeld;

            public HoldCallRequest(BaseCallObj obj)
            {
                callToBeHeld = obj;
            }
        }
        private struct HoldCallRequestWrapper
        {
            public HoldCallRequest HoldCall;

            public HoldCallRequestWrapper(HoldCallRequest holdCallRequest)
            {
                HoldCall = holdCallRequest;
            }
        }
        private struct RetrieveCallRequest
        {
            public BaseCallObj callToBeRetrieved;

            public RetrieveCallRequest(BaseCallObj obj)
            {
                callToBeRetrieved = obj;
            }
        }
        private struct RetrieveCallRequestWrapper
        {
            public RetrieveCallRequest RetrieveCall;

            public RetrieveCallRequestWrapper(RetrieveCallRequest retrieveCallRequest)
            {
                RetrieveCall = retrieveCallRequest;
            }
        }

        private class TerminateCallRequest
        {
            public BaseCallObj connectionToBeCleared;
            public string reason;

            public TerminateCallRequest(BaseCallObj obj, string reason = null)
            {
                connectionToBeCleared = obj;
                this.reason = reason;
            }
        }

        private struct TerminateCallRequestWrapper
        {
            public TerminateCallRequest ClearConnection;

            public TerminateCallRequestWrapper(TerminateCallRequest terminateCallRequest)
            {
                this.ClearConnection = terminateCallRequest;
            }
        }

        private struct DtmfRequest
        {
            public BaseCallObj connectionToSendDigits;
            public string charactersToSend;

            public DtmfRequest(BaseCallObj obj, string dtmf)
            {
                connectionToSendDigits = obj;
                charactersToSend = dtmf;
            }
        }

        private struct DtmfRequestWrapper
        {
            public DtmfRequest GenerateDigits;

            public DtmfRequestWrapper(DtmfRequest dtmfRequest)
            {
                this.GenerateDigits = dtmfRequest;
            }
        }

        private string getMuteRequest(MuteCallObj muteCallObj)
        {
            MuteCallRequest muteCallRequest = new MuteCallRequest(muteCallObj);
            return objToJson<MuteCallRequest>(muteCallRequest);
        }

        private string getMakeCallRequest(MakeCallObj makeCallObj)
        {
            MakeCallRequest makeCallRequest = new MakeCallRequest(makeCallObj);
            return objToJson<MakeCallRequest>(makeCallRequest);
        }
        private string getAnswerCallRequest(BaseCallObj baseCallObj)
        {
            AnswerCallRequestWrapper answerCallRequestWrapper = new AnswerCallRequestWrapper(new AnswerCallRequest(baseCallObj));
            return objToJson<AnswerCallRequestWrapper>(answerCallRequestWrapper);
        }
        private string getTransferCallRequest(BaseCallObj activeCall, BaseCallObj heldCall)
        {
            TransferCallRequestWrapper transferCallRequestWrapper = new TransferCallRequestWrapper(new TransferCallRequest(activeCall, heldCall));
            return objToJson<TransferCallRequestWrapper>(transferCallRequestWrapper);
        }

        private string getTerminateCallRequest(BaseCallObj baseCallObj, string reason = null)
        {
            TerminateCallRequestWrapper terminateCallRequestWrapper = new TerminateCallRequestWrapper(new TerminateCallRequest(baseCallObj, reason));
            return objToJson<TerminateCallRequestWrapper>(terminateCallRequestWrapper);
        }

        private string getDtmfRequest(BaseCallObj baseCallObj, string dtmf)
        {
            DtmfRequestWrapper dtmfRequestWrapper = new DtmfRequestWrapper(new DtmfRequest(baseCallObj, dtmf));
            return objToJson<DtmfRequestWrapper>(dtmfRequestWrapper);
        }

        private string getHoldCallRequest(BaseCallObj baseCallObj)
        {
            HoldCallRequestWrapper holdCallRequestWrapper = new HoldCallRequestWrapper(new HoldCallRequest(baseCallObj));
            return objToJson<HoldCallRequestWrapper>(holdCallRequestWrapper);
        }
        private string getRetrieveCallRequest(BaseCallObj baseCallObj)
        {
            RetrieveCallRequestWrapper retrieveCallRequestWrapper = new RetrieveCallRequestWrapper(new RetrieveCallRequest(baseCallObj));
            return objToJson<RetrieveCallRequestWrapper>(retrieveCallRequestWrapper);
        }
        private string objToJson<T>(T obj)
        {
            string res = JsonConvert.SerializeObject(obj);
            return res;
        }
    }

}
