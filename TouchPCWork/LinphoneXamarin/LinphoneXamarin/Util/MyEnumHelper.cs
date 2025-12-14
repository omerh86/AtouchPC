using LinphoneXamarin.Entities;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Linphone;
using Xamarin.Forms;

namespace LinphoneXamarin.Util
{
    public sealed class MyEnumHelper
    {
        private static MyEnumHelper instance = null;
        private static readonly object padlock = new object();

        MyEnumHelper()
        {


        }
        public static MyEnumHelper Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new MyEnumHelper();
                    }
                    return instance;
                }
            }
        }

        public ChatType getChatTypeFromMessageType(string messageType)
        {
            switch (messageType)
            {
                case "SMS":
                    return ChatType.SMS;
                case "WEB":
                    return ChatType.WEB;
                case "WHATSAPP":
                    return ChatType.WHATSAPP;
                default:
                    return ChatType.IM;

            }
        }

        public string getMessageTypeFromChatType(ChatType chatType)
        {
            switch (chatType)
            {
                case ChatType.SMS:
                    return "SMS";
                case ChatType.WEB:
                    return "WEB";
                case ChatType.WHATSAPP:
                    return "WHATSAPP";
                default:
                    return "IM";
            }
        }

        public string getIconFromChatType(ChatType chatType)
        {
            switch (chatType)
            {
                case ChatType.All:
                    return "messages_icon.png";
                case ChatType.IM:
                    return "chat_icon.png";
                case ChatType.SMS:
                    return "sms_icon.png";
                case ChatType.WEB:
                    return "webchat_icon.png";
                case ChatType.WHATSAPP:
                    return "whatsapp_icon.png";
                default:
                    return "";
            }
        }

        public int getNumberFromSpeeddialType(SpeedDialType speedDialType)
        {
            switch (speedDialType)
            {
                case SpeedDialType.VM:
                    return 1;
                case SpeedDialType.Emergency:
                    return 2;
                case SpeedDialType.GroupPickup:
                    return 3;
                case SpeedDialType.PageQ:
                    return 4;
                case SpeedDialType.Rod:
                    return 5;
                case SpeedDialType.Speedial:
                    return 6;
                case SpeedDialType.Url:
                    return 7;
                case SpeedDialType.Acc_EndWrapUP:
                    return 8;
                case SpeedDialType.Acc_ExtendWrapUp:
                    return 9;
                case SpeedDialType.Acc_GroupLog:
                    return 10;
                case SpeedDialType.Acc_GroupQInfo:
                    return 11;
                case SpeedDialType.Acc_LogPrimaryGroup:
                    return 12;
                case SpeedDialType.Acc_Release_Resume:
                    return 13;
                case SpeedDialType.Acc_Release_ResumeWithCode:
                    return 14;
                case SpeedDialType.Acc_WrapUpWithcode:
                    return 15;
                case SpeedDialType.Alarm_Agent:
                    return 16;
                case SpeedDialType.Acc_Greeting:
                    return 17;
                case SpeedDialType.CTI:
                    return 18;
                case SpeedDialType.RecordinPauseResume:
                    return 19;
                case SpeedDialType.Force_Schedule:
                    return 20;
                default:
                    return 0;
            }
        }

        public SpeedDialType getSpeedDialTypeFromNumber(int number)
        {
            switch (number)
            {
                case 1:
                    return SpeedDialType.VM;
                case 2:
                    return SpeedDialType.Emergency;
                case 3:
                    return SpeedDialType.GroupPickup;
                case 4:
                    return SpeedDialType.PageQ;
                case 5:
                    return SpeedDialType.Rod;
                case 6:
                    return SpeedDialType.Speedial;
                case 7:
                    return SpeedDialType.Url;
                case 8:
                    return SpeedDialType.Acc_EndWrapUP;
                case 9:
                    return SpeedDialType.Acc_ExtendWrapUp;
                case 10:
                    return SpeedDialType.Acc_GroupLog;
                case 11:
                    return SpeedDialType.Acc_GroupQInfo;
                case 12:
                    return SpeedDialType.Acc_LogPrimaryGroup;
                case 13:
                    return SpeedDialType.Acc_Release_Resume;
                case 14:
                    return SpeedDialType.Acc_Release_ResumeWithCode;
                case 15:
                    return SpeedDialType.Acc_WrapUpWithcode;
                case 16:
                    return SpeedDialType.Alarm_Agent;
                case 17:
                    return SpeedDialType.Acc_Greeting;
                case 18:
                    return SpeedDialType.CTI;
                case 19:
                    return SpeedDialType.RecordinPauseResume;
                case 20:
                    return SpeedDialType.Force_Schedule;
                default:
                    return SpeedDialType.None;
            }
        }

        public Presence getPresenceTypeByString(string explicitPresence, string implicitPresence)
        {
            int counter = 0;
            switch (implicitPresence)
            {
                case "OFFLINE":
                    return Presence.OFFLINE;

                case "ONLINE":
                case "AVAILABLE":
                    counter++;
                    break;
                case "BUSY":
                    return Presence.BUSY;

            }
            switch (explicitPresence)
            {
                case "OFFLINE":
                    return Presence.OFFLINE;

                case "AT_THE_MEETING":
                    return Presence.MEETING;
                case "UNREACHABLE":
                    return Presence.DND;

            }
            if (counter == 0)
            {
                return Presence.NONE;
            }
            else
            {
                return Presence.ONLINE;
            }
        }

        public string getLanguageAsString(Language lang)
        {
            switch (lang)
            {
                case Language.CHINESE:
                    return "zh";
                case Language.ENGLISH:
                    return "en";
                case Language.HEBREW:
                    return "he";
                case Language.PORTUGUESE:
                    return "pt";
                case Language.SPANISH:
                    return "sp";
                default:
                    return "NONE";
            }
        }

        public string getPresenceByType(Presence presence)
        {
            switch (presence)
            {
                case Presence.OFFLINE:
                    return "OFFLINE";
                case Presence.ONLINE:
                    return "ONLINE";
                case Presence.DND:
                    return "UNREACHABLE";
                case Presence.MEETING:
                    return "AT_THE_MEETING";
                default:
                    return "NONE";
            }
        }



        public CallDirection getCallDirectionByString(string callDirection, int callDuration)
        {
            switch (callDirection)
            {
                case "OUTGOING":
                    return CallDirection.OutGoing;
                case "INCOMING":
                    if (callDuration > 0)
                        return CallDirection.Incoming;
                    else
                        return CallDirection.Missed;
                default:
                    return CallDirection.Missed;
            }
        }



        public string getLoginErrorAsString(LoginError loginError)
        {
            var result = "";
            switch (loginError)
            {
                case LoginError.ForcedStop:
                    return result += "Registration Stopped!";
                case LoginError.InvalidDomain:
                    return result += "Domain or port are incorrect!";
                case LoginError.InvalidCardentials:
                    return result += "Username or password are incorrect!";
                case LoginError.RegistrationFailed:
                    return result += "Can't connect to the server!";
                case LoginError.Exp:
                    return result += "Link has expired!";
                default:
                    return result += "Unknown error!";
            }
        }

        public string getMyRegistrationStateAsString(MyRegistrationState myRegistrationState)
        {

            switch (myRegistrationState)
            {
                case MyRegistrationState.ConnectingTR87:
                    return (string)Application.Current.Resources["connecting"];
                case MyRegistrationState.ConnectingAeonix:
                    return (string)Application.Current.Resources["finalizingconnection"];
                case MyRegistrationState.InviteTr87:
                    return (string)Application.Current.Resources["validateCredentials"];
                default:
                    return (string)Application.Current.Resources["loading"];
            }
        }

        public string getInfoErrAsString(InfoErr err)
        {

            switch (err)
            {
                case InfoErr.BUSY:
                    return (string)Application.Current.Resources["busy"];
                case InfoErr.NO_DATA:
                    return (string)Application.Current.Resources["noData"];

                default:
                    return "error";
            }
        }

        public string getCallStateAsString(CallState callState)
        {

            switch (callState)
            {

                case CallState.OutgoingInit:
                case CallState.OutgoingProgress:
                case CallState.OutgoingRinging:
                case CallState.OutgoingEarlyMedia:
                    return (string)Application.Current.Resources["dialing"];
                case CallState.StreamsRunning:
                case CallState.UpdatedByRemote:
                case CallState.PausedByRemote:
                    return (string)Application.Current.Resources["inACall"];
                case CallState.IncomingReceived:
                    return (string)Application.Current.Resources["incomingReceived"];
                case CallState.End:
                    return (string)Application.Current.Resources["callEnded"];
                case CallState.Paused:
                case CallState.Pausing:
                    return (string)Application.Current.Resources["hold"];
                case CallState.Resuming:
                    return (string)Application.Current.Resources["resume"];
                default:
                    return callState.ToString();
            }
        }


        public string getCallDirectionAsString(CallDirection callDirection)
        {

            switch (callDirection)
            {
                case CallDirection.OutGoingMissed:
                case CallDirection.OutGoing:
                    return (string)Application.Current.Resources["outgoingCall"];

                case CallDirection.Missed:
                    return (string)Application.Current.Resources["missedCall"];

                case CallDirection.Incoming:
                    return (string)Application.Current.Resources["incomingCall"];
                default:
                    return "";
            }
        }
        public string getStartCollaborationError(string errorCode)
        {

            switch (errorCode)
            {
                case "1":
                    return (string)Application.Current.Resources["noCollabServer"];
                case "2":
                    return $"{(string)Application.Current.Resources["invalid"]} {(string)Application.Current.Resources["partner"]}";
                case "3":
                    return $"{(string)Application.Current.Resources["invalid"]} {(string)Application.Current.Resources["callId"]}";
                case "4":
                    return $"{(string)Application.Current.Resources["invalid"]} {(string)Application.Current.Resources["user"]}";
                case "5":
                    return (string)Application.Current.Resources["noConfDefined"];
                case "6":
                    return $"{(string)Application.Current.Resources["invalid"]} {(string)Application.Current.Resources["conference"]}";
                case "7":
                    return $"{(string)Application.Current.Resources["invalid"]} {(string)Application.Current.Resources["sessionId"]}";
                case "8":
                    return (string)Application.Current.Resources["collaboration_service_not_available"];
                case "9":
                    return (string)Application.Current.Resources["collaboration_permission"];
                default:
                    return "";
            }
        }

        public string getCollaborationError(string error)
        {

            switch (error)
            {
                case "NO RESPONSE":
                    return (string)Application.Current.Resources["noResponse"];
                case "ACCEPTED":
                    return (string)Application.Current.Resources["accepted"];
                case "REJECTED":
                    return (string)Application.Current.Resources["rejected"];
                case "CANCELLED":
                    return (string)Application.Current.Resources["cancelled"];

                default:
                    return "";
            }
        }
    }
}
