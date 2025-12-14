using System;
using System.Net;
using System.Net.Sockets;
using Linphone;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Util;
using Windows.Networking.Connectivity;

namespace LinphoneXamarin.Services
{

    public sealed class RegistrationService
    {

        private static RegistrationService instance = null;
        private static readonly object padlock = new object();

        private LinphoneRegistrationListener registrationListener;
        private Core LinphoneCore;
        private CoreListener Listener;
        private ProxyConfig proxyConfig;
        private bool isInternetConnected;
        RegistrationService()
        {
            LinphoneCore = LinphoneBase.Instance.linphoneCore;
            Listener = LinphoneCore.Listener;
            Listener.OnRegistrationStateChanged = OnRegistration;
          //  NetworkInformation.NetworkStatusChanged += OnNetworkStatusChange;
        }


        public static RegistrationService Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new RegistrationService();
                    }
                    return instance;
                }
            }
        }


        private async void OnNetworkStatusChange(object sender)
        {
            isInternetConnected = getIsInternetAccessAvailable();
            logMessage($"OnNetworkStatusChange isInternetConnected: {isInternetConnected}");
            LinphoneBase.Instance.linphoneCore.NetworkReachable = isInternetConnected;
        }

        private bool getIsInternetAccessAvailable()
        {
            var n = NetworkInformation.GetInternetConnectionProfile();
            if (n == null)
                return false;

            switch (NetworkInformation.GetInternetConnectionProfile().GetNetworkConnectivityLevel())
            {
                case NetworkConnectivityLevel.InternetAccess:
                    return true;
                default:
                    return false;
            }
        }

        private void OnRegistration(Core lc, ProxyConfig config, RegistrationState state, string message)
        {

            logMessage($"OnRegistrationStatusChanged() address:{config.ServerAddr}, state: {state}, message: {message}");
            if (registrationListener != null)
            {
                if (shouldIgnoreLoginStatus(config)) return;
                registrationListener.onLoginStatusChanged(state, message, config);
            }
        }

        private bool shouldIgnoreLoginStatus(ProxyConfig config)
        {
            try
            {
                if (!config.Equals(proxyConfig))
                {
                    logMessage($"irrelevant proxy config obj, ignoring this event!,  relevant id: {proxyConfig.GetCustomHeader("Call-ID")} while this id: {config.GetCustomHeader("Call-ID")}");
                    return true;
                }
            }

            catch (Exception e)
            {
                logMessage(e.ToString());
                return true;
            }
            return false;
        }

        public void setRegistrationListener(LinphoneRegistrationListener registrationListener)
        {
            this.registrationListener = registrationListener;
        }

        public void RemoveRegistrationListener()
        {
            this.registrationListener = null;
        }


        public void register(string name, string password, string ip, int port, string proxyIP, int proxyPort, TransportType transportType, bool isEndPoint)
        {
            logMessage($"register(): {ip}:{port}");
            logMessage($"rtp is: {LinphoneBase.Instance.linphoneCore.Config.GetInt("rtp", "rtcp_enabled", -1)}");
            proxyConfig = LinphoneCore.CreateProxyConfig();
            proxyConfig.Edit();
            proxyConfig.Expires = 2147483; // 25 days - does not reach MAX_INT when converted to milli-seconds
            var identity = Factory.Instance.CreateAddress("sip:" + name + "@" + ip);
            identity.Username = name;
            identity.Domain = ip;

            identity.Transport = transportType;
            identity.Port = port;

            if (identity.Transport == TransportType.Tcp)
            {
                LinphoneCore.MediaEncryption = MediaEncryption.None;
                LinphoneCore.MediaEncryptionMandatory = false;
                identity.Secure = false;
            }
            else
            {
                LinphoneCore.MediaEncryption = MediaEncryption.SRTP;
                LinphoneCore.MediaEncryptionMandatory = true;
                identity.Secure = true;
            }
            proxyConfig.SetCustomHeader("User-Agent", SharedData.Instance.USER_AGENT);


            proxyConfig.IdentityAddress = identity;
            proxyConfig.ServerAddr = identity.AsString();
            proxyConfig.Route = identity.AsString();

            if (proxyIP != null && proxyIP != "")
            {
                var ingateAddress = "<sip:" + name + "@" + proxyIP + ":" + proxyPort + ";transport=" + identity.Transport.ToString().ToLower() + ">";
                proxyConfig.Route = ingateAddress;
                proxyConfig.ServerAddr = ingateAddress;
            }

            proxyConfig.RegisterEnabled = true;
            proxyConfig.Done();
            LinphoneCore.ClearProxyConfig();
            LinphoneCore.AddProxyConfig(proxyConfig);
            LinphoneCore.DefaultProxyConfig = proxyConfig;

            LinphoneCore.ClearAllAuthInfo();
            var authInfo = Factory.Instance.CreateAuthInfo(name, null, password, null, null, ip);
            LinphoneCore.AddAuthInfo(authInfo);
            LinphoneCore.PrimaryContact = identity.AsStringUriOnly();
            var s = LinphoneCore.PrimaryContact;
            this.refreshConfig();
            LinphoneCore.RefreshRegisters();

        }

        public void unRegister()
        {
            logMessage("unRegister()");
            try
            {
                LinphoneCore.DefaultProxyConfig.Edit();
                LinphoneCore.DefaultProxyConfig.RegisterEnabled = false;
                LinphoneCore.DefaultProxyConfig.Done();
            }
            catch (Exception e)
            {
                logMessage(e.ToString());
            }

            LinphoneCore.ClearProxyConfig();
        }

        public void refreshAuth(CardentialState cardentialState)
        {
            //LinphoneBase.Instance.linphoneCore.ClearAllAuthInfo();
            logMessage("RegistrationService:refreshAuth()");
            LoginInfo l = MyFileSystem.Instance.loadLoginCardential(cardentialState);
            AuthInfo authInfo = Factory.Instance.CreateAuthInfo(l.loginName, null, l.password, null, null, l.sipAdresses[l.favoriteSipAdressIndex].ip);
            LinphoneBase.Instance.linphoneCore.AddAuthInfo(authInfo);
            LinphoneBase.Instance.linphoneCore.RefreshRegisters();
        }

        private void logMessage(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "regis_service");
        }

        private void refreshConfig()
        {
            NatPolicy linphoneNatPolicy = LinphoneCore.NatPolicy;
            linphoneNatPolicy.IceEnabled = false;
            linphoneNatPolicy.StunEnabled = false;
            linphoneNatPolicy.TurnEnabled = false;
            linphoneNatPolicy.UpnpEnabled = false;
            LinphoneCore.NatPolicy = linphoneNatPolicy;
            LinphoneCore.Config.SetInt("net", "enable_nat_helper", 0);
            LinphoneCore.Config.SetInt("sip", "use_rport", 0);
            LinphoneCore.Config.SetInt("sip", "store_ha1_passwd", 0);
            LinphoneCore.Config.SetString("sip", "srtp_crypto_suites", "AES_CM_128_HMAC_SHA1_80, AES_CM_128_HMAC_SHA1_32");
            LinphoneCore.SipTransportTimeout = 5 * 1000;

        }
    }
}
