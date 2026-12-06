using System;
using System.Collections.Concurrent;
using System.Threading;

namespace YuHy.GameSdk
{
    public static class MainThread
    {
        private static readonly ConcurrentQueue<Action> Queue = new ConcurrentQueue<Action>();
        private static int mainThreadId = -1;

        public static bool IsMainThread => Thread.CurrentThread.ManagedThreadId == mainThreadId;

        internal static void Capture() => mainThreadId = Thread.CurrentThread.ManagedThreadId;

        public static void Post(Action action)
        {
            if (action != null) Queue.Enqueue(action);
        }

        public static void Run(Action action)
        {
            if (action == null) return;
            if (IsMainThread) action();
            else Queue.Enqueue(action);
        }

        internal static void Drain()
        {
            while (Queue.TryDequeue(out Action action))
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    GLog.Exception(e);
                }
            }
        }
    }
}
