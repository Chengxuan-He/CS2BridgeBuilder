using System.Collections.Concurrent;

namespace Colossal.Core
{
    // The game's Action overload registers a one-shot updater.
    internal static class MainThreadDispatcher
    {
        private static readonly ConcurrentQueue<Action> Pending = new();
        internal static bool Unavailable;
        internal static bool Idle => Pending.IsEmpty;

        internal static Guid RegisterUpdater(Action callback)
        {
            if (Unavailable) throw new InvalidOperationException("UI unavailable");
            Pending.Enqueue(callback);
            return Guid.NewGuid();
        }

        internal static void Pump()
        {
            while (Pending.TryDequeue(out var callback)) callback();
        }
    }
}

namespace Colossal.Logging
{
    internal enum Level { Info, Warn, Error }

    internal interface ILog
    {
        ILog SetShowsErrorsInUI(bool enabled);
        bool isLevelEnabled(Level level);
        void Info(object message);
        void Warn(object message);
        void Warn(Exception cause, object message);
        void Internal_WriteStream(object? context, Level level, string text, Exception? cause, TextWriter? output);
    }

    internal static class LogManager
    {
        internal static ILog GetLogger(string name) => name == "unavailable"
            ? throw new IOException("Failed to open logger") : new Sink();
    }

    internal record Entry(Level Level, string Text, Exception? Cause, int ThreadId);

    internal sealed class Sink : ILog
    {
        internal readonly ConcurrentQueue<Entry> Writes = new();
        internal Action<Entry>? BeforeWrite;
        internal bool ShowsUI;
        internal bool Enabled = true;
        internal int Attempts;

        public ILog SetShowsErrorsInUI(bool enabled) { ShowsUI = enabled; return this; }
        public bool isLevelEnabled(Level level) => Enabled;
        public void Info(object message) => Write(Level.Info, (string)message);
        public void Warn(object message) => Write(Level.Warn, (string)message);
        public void Warn(Exception cause, object message) => Write(Level.Warn, (string)message, cause);

        public void Internal_WriteStream(object? context, Level level, string text, Exception? cause, TextWriter? output)
        {
            if (context != null || output != null) throw new InvalidOperationException("Unexpected native context or stream");
            Write(level, text, cause);
        }

        private void Write(Level level, string text, Exception? cause = null)
        {
            Interlocked.Increment(ref Attempts);
            var entry = new Entry(level, text, cause, Environment.CurrentManagedThreadId);
            BeforeWrite?.Invoke(entry);
            Writes.Enqueue(entry);
        }
    }
}
