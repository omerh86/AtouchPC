using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

// The Content Dialog item template is documented at https://go.microsoft.com/fwlink/?LinkId=234238

namespace UWP
{
    public sealed partial class presenceDialog : ContentDialog
    {


        Contact contact;
        public presenceDialog(string onlineLbl, string atAMeetingLbl, string doNotDisturbLbl, Contact contact)
        {
            this.InitializeComponent();

            try
            {
                this.contact = contact;
                addLog("presenceDialog(): " + contact.presenceStatus);
                online.Content = onlineLbl;
                meeting.Content = atAMeetingLbl;
                dnd.Content = doNotDisturbLbl;


                switch (contact.presenceStatus)
                {
                    case Presence.ONLINE:
                        online.IsChecked = true;
                        break;
                    case Presence.MEETING:
                        meeting.IsChecked = true;
                        break;
                    case Presence.DND:
                        dnd.IsChecked = true;
                        break;
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "presenceDialog");
        }

        private void status_Checked(object sender, RoutedEventArgs e)
        {
            RadioButton rb = sender as RadioButton;

            switch (rb.Tag)
            {
                case "1":
                    doPresenceStatusTapped(Presence.ONLINE);
                    break;
                case "2":
                    doPresenceStatusTapped(Presence.MEETING);
                    break;
                case "3":
                    doPresenceStatusTapped(Presence.DND);
                    break;
            }

        }

        private void doPresenceStatusTapped(Presence p)
        {
            var before = contact.presenceStatus;
            if (p != before)
            {
                addLog("doPresenceStatusTapped: " + p);
                contact.presenceStatus = p;
                AeonixInfoService.Instance.SetPresenceStatusRequest(p, before);
                Hide();
            }
        }

        private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {

        }
    }
}
