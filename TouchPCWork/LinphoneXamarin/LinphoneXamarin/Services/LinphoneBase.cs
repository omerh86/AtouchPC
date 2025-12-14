using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Linphone;
using LinphoneXamarin.Entities;
using LinphoneXamarin.Util;
using Windows.ApplicationModel.Core;
using Windows.System.Threading;
using Windows.UI.Core;
using Xamarin.Essentials;

namespace LinphoneXamarin.Services
{
    class LinphoneBase
    {

        public Core linphoneCore { get; set; }
        public int iterationPeriodMilli { get; set; }

        Thread iterateforground;

        private static LinphoneBase instance = null;
#if ANDROID
        global::Android.App.Activity activity;
#endif


        private static readonly object padlock = new object();

        public static LinphoneBase Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new LinphoneBase();
                    }
                    return instance;
                }
            }
        }

        public object AndroidContext { get; private set; }

        public LinphoneBase()
        {
            iterationPeriodMilli = 100;
            linphoneCore = Factory.Instance.CreateCore("Assets/linphonerc_default", "Assets/linphonerc_default", IntPtr.Zero);
            linphoneCore.UsePreviewWindow(true);
            linphoneCore.VerifyServerCertificates(false);
            linphoneCore.VerifyServerCn(false);
            linphoneCore.NetworkReachable = true;

            logger(MyFileSystem.Instance.loadSettings());
            NatPolicy linphoneNatPolicy = linphoneCore.NatPolicy;
            linphoneNatPolicy.IceEnabled = false;
            linphoneNatPolicy.StunEnabled = false;
            linphoneNatPolicy.TurnEnabled = false;
            linphoneNatPolicy.UpnpEnabled = false;
            linphoneCore.UseRfc2833ForDtmf = true;
            linphoneCore.UseInfoForDtmf = false;
           // linphoneCore.VideoDisplayEnabled = false;
           // linphoneCore.VideoCaptureEnabled = false;
            linphoneCore.RingDuringIncomingEarlyMedia = false;
            linphoneCore.NatPolicy = linphoneNatPolicy;
            linphoneCore.IncTimeout = 120;
            linphoneCore.VideoActivationPolicy.AutomaticallyInitiate = false;
            linphoneCore.VideoActivationPolicy.AutomaticallyAccept = false;
            linphoneCore.SetUserAgent(SharedData.Instance.USER_AGENT, null);

            // setDefaultCodecs();

            linphoneCore.Config.SetInt("net", "enable_nat_helper", 0);
            linphoneCore.Config.SetInt("sip", "use_rport", 0);
            linphoneCore.Config.SetInt("sip", "only_one_codec", 1);
            linphoneCore.Config.SetInt("sip", "store_ha1_passwd", 0);
            linphoneCore.Config.SetInt("sip", "refresh_generic_subscribe", 1);
            linphoneCore.Config.SetInt("sip", "keep_srtp_keys", 1);
            linphoneCore.Config.SetInt("rtp", "rtp_no_xmit_on_audio_mute", 0);
            linphoneCore.NortpTimeout = 3600;
            linphoneCore.AvpfMode = AVPFMode.Default;
            linphoneCore.AutoIterateEnabled = true;
            // close CallErrorTone

            var reasons = Enum.GetValues(typeof(Reason)).Cast<Reason>();
            foreach (Reason reason in reasons)
                linphoneCore.SetCallErrorTone(reason, null);

            // close ToneId
            var toneIds = Enum.GetValues(typeof(ToneID)).Cast<ToneID>();
            foreach (ToneID toneId in toneIds)
                linphoneCore.SetTone(toneId, null);

            setAudioCodec();
        }

        public void setAudioCodec()
        {
            // linphoneCore.AudioPayloadTypes = linphoneCore.AudioPayloadTypes.Reverse();
            var codecs = linphoneCore.AudioPayloadTypes.GetEnumerator();
            while (codecs.MoveNext())
            {
                if (codecs.Current.MimeType == "GSM")
                    codecs.Current.Number = -1;
                addLog($"codec: {codecs.Current.Description}, is enabled: {codecs.Current.Enabled()}, type: {codecs.Current.MimeType}, number: {codecs.Current.Number}, RecvFmtp: {codecs.Current.RecvFmtp}, SendFmtp: {codecs.Current.SendFmtp}");
            }
        }

        public void printVideoCodecs()
        {
            var codecs = linphoneCore.VideoPayloadTypes.GetEnumerator();
            while (codecs.MoveNext())
            {
                addLog($"codec: {codecs.Current.Description}, is enabled: {codecs.Current.Enabled()}, type: {codecs.Current.MimeType}, number: {codecs.Current.Number}, RecvFmtp: {codecs.Current.RecvFmtp}, SendFmtp: {codecs.Current.SendFmtp}");
            }
        }


        public void logger(MySettings settings)
        {

            Core.ResetLogCollection();
            Core.SetLogCollectionPath(MyFileSystem.Instance.ANX_LOG_PATH);
            Core.EnableLogCollection(LogCollectionState.Enabled);
            LoggingService.Instance.LogLevel = LogLevel.Debug;
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "Linphone_Base");
            Console.WriteLine("omer:252 " + message);
        }

        public void test()
        {
            TimeSpan period = TimeSpan.FromMilliseconds(iterationPeriodMilli);
            ThreadPoolTimer.CreatePeriodicTimer((source) =>
            {
                CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.High,
               () =>
               {
                   linphoneCore.Iterate();
               });

                //MainThread.BeginInvokeOnMainThread(() =>
                //{
                //    linphoneCore.Iterate();
                //});
            }, period);
        }


        public void startForgroundItreation()
        {

            addLog("startForgroundItreation1");
            if (iterateforground == null || !iterateforground.IsAlive)
            {
                addLog("startForgroundItreation2");
                linphoneCore.Start();
                iterateforground = new Thread(test);
                //iterateforground = new Thread(doForgroundLinphoneIteration);
                iterateforground.Start();
                //iterateforground.IsBackground = false;
            }

        }
    }

}

