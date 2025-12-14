using HotkeyWindow;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotKeyWindow
{
   public class MySettings
    {
        public HotKey answerKey { set; get; }
        public HotKey endKey { set; get; }
        public HotKey callKey { set; get; }
        public bool isTapiEnabled { set; get; }
        public bool isHiddenMode { set; get; }
    }
}
