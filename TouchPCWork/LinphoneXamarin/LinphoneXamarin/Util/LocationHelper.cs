using Linphone;
using LinphoneXamarin.Services;
using Plugin.Messaging;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Windows.Devices.Geolocation;
using Windows.Devices.WiFi;
using Windows.Networking.Connectivity;

using Xamarin.Essentials;
using Xamarin.Forms;
using static LinphoneXamarin.Util.LocationHelper;

namespace LinphoneXamarin.Util
{
    class LocationHelper
    {
        public static async Task<Locator> getCurrentLocationAsync()
        {
            try
            {
                Geolocator geolocator = new Geolocator();
                geolocator.AllowFallbackToConsentlessPositions();

                Geoposition location = await geolocator.GetGeopositionAsync(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(3));
                if (location != null)
                {
                    return new Locator(location.Coordinate.Point.Position.Latitude,
                        location.Coordinate.Point.Position.Longitude, -1);
                }

            }
            catch (Exception e)
            {
                MyFileSystem.Instance.writeDebug(e.ToString(), "getCurrentLocationAsync");
            }
            return new Locator(-1, -1, -1);
        }

        public static async Task<EmergencyLocator> getCurrentEmergencyLocationAsync()
        {
            MyFileSystem.Instance.writeDebug("start getCurrentEmergencyLocationAsync", "LocationHelper");
            EmergencyLocator emergencyLocator;
            var b = await getBestWifiSignalAsync();
            var location = await getCurrentLocationAsync();
            emergencyLocator = new EmergencyLocator(location.lat, location.lon, -1, b, GetIPAddresses(), canMakeCellularCalls());
            try
            {
                Geolocator geolocator = new Geolocator();
                geolocator.AllowFallbackToConsentlessPositions();

                Geoposition pos = await geolocator.GetGeopositionAsync(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(3));
                emergencyLocator.lat = pos.Coordinate.Point.Position.Latitude;
                emergencyLocator.lon = pos.Coordinate.Point.Position.Longitude;
            }
            catch (Exception e)
            {
                MyFileSystem.Instance.writeDebug(e.ToString(), "getCurrentLocationAsync");
            }
            MyFileSystem.Instance.writeDebug("finish getCurrentLocationAsync", "getCurrentLocationAsync");
            return emergencyLocator;
        }

        public static async void LocationPermissionHandlerAsync()
        {
            var accessStatus = await Geolocator.RequestAccessAsync();
            switch (accessStatus)
            {

                case GeolocationAccessStatus.Denied:
                case GeolocationAccessStatus.Unspecified:
                    MyFileSystem.Instance.writeDebug("Access to location is denied.", "getCurrentLocationAsync2");
                    bool answer = await ((App)App.Current).MainPage.DisplayAlert("Cannot Access Location Information", "Location information is required for emergency calls, please enable Aeonix Touch access to the location information.", (string)Application.Current.Resources["openSettings"], (string)Application.Current.Resources["cancel"]);
                    if (answer)
                        Launcher.TryOpenAsync(new Uri("ms-settings:privacy-location"));
                    break;

            }
        }

        private static async Task<string[]> getBestWifiSignalAsync()
        {
            string[] bssid = new string[3];
            try
            {
                var result = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(WiFiAdapter.GetDeviceSelector());
                if (result.Count >= 1)
                {
                    var firstAdapter = await WiFiAdapter.FromIdAsync(result[0].Id);
                    if (firstAdapter.NetworkAdapter.GetConnectedProfileAsync() != null)
                    {
                        await firstAdapter.ScanAsync();

                        var AvailableNetworks = firstAdapter.NetworkReport.AvailableNetworks;
                        var tempAvailableNetworks = new List<WiFiAvailableNetwork>();
                        foreach (var network in AvailableNetworks)
                            tempAvailableNetworks.Add(network);

                        // MyFileSystem.Instance.writeDebug($"ssid: {network.Ssid}, bssid: {network.Bssid}, NetworkRssiInDecibelMilliwatts: {network.NetworkRssiInDecibelMilliwatts }, signal: {network.SignalBars}", "getBestWifiSignal");
                        tempAvailableNetworks.Sort(delegate (WiFiAvailableNetwork x, WiFiAvailableNetwork y)
                        {
                            return (x.SignalBars.CompareTo(y.SignalBars)) * -1;
                        });
                        for (var i = 0; i < 3; i++)
                        {
                            if (tempAvailableNetworks.Count > i)
                            {
                                MyFileSystem.Instance.writeDebug($"wifi name: {tempAvailableNetworks[i].Ssid}, wifi bssid: {tempAvailableNetworks[i].Bssid}, signal: {tempAvailableNetworks[i].SignalBars}", "getBestWifiSignal");
                                bssid[i] = tempAvailableNetworks[i].Bssid;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                MyFileSystem.Instance.writeDebug($"{e.ToString()}", "getBestWifiSignal");
            }
            return bssid;
        }

        public static void addLocationHeaders(CallParams cp, EmergencyLocator emergencyLocator)
        {
            try
            {
                var location = $"<lat={emergencyLocator.lat} lon={emergencyLocator.lon}>";
                cp.AddCustomHeader("Geolocation", location);
                var bssid = "";
                foreach (var b in emergencyLocator.bssid)
                    bssid += $"{b};";
                cp.AddCustomHeader("WifiBsSid", bssid);
                var ips = "";
                foreach (var i in emergencyLocator.IpNetworkList)
                    ips += $"{i};";
                cp.AddCustomHeader("IpNetworkList", ips);

                cp.AddCustomHeader("CanRedirectToCellular", emergencyLocator.CanRedirectToCellular.ToString());
                cp.AddCustomHeader("IsEmergencyCall", "true");
            }
            catch (Exception e)
            {
                MyFileSystem.Instance.writeDebug($"{e.ToString()}", "getBestWifiSignal");
            }
        }

        public static bool IsEmergencyCall(string address)
        {
            if (SharedData.Instance.emergencyNumbers == null)
                return false;

            return SharedData.Instance.emergencyNumbers.FindIndex(i => i.Equals(address)) > -1;
        }

        private static string[] GetIPAddresses()
        {
            var addresses = Dns.GetHostAddresses(Dns.GetHostName());
            MyFileSystem.Instance.writeDebug($"{Dns.GetHostName()}", "GetIPAddresses");
            var result = new List<string>();
            foreach (IPAddress a in addresses)
            {
                if (a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    result.Add(a.ToString());

            }
            return result.ToArray();
        }

        private static bool canMakeCellularCalls()
        {
            return false;
        }

        public class Locator
        {
            public double lat, lon, accuracy;


            public Locator(double lat, double lon, double acc)
            {
                this.accuracy = Math.Round(acc);
                this.lat = Math.Round(lat, 3);
                this.lon = Math.Round(lon, 3);
            }
        }

        public class EmergencyLocator : Locator
        {
            public string[] bssid;
            public string[] IpNetworkList;
            public bool CanRedirectToCellular;

            public EmergencyLocator(double lat, double lon, double acc, string[] bssid, string[] IpNetworkList, bool CanRedirectToCellular) : base(lat, lon, acc)
            {
                this.bssid = bssid;
                this.IpNetworkList = IpNetworkList;
                this.CanRedirectToCellular = CanRedirectToCellular;
            }
        }
    }
}
