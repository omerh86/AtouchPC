using System;
using LinphoneXamarin.Entities;
using Linphone;
using LinphoneXamarin.Util;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using System.Threading;

namespace LinphoneXamarin.Services
{
    public sealed class AeonixInfoRepository
    {

        private static AeonixInfoRepository instance = null;
        private static readonly object padlock = new object();
        private byte[] currentDataBuffer;
        private Core LinphoneCore;
        private CoreListener Listener;
        public MyInfoListener myInfoListener { get; set; }
        private Tr87stateListener tr87StateListener;
        private Event subscribeIn;
        private Event subscribeOut;
        MyFileSystem fileSystem;
        private bool isBusyCreateSubscribe;
        public const string TR87_SUBSCRIPTION = "Tr87Subscription";

        AeonixInfoRepository()
        {
            LinphoneCore = LinphoneBase.Instance.linphoneCore;
            Listener = LinphoneCore.Listener;
            Listener.OnInfoReceived = OnInfoRecived;
            Listener.OnSubscriptionStateChanged = onSubscriptionStateChanged;
            Listener.OnNotifyReceived = onNotifyReceived;
            fileSystem = MyFileSystem.Instance;
        }

        public static AeonixInfoRepository Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new AeonixInfoRepository();
                    }
                    return instance;
                }
            }
        }

        private void OnInfoRecived(Core lc, Call call, InfoMessage msg)
        {
            try
            {
                fireTr87connectionResponse(msg);
            }
            catch (Exception e)
            {
                addLog($"OnInfoRecived exeption {e}");
            }

        }

        private void onSubscriptionStateChanged(Core lc, Event lev, SubscriptionState state)
        {
            if (TR87_SUBSCRIPTION.Equals(lev.Name))
            {
                addLog($"onSubscriptionStateChanged, state: {state}, reason: {lev.Reason}, is subscribeIn: {lev.Equals(subscribeIn)}, is subscribeOut: {lev.Equals(subscribeOut)} ");

                switch (lev.SubscriptionState)
                {
                    case SubscriptionState.OutgoingProgress:
                        if (!lev.Reason.Equals(Reason.None))
                        {
                            addLog("Terminateing this subscribe");
                            lev.Terminate();
                        }
                        break;

                    case SubscriptionState.IncomingReceived:
                        if (subscribeOut.SubscriptionState == SubscriptionState.Active && subscribeIn == null)
                        {
                            addLog("Accept Subscription");
                            subscribeIn = lev;
                            subscribeIn.AcceptSubscription();
                        }
                        else
                        {
                            addLog("deny this subscribe because it doesnt match");
                            lev.DenySubscription(Reason.NoMatch);
                        }
                        break;
                    case SubscriptionState.Active:

                        if (!lev.Reason.Equals(Reason.None))
                        {
                            addLog("Terminateing this subscribe");
                            lev.Terminate();
                        }
                        else if (lev.Equals(subscribeIn))

                        {
                            lockCreateSubscribeHandler(false);
                            this.fireOnSubscribed();
                        }
                        break;

                    case SubscriptionState.Terminated:
                        if (lev.Equals(subscribeOut))
                        {
                            subscribeIn?.Terminate();
                        }
                        else if (lev.Equals(subscribeIn))
                            keepAliveHandler();

                        break;
                }
            }
        }

        private void lockCreateSubscribeHandler(bool shouldLock)
        {
            isBusyCreateSubscribe = shouldLock;
            addLog($"is create subscribe locked: {isBusyCreateSubscribe}");
        }

        private void keepAliveHandler()
        {
            addLog("keepAliveHandler(): subscribetr87");
            AeonixInfoService.Instance.subscribetr87();
        }

        public bool isSubscribed()
        {
            return (subscribeIn != null && subscribeIn.SubscriptionState == SubscriptionState.Active);
        }

        public void terminateSubscribe()
        {
            if (subscribeOut != null)
            {
                addLog("do terminateSubscribe");
                subscribeOut.Terminate();
            }
        }

        private void onNotifyReceived(Core lc, Object ev, string eventName, Content content)
        {
            addLog($"onNotifyReceived(),event name {eventName}");

            try
            {
                if (TR87_SUBSCRIPTION.Equals(eventName))
                {

                    try
                    {
                        var isMoreDataNumber = ((Event)ev).GetCustomHeader("xMoreData");
                        int length = Int32.Parse(((Event)ev).GetCustomHeader("Content-Length"));
                        bool isGzip = content.Encoding != null && content.Encoding.Equals("gzip") ? true : false;
                        bool isMoreData = false;
                        if (isMoreDataNumber != null)
                            isMoreData = int.Parse(isMoreDataNumber) > 0;

                        byte[] infoDataArr = null;

                        infoDataArr = new byte[length];
                        Marshal.Copy(content.Buffer, infoDataArr, 0, length);
                        updateInfo(infoDataArr);

                        if (isMoreData)
                            getMoreInfo();
                        else
                        {
                            if (isGzip)
                            {
                                currentDataBuffer = MyFileSystem.Instance.Decompress(currentDataBuffer);
                                addLog("Decompress GZIP sucssesfully ");
                            }
                            var info = Encoding.UTF8.GetString(currentDataBuffer);
                            addLog("Encoding UTF8 sucssesfully ");
                            currentDataBuffer = null;
                            this.firetSubscribeInfoRecived(info, getInfoType(info));
                        }
                    }
                    catch (Exception e)
                    {
                        addLog("err: " + e);
                        currentDataBuffer = null;
                        this.firetSubscribeInfoRecived("", getInfoType(""));
                        ((App)App.Current).displayGzipAlert();
                    }
                }
                else if (eventName.Equals("message-summary"))
                {
                    int length = Int32.Parse(content.GetCustomHeader("Content-Length"));
                    var info = content.Utf8Text.Trim();
                    if (info.IndexOf("Voice-Message:") > -1)
                        firetSubscribeInfoRecived(info, InfoRecivedType.VOICEMAIL_MESSAGE);

                }
                else if (eventName.Equals("yealink-xml"))
                {
                    var info = content.Utf8Text.Trim();
                    if (info != null && info.IndexOf("FeatureButtons") > -1)
                        this.firetSubscribeInfoRecived(info, InfoRecivedType.FEATUREBUTTONS);


                }
                else if (eventName.Equals("action-uri"))
                {
                    var info = content.Utf8Text.Trim();
                    if (info != null)
                    {
                        if (info.IndexOf("FeatureButtons") > -1)
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.FEATUREBUTTONS);

                        else if (info.IndexOf("key=DND") > -1)
                        {
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.MY_CONTACT_PRESENCE);
                        }
                        else if (info.IndexOf("ESFCommand") > -1)
                        {
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.ESFCommand);
                        }
                        else if (info.IndexOf("OfferCollaborationRequest") > -1)
                        {
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.OFFER_COLLAB_REQUEST);
                        }
                        else if (info.IndexOf("OfferCollaborationStatus") > -1)
                        {
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.OFFER_COLLAB_STATUS);
                        }
                        else if (info.IndexOf("StartCollaborationError") > -1)
                        {
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.COLLABORATION_ERR);
                        }
                        else if (info.IndexOf("CancelCollaborationRequest") > -1)
                        {
                            this.firetSubscribeInfoRecived(info, InfoRecivedType.COLLAB_CANCELD);
                        }

                    }

                }
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
        }

        private void getMoreInfo()
        {
            string strToSend = MySendRequestHelper.Instance.GetNextResponseRequest();
            sendSubscribeInfo(strToSend);
        }

        private InfoRecivedType getInfoType(string content)
        {
            var arr = content.Split(':');
            if (arr != null && arr[0] != null)
            {
                if (arr[0].IndexOf("Event") > -1)
                {
                    if (arr[0].IndexOf("PresenceStateEvent") > -1)
                    {
                        return InfoRecivedType.FAV_PRESENCE;
                    }
                    else if (arr[0].IndexOf("PrivateEvent") > -1)
                    {
                        return InfoRecivedType.FEATUREBUTTONS;
                    }
                    return InfoRecivedType.EVENT;
                }
                if (arr[0].IndexOf("InstantMessage") > -1)
                {
                    return InfoRecivedType.IMMESSAGE;
                }
            }
            return InfoRecivedType.INFO;
        }

        private void enableCreateSubscribe()
        {
            isBusyCreateSubscribe = false;
            addLog("not busy Create subscribe anymore!");
        }

        public void subscribeTr87(MyInfoListener myInfoListener)
        {
            addLog("Creating subscription");

            if (LoginService.Instance.registrationProcess.CurrentState != MyRegistrationState.AfterAeonix)
            {
                addLog("canceling creating subscription, reason: not registered!");
                return;
            }

            if (isBusyCreateSubscribe)
            {
                addLog("canceling creating subscription, reason: allready trying!");
                return;
            }
            lockCreateSubscribeHandler(true);
            new Task(() =>
            {
                Thread.Sleep(8000);
                if (isBusyCreateSubscribe)
                    lockCreateSubscribeHandler(false);
            }).Start();

            if (subscribeOut != null)
                subscribeOut.Terminate();

            subscribeIn = null;
            this.myInfoListener = myInfoListener;

            LoginInfo l = MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix);
            var addr = LinphoneCore.CreateAddress("sip:1234@" + l.sipAdresses[l.favoriteSipAdressIndex].ip + ":" + l.sipAdresses[l.favoriteSipAdressIndex].port);
            addLog($"Subscription Address: {addr.AsString()}");
            subscribeIn = null;
            subscribeOut = LinphoneCore.CreateSubscribe(addr, "Tr87Subscription", 60 * 10);
            subscribeOut.AddCustomHeader("Content-Disposition", "signal;handling=required");
            subscribeOut.AddCustomHeader("TR87-Mode", "true");
            subscribeOut.AddCustomHeader("User-Agent", SharedData.Instance.USER_AGENT);
            Address address = subscribeOut.From;
            string domain = address.Domain;
            string name = address.Username;
            if (address != null && domain != null && name != null)
            {
                int port = address.Port;
                bool isSecure = address.Secure;
                string contact = "sip:" + name + "@" + domain + ":" + port.ToString() + ";transport=";
                if (isSecure)
                {
                    contact += "tls";
                }
                else
                {
                    contact += "tcp";
                }
                subscribeOut.AddCustomHeader("Contact", contact);

                subscribeOut.SendSubscribe(null);
            }
            else
            {
                addLog("Creating subscription failed due to invalid credentials");
            }

        }

        public void sendInviteInfo(string info)
        {
            Call call = CallService.Instance.tr87Call;
            string sendInfo = info + "\r\n";

            InfoMessage infoMessage = LinphoneCore.CreateInfoMessage();
            infoMessage.AddHeader("Content-Disposition", "signal; handling=required");
            infoMessage.AddHeader("Content-Type", "application/csta+v6+json");

            Content content = LinphoneCore.CreateContent();
            content.Type = "application";
            content.Subtype = "csta+v6+json";
            content.StringBuffer = sendInfo;
            infoMessage.Content = content;
            call.SendInfoMessage(infoMessage);
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        public void sendSubscribeInfo(string info)
        {
            if (subscribeIn != null)
            {
                addLog("request: " + info);
                string sendInfo = info + "\r\n";
                Content content = LinphoneCore.CreateContent();
                content.Type = "application";
                content.Subtype = "csta+v6+json";
                // content.Utf8Text = info + "\r\n";
                byte[] bytes = Encoding.UTF8.GetBytes(info);
                UTF8Encoding encoding = new UTF8Encoding();
                byte[] sendInfoBytes = encoding.GetBytes(sendInfo);
                IntPtr unmanagedPointer = Marshal.AllocHGlobal(sendInfoBytes.Length);
                Marshal.Copy(sendInfoBytes, 0, unmanagedPointer, sendInfoBytes.Length);
                content.SetBuffer(unmanagedPointer, sendInfoBytes.Length);
                subscribeIn.Notify(content);
            }
        }

        private void firetSubscribeInfoRecived(string info, InfoRecivedType infoRecivedType)
        {
            addLog($"firetSubscribeInfoRecived: info: {info}, info type: {infoRecivedType}");

            if (this.myInfoListener != null)
            {
                switch (infoRecivedType)
                {
                    case InfoRecivedType.EVENT:
                        this.myInfoListener.onInfoSubscribeEvent(info);
                        break;
                    case InfoRecivedType.IMMESSAGE:
                        this.myInfoListener.onInfoSubscribeMessage(info);
                        break;
                    case InfoRecivedType.INFO:
                        this.myInfoListener.onInfoSubscribeResponse(info);
                        break;
                    case InfoRecivedType.FAV_PRESENCE:
                        this.myInfoListener.onFavPresenceSubscribeEvent(info);
                        break;
                    case InfoRecivedType.FEATUREBUTTONS:
                        this.myInfoListener.onInfoFeatureButtonEvent(info);
                        break;
                    case InfoRecivedType.ESFCommand:
                        this.myInfoListener.onESFCommandEvent(info);
                        break;
                    case InfoRecivedType.COLLABORATION_ERR:
                        this.myInfoListener.onStartCollaborationErr(info);
                        break;
                    case InfoRecivedType.OFFER_COLLAB_REQUEST:
                        this.myInfoListener.onOffercollaborationRequest(info);
                        break;
                    case InfoRecivedType.OFFER_COLLAB_STATUS:
                        this.myInfoListener.onOffercollaborationStatus(info);
                        break;
                    case InfoRecivedType.COLLAB_CANCELD:
                        this.myInfoListener.onCollaborationCancledResponse(info);
                        break;
                    case InfoRecivedType.MY_CONTACT_PRESENCE:
                        this.myInfoListener.onMYContactPresenceChanged(info);
                        break;
                    case InfoRecivedType.VOICEMAIL_MESSAGE:
                        this.myInfoListener.onVoiceMailMessageArrived(info);
                        break;
                }

            }
        }

        private void updateInfo(byte[] newData)
        {
            if (currentDataBuffer == null)
                currentDataBuffer = newData;
            else
                currentDataBuffer = combine(currentDataBuffer, newData);
        }

        private byte[] combine(byte[] a, byte[] b)
        {
            byte[] rv = new byte[a.Length + b.Length];

            System.Buffer.BlockCopy(a, 0, rv, 0, a.Length);
            System.Buffer.BlockCopy(b, 0, rv, a.Length, b.Length);
            return rv;
        }

        private void addLog(string message)
        {
            Console.WriteLine("omer40: " + message);
            fileSystem.writeDebug(message, "tr87_repository");
#if WINDOWS_UWP
            System.Diagnostics.Debug.Write("omer:40 " + message);
#endif
        }

        public void setTr87Listener(Tr87stateListener tr87StateListener)
        {
            this.tr87StateListener = tr87StateListener;
        }

        private void fireOnSubscribed()
        {
            if (this.myInfoListener != null)
            {
                this.myInfoListener.onTr87subscribed();
            }
        }

        private void fireOnSubscribedTerminated()
        {
            if (this.myInfoListener != null)
            {
                this.myInfoListener.onTr87terminated();
            }
        }

        private void fireTr87connectionResponse(InfoMessage infoMessage)
        {
            if (this.tr87StateListener != null)
            {
                this.tr87StateListener.onTr87ConnectionInfoResponse(infoMessage);
            }
        }
    }
}