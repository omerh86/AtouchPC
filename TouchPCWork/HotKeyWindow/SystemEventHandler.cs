using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.ApplicationModel;
using Windows.ApplicationModel.AppService;
using Windows.ApplicationModel.Core;
using Windows.Foundation.Collections;
using Windows.Storage;

namespace HotKeyWindow
{
    class SystemEventHandler
    {
        private Process process = null;
        public SystemEventHandler()
        {
            int processId = (int)ApplicationData.Current.LocalSettings.Values["processID"];
            process = Process.GetProcessById(processId);
            addLog("processId(): " + process.Id);
            process.EnableRaisingEvents = true;
            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
            process.Exited += onProcessExited;

        }

        private void onProcessExited(object sender, EventArgs e)
        {
            addLog("HotkeyAppContext_Exited()");
            SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
            process.Exited -= onProcessExited;
            Application.Exit();
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            switch (e.Reason)
            {
                case SessionSwitchReason.SessionLock:
                    addLog("SystemEvents_SessionSwitch(), SessionLock ");
                    sendSessionLockStatusAsync(true);
                    break;
                case SessionSwitchReason.SessionUnlock:
                    addLog("SystemEvents_SessionSwitch(), SessionUnlock ");
                    sendSessionLockStatusAsync(false);
                    TryBringAppToForeGroundAsync();
                    break;
                default:
                    break;
            }
        }

        private async System.Threading.Tasks.Task TryBringAppToForeGroundAsync()
        {
            // bring the UWP to the foreground (optional)
            IEnumerable<AppListEntry> appListEntries = await Package.Current.GetAppListEntriesAsync();
            await appListEntries.First().LaunchAsync();
        }

        private async Task sendSessionLockStatusAsync(bool isLocked)
        {
            ValueSet hotkeyPressed = new ValueSet { { "ID", 1000 }, { "isLocked", isLocked } };

            AppServiceConnection connection = new AppServiceConnection();
            connection.PackageFamilyName = Package.Current.Id.FamilyName;
            connection.AppServiceName = "HotkeyConnection";
            AppServiceConnectionStatus status = await connection.OpenAsync();
            addLog($"AppServiceConnectionStatus: {status}");
            if (status != AppServiceConnectionStatus.Success)
                Application.Exit();

            await connection.SendMessageAsync(hotkeyPressed);
            addLog($"AppServiceResponse: {status}");
        }

        private void addLog(string message)
        {
            try
            {
                Logger.Instance.addLog("SystemEventHandler", message);
            }
            catch (Exception e)
            {
                Console.WriteLine("omer:" + e);
            }

        }
    }
}
