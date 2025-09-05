using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MoneyBoxLib
{
    public class TempLanguage
    {
        private readonly IniFile m_iniTemp = null;

        public TempLanguage(string szPath, string szLang)
        {
            if (Directory.Exists(szPath))
            {
                string szIniPath = szPath + "/Language/" + szLang + ".ini";
                if (File.Exists(szIniPath))
                    m_iniTemp  = new IniFile(szIniPath);
            }
        }

        public string ReadString(string Key)
        {
            if (m_iniTemp != null)
            {
                if (m_iniTemp.ReadString("String", Key, Result: out string szResult) == true)
                    return szResult;
            }

            return "";
        }
    }
}
