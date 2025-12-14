using System;
using Linphone;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Xamarin.Forms;
using static LinphoneXamarin.Util.MySendRequestHelper;
using System.Threading.Tasks;

namespace LinphoneXamarin.Entities
{
    public interface LinphoneRegistrationListener
    {
        void onLoginStatusChanged(RegistrationState state, string message, ProxyConfig config);
    }

    public interface MyRegistrationListener
    {
        void onMyRegistrationStateChanged(MyRegistrationState state);
    }

    public interface MyInfoProcessListener
    {
        void onMyInfoStateChanged(MyInfoProcessState state);
    }

    public interface Tr87stateListener
    {
        void onTr87Invited();
        void onTr87Ended();
        void onTr87ConnectionInfoResponse(InfoMessage infoMessage);
    }

    public interface LoginRegistrationListener
    {
        void onLoginFailed(LoginError loginError);
        void onLoginSuccsses();
        void onLoginLevelUp(int precent, MyRegistrationState registrationState);
        void onAutoLoginRequest();

    }

    public interface CallsListener
    {
        void onListUpdated(List<MyCall> list);
        void onTransfered(List<MyCall> list);
        void onEstablished(List<MyCall> list);
        void onDelivered(List<MyCall> list);
        void onCurrentCallChanged(List<MyCall> list);
        void onCallReleased();
    }
    public interface ICallsService : ICallEventListener
    {
        void setMYAudioListener(MYAudioListener mYAudioListener);
        void setCallsListener(CallsListener callListener);
        void setMainComponentCallsListener(CallsListener callListener);
        void setSecondaryComponentCallsListener(CallsListener callListener);
        void setCallViewInitiater(CallViewInitiater callViewInitiater);
        void removeComponentCallsListener();
        void setMyConferenceCallListener(MyConferenceCallListener myConferenceCallListener);
        void setCallAddressUserName(string userName);
        List<MyCall> getMyCalls();
        void answerCallByCallId(string callId);
        void answerCall(bool isVideo);
        void CreateConference();
        void terminateCallByCallID(string callId);
        void terminateCall();
        void HoldByCallId(string callId);
        void RetrieveByCallId(string callId);
        void toggleHold();
        void onMuteToggle();
        void transfer(MyCall desiredCall);
        void switchCurrentCall();
        void switchCurrentCallByCallid(string callid);
        void SendDtmf(string dtmf);
        void SendDtmfByCallId(string dtmf, string callId);
        string getStatus();
        void setIsVMPressed();
        void setVM_DTMF(string dtmfs);
    }

    public interface FavListener
    {
        void onFavListChanged();
        void onPresenceListChanged();
    }

    public interface CalllogListener
    {
        void onCallLogListChanged(List<MyCallLog> cl);
        void onCallLogRequestError(InfoErr err);
    }

    public interface GroupListener
    {
        void onGroupListChanged();
    }

    public interface MyContactListener
    {
        void onMyInfoChanged(bool includeImage);
    }


    public interface CallViewInitiater
    {
        Task onInitiateCallViewAsync();
        void onDestroyCallView();
    }

    public interface MyInfoListener
    {
        void onTr87subscribed();
        void onTr87terminated();
        void onInfoResponse(InfoMessage infoMessage);
        void onInfoSubscribeResponse(string infoMessage);
        void onInfoSubscribeEvent(string infoMessage);
        void onInfoSubscribeMessage(string infoMessage);
        void onFavPresenceSubscribeEvent(string infoMessage);
        void onInfoFeatureButtonEvent(string infoMessage);
        void onESFCommandEvent(string infoMessage);
        void onStartCollaborationErr(string infoMessage);
        void onOffercollaborationRequest(string infoMessage);
        void onOffercollaborationStatus(string infoMessage);
        void onCollaborationCancledResponse(string infoMessage);
        void onMYContactPresenceChanged(string infoMessage);
        void onVoiceMailMessageArrived(string infoMessage);
    }


    public interface MySearchListener
    {
        void onSearchResponse(List<Contact> contacts);
        void onSearchResponse(Contact contact);
    }

    public interface MyImageListener
    {
        void onImageResponse(long imageSignature, string imageContent);
    }

    public interface MyInfoProccessListener
    {
        void onInfoProccessFinished();
    }


    public interface MyConferenceCallListener
    {
        void onConferenceEstablished(string conferenceCallId, List<string> oldCallIds, List<string> participate);
        void onParticipateDroped(string callId, string alias);
    }

    public interface MYImMessagesListener
    {
        void onMessageRecieved(MyMessage myMessage, Destination d);
        void onMessageChanged(string myMessageId, bool isRead, string newText);
        void onMessagesRead();
        void onMessageIdRecieved(string messageId);
        void onMessageSendErr(InfoErr err);
        void onMessageDeleted();
    }

    public interface IMissedCounterListener
    {
        void onMessageCounterchanged(int counter);
        void onCallCounterchanged(int counter);
    }

    public interface IVMCounterListener
    {
        void onVMCounterChanged(int counter);
    }

    public interface VideoListener
    {
        void setVideo(Call call);
        void removeVideo();
    }

    public interface MySensorListener
    {
        void startProximity();
        void stopProximity();
    }

    public interface UIVideoListener
    {
        Task onVideoStatusChangedAsync(bool isvideo);
        Task setPendingVideoViewLayout();
    }

    public interface RingListener
    {
        void onRingSoundToggled(bool isRing);
    }

    public interface configGenerator
    {
        string onConfigNeeded();
        string onConfigFactoryNeeded();
    }

    public interface callUtilHandler
    {
        void screenStatusHandler(bool shouldScrrenOn);
        void inACallServiceHandler(bool shouldRun);
    }

    public interface lifeCycleHandler
    {
        void doDestroy();

    }

    public interface ICallEventListener
    {
        void onTransferEvent(myTransfer myTransfer);
        void onHoldByRemote(string callId);
        void onHold(string callId);
        void onRetrieveByRemote(string callId);
        void onRetrieve(string callId);
        void onDelivered(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, string originalCalledIdentifier, bool isRestricted);
        void onEstablished(string callId, string calledDeviceIdentifier, string alertedDeviceIdentifier, bool isRestricted);
        void onCleared(string callId, string dropedDeviceIdentifier);
        void onMute(bool isMute);
    }

    public interface SubscribeEventListener
    {
        void onSubscribeStatechanged(bool isOn);
    }

    public interface UIMessageListener
    {
        void onCallFailed(string reason);
        void onInfoEvent(string title, string body, int duration, bool isCollab);
        void setCollaborationMessage(string message);
        void onInfoProccessStarted();
        void onInfoProccessFinished();
    }

    public interface MYAudioListener
    {
        void onAudioChanged(MYAudioState state);
        void onBTConnectionFailed();
        void onMuteChanged(bool isMute);
    }

    public interface SpeedDialListener
    {
        void onSpeedDialChanged(List<SpeedDial> speedDials);
        void onSpeedDialStatusChanged(List<SpeedDial> speedDials);
        void onActionComponentVisibilityChanged(bool isVisible);
    }
    public interface ISpeedDialAction
    {
        void onSpeedActionPressed();
    }

    public interface IContactService
    {
        Task<IList<PhoneBookContact>> GetContactListAsync(Func<PhoneBookContact, bool> filter = null);
    }
    public interface IControlModeAlertListener
    {
        Task DisplayControlModeAlert();
        void DisplayControlModeAlert2();
    }

    public interface ICollabAlertListener
    {
        Task DisplayCollabAlert(String title, String message);
        void CancelCollabAlert();
    }

    public interface ICollabListener
    {
        void onPersonalLinkResponse(PersonalLinkRootobjectResponse personalLinkRootobjectResponse);
    }

    public interface IaitTargetEPStatusListener
    {
        void onControlModeDeviceListResponse(List<ControlModeDeviceResponseObj> controlModeDevices);
        void onReadyToSetControlMode();
    }
    public interface IVMMessagesListener
    {
        void onVmMessageListChanged(List<MyVmMessage> VmMessages);
        void onCommandResponed(int resultcode);
        void onVMAudioMessageResponed(int errCode, string messageID, string audioContent);
        void onBusy(int errCode);
        void PlaybackEndedListener(object sender, EventArgs e);
    }
}
