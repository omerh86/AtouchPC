using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Windows.Storage;

namespace HotKeyWindow
{
    class Logger
    {
        private static Logger instance = null;
        private static readonly object padlock = new object();

        public readonly string LOGS_PATH = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public readonly string ANX_LOG_PATH = ApplicationData.Current.LocalFolder.Path + "\\AeonixTouchLogs";
        public readonly string HOTKEY_FILE_NAME = "hotKey.log";


        private Object fileLock = new Object();
        public static Logger Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new Logger();
                    }
                    return instance;
                }
            }
        }

        public void addLog(string tag, string message)
        {
            try
            {
                handleAnxTouchLogFile("INFO", tag, message, null);
            }
            catch (Exception e)
            {
                Console.WriteLine("omer:" + e);
            }

        }


        private void handleAnxTouchLogFile(string logLevel, string threadName, string message, string exception)
        {

            //The implemetation of anxTouch.log - all the current rows are written to anxTouch, when the log is full (go to MAX_LOG_SIZE)
            //the log will replace the anxTouch_previous.log and anxTouch.log will be clread and start written to it from the begining of the file
            string currentFileName = Path.Combine(ANX_LOG_PATH, HOTKEY_FILE_NAME);
            DateTime currentTime = DateTime.Now;

            //In order to able view the anxTouch.log with chainsaw the line format should be 
            //logLevel | 2018-08-16 09:39:43,067 | Thread name | Component (NDC) | class name | message
            string str = logLevel.ToUpper() + " | " + currentTime.ToString("yyyy-MM-dd HH:mm:ss,fff") + " | " + threadName + " |  |  | " + message + ((exception != null) ? exception : "");

            if (Directory.Exists(ANX_LOG_PATH) == false)
                Directory.CreateDirectory(ANX_LOG_PATH);

            if (File.Exists(currentFileName))
                File.AppendAllText(currentFileName, str + "\n\r");
            else
                File.WriteAllText(currentFileName, str + "\n\r");

        }
    }
}
