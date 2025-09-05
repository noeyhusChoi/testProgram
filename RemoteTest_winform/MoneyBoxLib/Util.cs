using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace MoneyBoxLib
{
    public class Util
    {
        const uint ES_CONTINUOUS = 0x80000000;
        const uint ES_SYSTEM_REQUIRED = 0x00000001;
        const uint ES_DISPLAY_REQUIRED = 0x00000002;

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern uint SetThreadExecutionState(uint esFlags);

        public static void SetPreventScreenandSleep(bool bSet)
        {
            if (bSet)
            {
                SetThreadExecutionState(ES_CONTINUOUS | ES_DISPLAY_REQUIRED | ES_SYSTEM_REQUIRED);
            }
            else
            {
                SetThreadExecutionState(ES_CONTINUOUS);
            }
        }

        [DllImport("Sensapi.dll")]
        private static extern int IsNetworkAlive(ref int dwFlags);

        [DllImport("wininet.dll")]
        private static extern bool InternetGetConnectedState(out int Description, int ReservedValue);


        public static string CheckVersion
        {
            get
            {
                try
                {
                    string[] array = (Assembly.GetExecutingAssembly().FullName ?? throw new Exception()).Split(',');
                    for (int i = 0; i < array.Length; i++)
                    {
                        string text = array[i].Trim().ToUpper();
                        if (text.StartsWith("VERSION"))
                        {
                            string[] array2 = text.Split('=');
                            int num = array2[1].LastIndexOf('.');
                            if (num <= 0)
                            {
                                return array2[1];
                            }

                            return array2[1].Substring(0, num);
                        }
                    }
                }
                catch
                {
                }

                return "?.?.?";
            }
        }


        public static string[] FindFilesOfAKind(string path, string extention)
        {
            return Directory.GetFiles(path, extention);
        }

        public static string GetLocalIPAddress()
        {
            IPAddress[] addressList = Dns.GetHostEntry(Dns.GetHostName()).AddressList;
            foreach (IPAddress iPAddress in addressList)
            {
                if (iPAddress.AddressFamily == AddressFamily.InterNetwork)
                {
                    return iPAddress.ToString();
                }
            }

            throw new Exception("No network adapters with an IPv4 address in the system!");
        }

        public static int IsNetConnection()
        {
            int dwFlags = 2;
            return IsNetworkAlive(ref dwFlags);
        }

        public static int IsNetConnection(int type)
        {
            int dwFlags = 1;
            switch (type)
            {
                case 1:
                    dwFlags = 1;
                    break;
                case 2:
                    dwFlags = 2;
                    break;
                case 3:
                    dwFlags = 4;
                    break;
            }

            return IsNetworkAlive(ref dwFlags);
        }

        public static bool IsNetConnectToInternet()
        {
            int Description;
            return InternetGetConnectedState(out Description, 0);
        }

        public static bool CheckNetwork()
        {
            if (!NetworkInterface.GetIsNetworkAvailable())
            {
                return false;
            }

            return true;
        }
    }
}
