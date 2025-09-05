using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MoneyBoxLib
{
    public class WindowClass
    {
        internal struct SeqRect
        {
            internal int left;

            internal int top;

            internal int right;

            internal int bottom;
        }

        private enum SoundFlags
        {
            SND_SYNC = 0,
            SND_ASYNC = 1,
            SND_NODEFAULT = 2,
            SND_MEMORY = 4,
            SND_LOOP = 8,
            SND_NOSTOP = 0x10,
            SND_NOWAIT = 0x2000,
            SND_ALIAS = 0x10000,
            SND_ALIAS_ID = 1114112,
            SND_FILENAME = 0x20000,
            SND_RESOURCE = 262148,
            SND_PURGE = 0x40
        }

        private delegate bool EnumWinCallBack(int hwnd, int lParam);

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        private const int SW_HIDE = 0;

        private const int SW_SHOW = 5;

        private const int GWL_STYLE = -16;

        private const int WS_CAPTION = 12582912;

        private const int WS_MAXIMIZEBOX = 65536;

        private const uint SWP_FRAMECHANGED = 32u;

        private const uint SWP_NOZORDER = 4u;

        private const string TaskBar = "Shell_TrayWnd";

        private const string ClassNameDesktop = "Progman";

        private const string WindowNameDesktop = "Program Manager";

        private static Mutex mutex;

        private const int SW_RESTORE = 9;

        private static string sTitle;

        private static int windowHandle;

        [DllImport("user32.Dll")]
        private static extern int EnumWindows(EnumWinCallBack callBackFunc, int lParam);

        [DllImport("User32.Dll")]
        private static extern void GetWindowText(int hWnd, StringBuilder str, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out SeqRect rect);

        [DllImport("User32", CharSet = CharSet.Auto)]
        private static extern int GetWindowLong(IntPtr hWnd, int Index);

        [DllImport("User32", CharSet = CharSet.Auto)]
        private static extern int SetWindowLong(IntPtr hWnd, int Index, int Value);

        [DllImport("User32", ExactSpelling = true)]
        private static extern int SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern int FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern int ShowWindow(int hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern int EnableWindow(int hWnd, int fEnable);

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        private static extern int PlaySound(string pszSound, int hmod, int falgs);

        public static bool Single_Run(Form frm)
        {
            if (IsAlreadyRunning())
            {
                sTitle = frm.Text;
                EnumWindows(EnumWindowCallBack, 0);
                return false;
            }

            Application.Run(frm);
            return true;
        }

        public static bool Single_Run()
        {
            if (IsAlreadyRunning())
            {
                return false;
            }

            return true;
        }

        public static void TitleBar_Hide(Form HForm)
        {
            GetWindowRect(HForm.Handle, out var rect);
            int windowLong = GetWindowLong(HForm.Handle, -16);
            HForm.Tag = HForm.Text;
            windowLong &= -65537;
            windowLong &= -12582913;
            SetWindowLong(HForm.Handle, -16, windowLong);
            SetWindowPos(HForm.Handle, (IntPtr)0, rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top, 36u);
            HForm.Refresh();
        }

        public static void DeskTask_Hide()
        {
            EnableStartBar(bEnable: false);
            ShowStartBar(bVisible: false);
            EnableDesktop(bEnable: false);
            ShowDesktop(bVisible: false);
        }

        public static void DeskTask_Show()
        {
            EnableStartBar(bEnable: true);
            ShowStartBar(bVisible: true);
            EnableDesktop(bEnable: true);
            ShowDesktop(bVisible: true);
        }

        public static void Computer_Shutdown(int TaiKyung)
        {
            Application.Exit();
            switch (TaiKyung)
            {
                case 0:
                    WindowsController.ExitWindows(RestartOptions.PowerOff, force: false);
                    break;
                case 1:
                    WindowsController.ExitWindows(RestartOptions.Reboot, force: false);
                    break;
            }
        }

        public static void SetExternalPos(string ClassName, string WindowName, int x, int y)
        {
            IntPtr intPtr = (IntPtr)FindWindow(ClassName, WindowName);
            long num = DateTime.Now.Ticks / 10000;
            while (intPtr == IntPtr.Zero)
            {
                Thread.Sleep(500);
                intPtr = (IntPtr)FindWindow(ClassName, WindowName);
                if (DateTime.Now.Ticks / 10000 - num > 5000)
                {
                    return;
                }
            }

            SetWindowPos(intPtr, HWND_TOPMOST, x, y, 0, 0, 1u);
        }

        private static void Show(string ClassName, string WindowName, bool bVisible)
        {
            int hWnd = FindWindow(ClassName, WindowName);
            if (bVisible)
            {
                ShowWindow(hWnd, 5);
            }
            else
            {
                ShowWindow(hWnd, 0);
            }
        }

        private static void Enable(string ClassName, string WindowName, bool bEnable)
        {
            int hWnd = FindWindow(ClassName, WindowName);
            if (bEnable)
            {
                EnableWindow(hWnd, 1);
            }
            else
            {
                EnableWindow(hWnd, 0);
            }
        }

        private static void ShowDesktop(bool bVisible)
        {
            Show("Progman", "Program Manager", bVisible);
        }

        private static void EnableDesktop(bool bEnable)
        {
            Enable("Progman", "Program Manager", bEnable);
        }

        private static void ShowStartBar(bool bVisible)
        {
            Show("Shell_TrayWnd", "", bVisible);
        }

        private static void EnableStartBar(bool bEnable)
        {
            Enable("Shell_TrayWnd", "", bEnable);
        }

        private static bool EnumWindowCallBack(int hwnd, int lParam)
        {
            windowHandle = hwnd;
            StringBuilder stringBuilder = new StringBuilder(256);
            GetWindowText(windowHandle, stringBuilder, stringBuilder.Capacity);
            if (stringBuilder.ToString() == sTitle)
            {
                ShowWindow(windowHandle, 9);
                SetForegroundWindow((IntPtr)windowHandle);
                return false;
            }

            return true;
        }

        private static bool IsAlreadyRunning()
        {
            string name = new FileInfo(Assembly.GetExecutingAssembly().Location).Name;
            mutex = new Mutex(initiallyOwned: true, name);
            if (mutex.WaitOne(0, exitContext: false))
            {
                return false;
            }

            return true;
        }
    }
}
