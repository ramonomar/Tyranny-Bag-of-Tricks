using BepInEx.Logging;
using System;
using System.Collections.Generic;

namespace BagOfTricks.Debug
{
    internal static class Log
    {
        internal struct Entry
        {
            public string Time;
            public string Text;
            public LogLevel Level;
        }

        public static ManualLogSource Source;
        public static readonly List<Entry> History = new List<Entry>();
        private const int Limit = 100;

        public static void Info(string text) => Write(LogLevel.Info, text);
        public static void Warn(string text) => Write(LogLevel.Warning, text);
        public static void Error(string text, Exception error) => Write(LogLevel.Error, text, error);

        private static void Write(LogLevel level, string text, Exception error = null)
        {
            Source?.Log(level, error == null ? text : text + Environment.NewLine + error);
            if (History.Count >= Limit)
                History.RemoveAt(0);
            History.Add(new Entry { Time = DateTime.Now.ToString("HH:mm:ss"), Text = text, Level = level });
        }
    }
}
