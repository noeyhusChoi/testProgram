using RemoteTest_winform.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RemoteTest_winform
{
    internal static class NativeBootstrap
    {
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        public static void EnsureLoaded()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "HW_API.dll");
            IntPtr h = LoadLibrary(path);
            if (h == IntPtr.Zero)
            {
                var err = Marshal.GetLastWin32Error(); // ← 요 숫자 중요!
                throw new Win32Exception(err, $"HW_API.dll LoadLibrary 실패({err}): {path}");
            }
        }
    }
    internal static class Program
    {
        /// <summary>
        /// 해당 애플리케이션의 주 진입점입니다.
        /// </summary>
        [STAThread]
        static void Main()
        {
            NativeBootstrap.EnsureLoaded(); // <-- 여기!

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new xlsx2xaml());
        }
    }
}
