using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Util;
using static LinphoneXamarin.Util.MySendRequestHelper;
namespace LinphoneXamarin.Services
{

    class SharedData
    {

        public string TouchVersion { set; get; }
        public int tabIndex { set; get; }
        public string USER_AGENT { set; get; }
        public string serverUrl { set; get; }
        public string tenantId { set; get; }
        public string customerName { set; get; }

        public bool isCallView { set; get; }
        public LaunchAction launchAction { set; get; }
        public bool isUWPForground { set; get; }
        public bool isUWPSessionLocked { set; get; }
        public bool isIOSForground { set; get; }
        public bool isAndroidIncomingAnswered { set; get; }
        public bool isOverideBackBtn { set; get; }
        public bool isCollaborateAllowed { set; get; }
        public bool isVMMessagesAllowed { set; get; }

        public bool isHiddenMode { set; get; }
        public bool pendingDestroy { set; get; }
        public string pendingCallTo { set; get; }
        public bool shouldRestart { set; get; }
        public string personalRoomURI { set; get; }

        private bool _isControlMode;
        public bool isControlMode
        {
            get
            {
                return _isControlMode;
            }
            set
            {
                _isControlMode = value;
                setUserAgent(value);
            }
        }

        public string controlModeDeviceID { set; get; }
        private string _controlModeEP;
        public string controlModeEP
        {
            get
            {
                return _controlModeEP;
            }
            set
            {
                _controlModeEP = value;
                controlModeDeviceID = $"N</{value}>{MyFileSystem.Instance.loadLoginCardential(CardentialState.Aeonix).userName}";
                addLog($"controlModeEP:{value}, controlModeDeviceID: {controlModeDeviceID}");
            }
        }
        public string customHub { set; get; }
        public List<string> emergencyNumbers { set; get; }
        public bool isSupportVoicemailSSO { set; get; }
        public bool canSendVoicemailViaEmail { get; set; }
        public bool smsRecieveAllowed { get; set; }
        public bool smsSendAllowed { get; set; }
        public bool whatsappAllowed { get; set; }
        public List<UserWhatsAppTemplate> whatsAppTemplates { set; get; }

        public List<string> problemReportEmailList { set; get; }

        private static SharedData instance = null;
        private static readonly object padlock = new object();


        public SharedData()
        {
            setUserAgent(isControlMode);
            this.problemReportEmailList = new List<string>() { "bs-.support@tadirantele.com" };
        }

        public static SharedData Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new SharedData();
                    }
                    return instance;
                }
            }
        }

        private void setUserAgent(bool isControlMode)
        {
            TouchVersion = Plugin.DeviceInfo.CrossDeviceInfo.Current.AppVersion;
#if WINDOWS_UWP
            if (isControlMode)
                USER_AGENT = $"Tadiran Control-Mode ATouch PC/{TouchVersion} (belle-sip/1.6.3)";
            else
                USER_AGENT = $"Tadiran ATouch PC/{TouchVersion} (belle-sip/1.6.3)";
#else
            USER_AGENT = "Tadiran ATouch " + Plugin.DeviceInfo.CrossDeviceInfo.Current.Platform.ToString() + "/" + TouchVersion + " (belle-sip/1.6.3)";
#endif
        }

        public void resetLastSessionDataHandler(string currentEp)
        {
            MyFileSystem fs = MyFileSystem.Instance;
            var lastEP = fs.loadEP();

            if (lastEP != null && lastEP.Equals(currentEp))
                addLog("sameUser has logged in");
            else
                resetUserData(currentEp);
        }

        public ICallsService getCallService()
        {
            if (isControlMode)
                return ControlModeService.Instance;
            else
                return CallService.Instance;

        }

        private void addLog(string message)
        {
            Console.WriteLine("omer40: " + message);
            MyFileSystem.Instance.writeDebug(message, "SharedData");
        }

        private void resetUserData(string currentEp)
        {
            new Task(() =>
            {
                addLog("resetUserData since its new user");
                var fs = MyFileSystem.Instance;

                fs.saveEP(currentEp);
                fs.saveVMCounter(0);
                fs.saveVMID(null);
                fs.saveContacts(null);
                fs.saveMyContact(null);
                fs.saveSpeedials(null);

                ImgDBRepository.Instance.resetTable();
                messageDBRepository.Instance.resetTables();
                ContactService cs = ContactService.Instance;
                cs.clearServerUsers();
                CallLogService.Instance.clearCallLogs();
                DialSpeedService.Instance.SpeedDials = new List<SpeedDial>();
            }).Start();
        }

    }
}
