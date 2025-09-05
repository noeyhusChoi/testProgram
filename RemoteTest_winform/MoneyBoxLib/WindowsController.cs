using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MoneyBoxLib
{
    internal struct LUID
    {
        public int LowPart;
        public int HighPart;
    }
    internal struct LUID_AND_ATTRIBUTES
    {
        public LUID pLuid;

        public int Attributes;
    }
    internal struct TOKEN_PRIVILEGES
    {
        public int PrivilegeCount;
        public LUID_AND_ATTRIBUTES Privileges;
    }
    public enum RestartOptions
    {
        LogOff = 0,
        PowerOff = 8,
        Reboot = 2,
        ShutDown = 1,
        Suspend = -1,
        Hibernate = -2
    }
    public class PrivilegeException : Exception
    {
        public PrivilegeException()
        {
        }

        public PrivilegeException(string message)
            : base(message)
        {
        }
    }

    public class WindowsController
    {
        private const int TOKEN_ADJUST_PRIVILEGES = 32;

        private const int TOKEN_QUERY = 8;

        private const int SE_PRIVILEGE_ENABLED = 2;

        private const int FORMAT_MESSAGE_FROM_SYSTEM = 4096;

        private const int EWX_FORCE = 4;

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, EntryPoint = "LoadLibraryA")]
        private static extern IntPtr LoadLibrary(string lpLibFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern int FreeLibrary(IntPtr hLibModule);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [DllImport("powrprof.dll", CharSet = CharSet.Ansi)]
        private static extern int SetSuspendState(int Hibernate, int ForceCritical, int DisableWakeEvent);

        [DllImport("advapi32.dll", CharSet = CharSet.Ansi)]
        private static extern int OpenProcessToken(IntPtr ProcessHandle, int DesiredAccess, ref IntPtr TokenHandle);

        [DllImport("advapi32.dll", CharSet = CharSet.Ansi, EntryPoint = "LookupPrivilegeValueA")]
        private static extern int LookupPrivilegeValue(string lpSystemName, string lpName, ref LUID lpLuid);

        [DllImport("advapi32.dll", CharSet = CharSet.Ansi)]
        private static extern int AdjustTokenPrivileges(IntPtr TokenHandle, int DisableAllPrivileges, ref TOKEN_PRIVILEGES NewState, int BufferLength, ref TOKEN_PRIVILEGES PreviousState, ref int ReturnLength);

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern int ExitWindowsEx(int uFlags, int dwReserved);

        [DllImport("user32.dll", CharSet = CharSet.Ansi, EntryPoint = "FormatMessageA")]
        private static extern int FormatMessage(int dwFlags, IntPtr lpSource, int dwMessageId, int dwLanguageId, StringBuilder lpBuffer, int nSize, int Arguments);

        public static void ExitWindows(RestartOptions how, bool force)
        {
            switch (how)
            {
                case RestartOptions.Suspend:
                    SuspendSystem(hibernate: false, force);
                    break;
                case RestartOptions.Hibernate:
                    SuspendSystem(hibernate: true, force);
                    break;
                default:
                    ExitWindows((int)how, force);
                    break;
            }
        }

        protected static void ExitWindows(int how, bool force)
        {
            EnableToken("SeShutdownPrivilege");
            if (force)
            {
                how |= 4;
            }

            if (ExitWindowsEx(how, 0) == 0)
            {
                throw new PrivilegeException(FormatError(Marshal.GetLastWin32Error()));
            }
        }

        protected static void EnableToken(string privilege)
        {
            if (CheckEntryPoint("advapi32.dll", "AdjustTokenPrivileges"))
            {
                IntPtr TokenHandle = IntPtr.Zero;
                LUID lpLuid = default(LUID);
                TOKEN_PRIVILEGES PreviousState = default(TOKEN_PRIVILEGES);
                if (OpenProcessToken(Process.GetCurrentProcess().Handle, 40, ref TokenHandle) == 0)
                {
                    throw new PrivilegeException(FormatError(Marshal.GetLastWin32Error()));
                }

                if (LookupPrivilegeValue("", privilege, ref lpLuid) == 0)
                {
                    throw new PrivilegeException(FormatError(Marshal.GetLastWin32Error()));
                }

                TOKEN_PRIVILEGES NewState = default(TOKEN_PRIVILEGES);
                NewState.PrivilegeCount = 1;
                NewState.Privileges.Attributes = 2;
                NewState.Privileges.pLuid = lpLuid;
                int ReturnLength = 4;
                if (AdjustTokenPrivileges(TokenHandle, 0, ref NewState, 4 + 12 * NewState.PrivilegeCount, ref PreviousState, ref ReturnLength) == 0)
                {
                    throw new PrivilegeException(FormatError(Marshal.GetLastWin32Error()));
                }
            }
        }

        protected static void SuspendSystem(bool hibernate, bool force)
        {
            if (!CheckEntryPoint("powrprof.dll", "SetSuspendState"))
            {
                throw new PlatformNotSupportedException("The SetSuspendState method is not supported on this system!");
            }

            SetSuspendState(hibernate ? 1 : 0, force ? 1 : 0, 0);
        }

        protected static bool CheckEntryPoint(string library, string method)
        {
            IntPtr intPtr = LoadLibrary(library);
            if (!intPtr.Equals(IntPtr.Zero))
            {
                if (!GetProcAddress(intPtr, method).Equals(IntPtr.Zero))
                {
                    FreeLibrary(intPtr);
                    return true;
                }

                FreeLibrary(intPtr);
            }

            return false;
        }

        protected static string FormatError(int number)
        {
            StringBuilder stringBuilder = new StringBuilder(255);
            FormatMessage(4096, IntPtr.Zero, number, 0, stringBuilder, stringBuilder.Capacity, 0);
            return stringBuilder.ToString();
        }
    }
}
