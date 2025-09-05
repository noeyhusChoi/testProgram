using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using log4net;
using log4net.Config;

namespace MoneyBoxLib
{
    public enum LogLevel
    {
        TRACE,
        DEBUG,
        INFO,
        WARN,
        ERROR,
        FATAL
    }

    public class Log
    {
        private static readonly ILog log;

        static Log()
        {
            XmlConfigurator.Configure(new FileInfo("log4net.Config"));

            log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
        }

        public static void Write(LogLevel logLevel, string szMsg)
        {
            switch (logLevel)
            {
                case LogLevel.TRACE:
                    Console.WriteLine(szMsg);                  
                    break;
                case LogLevel.DEBUG:
                    log.Debug((object)szMsg);
                    break;
                case LogLevel.INFO:
                    log.Info((object)szMsg);
                    break;
                case LogLevel.WARN:
                    log.Warn((object)szMsg);
                    break;
                case LogLevel.ERROR:
                    log.Error((object)szMsg);
                    break;
                case LogLevel.FATAL:
                    log.Fatal((object)szMsg);
                    break;
            }
        }

        public static void Write(LogLevel logLevel, string szTitle1, string szMsg)
        {
            Write(logLevel, szTitle1 + " : " + szMsg);
        }

        public static void Write(LogLevel logLevel, string szTitle1, string szTitle2, string szMsg)
        {
            string szText = szTitle1 + ":" + szTitle2;
            Write(logLevel, szText + " : " + szMsg);
        }

        public static void Write(LogLevel logLevel, string szTitle1, string szTitle2, string szTitle3, string szMsg)
        {
            string szText = szTitle1 + ":" + szTitle2 + ":" + szTitle3;
            Write(logLevel, szText + " : " + szMsg);
        }
    }
}
