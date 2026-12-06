using System;
using System.Collections.Generic;
using UnityEngine;

namespace YuHy.GameSdk
{
    public static class GLog
    {
        public const string Tag = "[GameSdk] ";
        private const int Capacity = 200;

        private static readonly object Gate = new object();
        private static readonly Queue<string> RecentLines = new Queue<string>(Capacity);

        public static SdkLogLevel Level = SdkLogLevel.Info;

        public static event Action<SdkLogLevel, string> Logged;

        public static string[] Recent
        {
            get
            {
                lock (Gate) return RecentLines.ToArray();
            }
        }

        public static void Verbose(string message) => Write(SdkLogLevel.Verbose, message);
        public static void Info(string message) => Write(SdkLogLevel.Info, message);
        public static void Warning(string message) => Write(SdkLogLevel.Warning, message);
        public static void Error(string message) => Write(SdkLogLevel.Error, message);

        public static void Exception(Exception exception)
        {
            if (exception == null) return;
            Write(SdkLogLevel.Error, exception.GetType().Name + ": " + exception.Message);
            Debug.LogException(exception);
        }

        private static void Write(SdkLogLevel level, string message)
        {
            if (level < Level) return;
            string line = Tag + message;
            lock (Gate)
            {
                if (RecentLines.Count >= Capacity) RecentLines.Dequeue();
                RecentLines.Enqueue(DateTime.Now.ToString("HH:mm:ss ") + level.ToString()[0] + " " + message);
            }

            switch (level)
            {
                case SdkLogLevel.Warning: Debug.LogWarning(line); break;
                case SdkLogLevel.Error: Debug.LogError(line); break;
                default: Debug.Log(line); break;
            }

            Logged?.Invoke(level, message);
        }
    }
}
