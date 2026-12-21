using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace JamKit.DI.CodeGen
{
    public static class ILPPLogger
    {
        private const string LOG_PATH = "/home/xexo/JamKit/ILPP_LOG.log";
        private static int indentLevel;

        public static int IndentLevel
        {
            get => indentLevel;
            set => indentLevel = value < 0 ? 0 : value;
        }

        public static void LogSeparator(string title, char character = '-', int maxLength = 100)
        {
            int lineSize = title.Length > maxLength ? title.Length + 2 : maxLength;
            int midLineCharSize = (lineSize - title.Length - 2) / 2;
            string charLine = new string(character,lineSize);
            string midCharLine = new string(character, midLineCharSize);
            string titleLine = $"{midCharLine} {title} {midCharLine}";
            File.AppendAllText(LOG_PATH, $"\n{charLine}\n{titleLine}\n{charLine}\n");
        }
        
        public static void Log(string message)
        {
            // // string directory = Path.GetDirectoryName(logPath);
            // // Directory.CreateDirectory(directory);
            // // if (!Directory.Exists(directory))
            // // {
            // //     Debug.Log(directory);
            // // }
            File.AppendAllText(LOG_PATH, $"{DateTime.Now.ToString("yy-MM-dd")}: {new string('\t', indentLevel)}{message}\n");
        }
    }
}
