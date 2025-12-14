
#if WINDOWS_UWP
using System;
using System.Xml.Linq;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;

using Microsoft.Toolkit.Uwp.Notifications;
using Plugin.Toasts;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
using Xamarin.Essentials;
using Xamarin.Forms;


namespace LinphoneXamarin.Util
{
    class AlertHelper
    {
        private static AlertHelper instance = null;
        private static readonly object padlock = new object();
        private ToastNotification toast;
        ToastNotifier ToastNotifier;
        BadgeUpdater badgeUpdater;

        AlertHelper()
        {
            ToastNotifier = ToastNotificationManager.CreateToastNotifier();
            badgeUpdater = BadgeUpdateManager.CreateBadgeUpdaterForApplication();
        }
        public static AlertHelper Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new AlertHelper();
                    }
                    return instance;
                }
            }
        }

        public void updateCallLogBadge(int num)
        {
            if (num > 0)
                doUpdateBadge(num.ToString(), true);
            else
                updatePresenceBadge();
        }

        public void updateMessageBadge()
        {
            if (!SharedData.Instance.isUWPForground)
                doUpdateBadge("newMessage", false);
        }

        public void updateSuspandedBadge(bool isSuspended)
        {
            addLog("updateSuspandedBadge,isSuspended: " + isSuspended);
            if (isSuspended)
                doUpdateBadge("attention", false);
            else
                clearBadge();
        }

        public void setShouldResetBadge()
        {
            addLog("setShouldResetBadge()");
            doUpdateBadge("activity", false);
        }

        public void updateInACallBadge(bool isInACall)
        {
            addLog("updateCallBadge, is in a call: " + isInACall);
            if (isInACall)
                doUpdateBadge("playing", false);
            else
                updatePresenceBadge();
        }

        public void updatePresenceBadge()
        {
            addLog("updatePresenceBadge()");
            string badgeGlyphValue = "available";
            var c = ContactService.Instance;
            if (c.myContact != null)
            {
                Presence p = c.myContact.presenceStatus;
                switch (p)
                {
                    case Presence.MEETING:
                    case Presence.BUSY:
                        badgeGlyphValue = "away";
                        break;
                    case Presence.DND:
                        badgeGlyphValue = "busy";
                        break;
                }
            }

            doUpdateBadge(badgeGlyphValue, false);

        }

        private void doUpdateBadge(string badgeGlyphValue, bool isNumber)
        {
            try
            {
                addLog($"doUpdateBadge {badgeGlyphValue} , isNumber {isNumber}");
                // Get the blank badge XML payload for a badge glyph
                XmlDocument badgeXml =
                    BadgeUpdateManager.GetTemplateContent(isNumber ? BadgeTemplateType.BadgeNumber : BadgeTemplateType.BadgeGlyph);

                // Set the value of the badge in the XML to our glyph value
                Windows.Data.Xml.Dom.XmlElement badgeElement =
                    badgeXml.SelectSingleNode("/badge") as XmlElement;
                badgeElement.SetAttribute("value", badgeGlyphValue);

                // Create the badge notification
                BadgeNotification badge = new BadgeNotification(badgeXml);

               // badgeUpdater.Clear();
                // And update the badge
                badgeUpdater.Update(badge);
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        public void clearBadge()
        {
            try
            {
                BadgeUpdater badgeUpdater =
             BadgeUpdateManager.CreateBadgeUpdaterForApplication();

                // And update the badge
                badgeUpdater.Clear();
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "Alert Helper");
            Console.WriteLine("omer222: " + message);
        }


        public void ShowToast(string title, bool isIncomingCall, int numberOfIncomingCalls = 0)
        {
            addLog($"try to show message toast: {title}");
            try
            {
                var sd = SharedData.Instance;
                if (sd.isHiddenMode)
                {
                    addLog("cancel toast because app is in hiddenMode!");
                    return;
                }
                //if (sd.isUWPSessionLocked)
                //{
                //    addLog("cancel toast because app is in session lock!");
                //    return;
                //}
                if (sd.isUWPForground)
                {
                    addLog("cancel toast because app is in forground!");
                    return;
                }
                if (this.toast != null)
                {
                    if (isIncomingCall)
                    {
                        addLog("remove current toast first");
                        ToastNotificationManager.History.Clear();
                    }
                    else
                    {
                        addLog("cancel toast because another toast is active!");
                        return;
                    }
                }
                XDocument xDoc;
                if (isIncomingCall && numberOfIncomingCalls > 1)
                    xDoc = this.getMessageToastTamplate($"{numberOfIncomingCalls} incoming calls");
                else if (isIncomingCall)
                    xDoc = getIncomingToastTamplate(!sd.isUWPSessionLocked, title);
                else
                    xDoc = this.getMessageToastTamplate(title);

                var xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(xDoc.ToString());
                toast = new ToastNotification(xmlDoc);
                toast.Priority = ToastNotificationPriority.High;
                toast.Dismissed += Toast_Dismissed;
                toast.Failed += Toast_Failed;
                toast.Activated += Toast_Activated;
                ToastNotifier.Show(toast);
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }

        }



        private XDocument getMessageToastTamplate(string title)
        {
            return new XDocument(new XElement
                ("toast", new XAttribute("duration", "short"),
                new XElement("visual",
                new XElement("binding", new XAttribute("template", "ToastGeneric"),
                new XElement("text", title))
                )));
        }


        private XDocument getIncomingToastTamplate(bool isAnswer, string title)
        {

            if (isAnswer)
            {
                return new XDocument(
     new XElement("toast",
     new XAttribute("scenario", "IncomingCall"),
               //new XAttribute("duration", "long"),
               new XElement("visual",
     new XElement("binding", new XAttribute("template", "ToastGeneric"),
     new XElement("text", title)
     )),// actions  
         new XElement("actions",
         new XElement("action", new XAttribute("activationType", "background"), new XAttribute("content", "Dismiss"), new XAttribute("arguments", "dismiss"), new XAttribute("imageUri", "endcall.png")),
         new XElement("action", new XAttribute("activationType", "foreground"), new XAttribute("content", "Answer"), new XAttribute("arguments", "yes"), new XAttribute("imageUri", "answercall.png"))
   )
   )
   );
            }
            else
            {
                return new XDocument(
   new XElement("toast",
   new XAttribute("scenario", "IncomingCall"),
             //new XAttribute("duration", "long"),
             new XElement("visual",
   new XElement("binding", new XAttribute("template", "ToastGeneric"),
   new XElement("text", title)
   )),// actions  
       new XElement("actions",
       new XElement("action", new XAttribute("activationType", "background"), new XAttribute("content", "Dismiss"), new XAttribute("arguments", "dismiss"), new XAttribute("imageUri", "endcall.png"))

 )
 )
 );
            }
        }



        public bool isToastNotificationEnabled()
        {
            if (ToastNotifier == null)
                ToastNotifier = ToastNotificationManager.CreateToastNotifier();
            return ToastNotifier.Setting == NotificationSetting.Enabled;

        }

        private void Toast_Dismissed(ToastNotification sender, ToastDismissedEventArgs args)
        {
            addLog("Toast_Dismissed: " + args.Reason);
            toast = null;
        }

        private void Toast_Failed(ToastNotification sender, ToastFailedEventArgs args)
        {
            addLog("Toast_Failed: " + args.ErrorCode.Message);
            toast = null;
        }

        private void Toast_Activated(ToastNotification sender, Object o)
        {
            addLog("Toast_Activated");
            toast = null;
        }

        public void removeUWPToastNotification()
        {

            addLog("removeUWPToastNotification");
            try
            {
                if (toast != null)
                    ToastNotifier.Hide(toast);

            }
            catch (Exception e)
            {
                addLog("err: " + e);
            }


        }
    }
}
#endif
