using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web;

namespace KSM.Presentation.Models
{
    public static class LogWriter
    {
        private static string filePath = string.Empty;
        public static void LogWrite(string logMessage)
        {
            //m_exePath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            filePath = AppDomain.CurrentDomain.GetData("DataDirectory").ToString();

            if (!File.Exists(filePath + "\\" + "log.txt"))
                File.Create(filePath + "\\" + "log.txt");

            try
            {
                using (var file = new StreamWriter(filePath + "log.txt", true))
                {
                    file.WriteLine(logMessage);
                    file.Close();
                }
            }
            catch (Exception ex)
            {
                //Console.WriteLine(ex.Message);
            }

        }

        private static void AppendLog(string logMessage, TextWriter txtWriter)
        {
            try
            {
                txtWriter.Write("\r\nLog Entry : ");
                txtWriter.WriteLine("{0} {1}", DateTime.Now.ToLongTimeString(), DateTime.Now.ToLongDateString());
                txtWriter.WriteLine("  :");
                txtWriter.WriteLine("  :{0}", logMessage);
                txtWriter.WriteLine("-------------------------------");
            }
            catch (Exception ex)
            {
            }
        }
    }
}