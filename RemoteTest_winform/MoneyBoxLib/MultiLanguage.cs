using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MoneyBoxLib
{
    public class MultiLanguage
    {
        private readonly IniFile m_iniDefault = null;
        private readonly IniFile m_iniSelect = null;

        public MultiLanguage(string szPath, string szLang)
        {
            if (Directory.Exists(szPath))
            {
                string szIniPath = szPath + "\\Language\\" + szLang + ".ini";
                if (File.Exists(szIniPath))
                    m_iniSelect  = new IniFile(szIniPath);

                szIniPath = szPath + "\\Language\\ENG.ini";
                if (File.Exists(szIniPath))
                    m_iniDefault = new IniFile(szIniPath);
            }
        }

        public string ReadString(string Key)
        {
            if (m_iniSelect != null)
            {
                if (m_iniSelect.ReadString("String", Key, Result: out string szResult) == true)
                    return szResult;
            }

            if (m_iniDefault != null)
            {
                if (m_iniDefault.ReadString("String", Key, Result: out string szResult) == true)
                    return szResult;
            }

            return "";
        }
    }
}
