using System;

using System.IO.Pipes;
using System.Threading.Tasks;
using System.IO;

using Windows.ApplicationModel.AppService;
using Windows.ApplicationModel;
using Windows.Foundation.Collections;
using System.Windows.Forms;
using System.Security.Principal;
using System.Security.AccessControl;
using Newtonsoft.Json;


namespace HotKeyWindow
{
    class tapi
    {

        public tapi()
        {
            var settings = loadSettings();
            if (settings != null && settings.isTapiEnabled)
                StartServer();
        }

        private MySettings loadSettings()
        {

            string fileName = Windows.Storage.ApplicationData.Current.LocalFolder.Path + "\\my_settings";

            if (!File.Exists(fileName))
            {
                return null;
            }

            string s = File.ReadAllText(fileName);
            if (s != null && s != "")
            {
                MySettings result = jsonToObj<MySettings>(s);
                return result;
            }
            return null;
        }

        private T jsonToObj<T>(string val)
        {
            T loginInfo = JsonConvert.DeserializeObject<T>(val);
            return loginInfo;
        }

        public void StartServer()
        {
            addLog("StartTapiServer");
            Task.Factory.StartNew(async () =>
            {

                var pipeSecurity = new PipeSecurity();
                SecurityIdentifier sid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
                pipeSecurity.AddAccessRule(new PipeAccessRule(sid, PipeAccessRights.ReadWrite, AccessControlType.Allow));

                var namedPipeServer = NamedPipeServerStreamConstructors.New("aeonix-tsp-pipe", PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.WriteThrough, 0, 0, pipeSecurity);
                var streamReader = new StreamReader(namedPipeServer);
                var writer = new StreamWriter(namedPipeServer);

                while (true)
                {
                    addLog("waiting for tsp connection");
                    namedPipeServer.WaitForConnection();
                    addLog("tsp client connected");
                    var command = streamReader.ReadLine();
                    addLog($"read from tsp client: {command}");
                    var result = await sendTapiCommand(command);
                    addLog($"reply: {result}");
                    writer.Write(result);
                    writer.Write((char)0);
                    writer.Flush();
                    namedPipeServer.Disconnect();
                }
                // namedPipeServer.WaitForPipeDrain();
                // namedPipeServer.Close();
                // addLog("pipe closed");
                // StartServer();

            });
        }

        private async Task<string> sendTapiCommand(string command)
        {
            addLog($"TapiCommand id: {command}");
            // send the key ID to the UWP
            ValueSet commandValueSet = new ValueSet();
            commandValueSet.Add("ID", 1004);
            commandValueSet.Add("command", command);

            AppServiceConnection connection = new AppServiceConnection();
            connection.PackageFamilyName = Package.Current.Id.FamilyName;
            connection.AppServiceName = "HotkeyConnection";
            AppServiceConnectionStatus status = await connection.OpenAsync();
            addLog($"AppServiceConnectionStatus: {status}");
            if (status != AppServiceConnectionStatus.Success)
            {
                Application.Exit();
            }
            connection.ServiceClosed += Connection_ServiceClosed;
            AppServiceResponse response = await connection.SendMessageAsync(commandValueSet);
            return response.Message["result"].ToString();
        }

        private void Connection_ServiceClosed(AppServiceConnection sender, AppServiceClosedEventArgs args)
        {
            addLog("Connection_ServiceClosed()");

        }

        public void addLog(string message)
        {
            try
            {
                Logger.Instance.addLog("Tapi", message);

            }
            catch (Exception e)
            {
                Console.WriteLine("omer:" + e);
            }
        }

    }
}
