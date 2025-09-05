using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace MoneyBoxLib
{
    public class IniFile
    {
        private readonly string m_szPath;

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern long WritePrivateProfileString(string section, string key, string val, string filePath);

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder retVal, int size, string filePath);

        public IniFile(string szINIPath)
        {
            m_szPath = szINIPath;
        }

        public void WriteString(string Section, string Key, string Value)
        {
            WritePrivateProfileString(Section, Key, Value, m_szPath);
        }

        public bool ReadString(string Section, string Key, out string Result)
        {
            const int bufferSize = 512;
            StringBuilder buffer = new StringBuilder(bufferSize);
            int result = GetPrivateProfileString(Section, Key, "", buffer, bufferSize, m_szPath);

            if (result > 0)
            {
                Result = buffer.ToString();
                return true;
            }
            else
            {
                Result = "";
                return false;
            }
        }

        public string ReadString(string Section, string Key)
        {
            StringBuilder stringBuilder = new StringBuilder(512);
            GetPrivateProfileString(Section, Key, "", stringBuilder, 512, m_szPath);
            return stringBuilder.ToString();
        }
    }
}
