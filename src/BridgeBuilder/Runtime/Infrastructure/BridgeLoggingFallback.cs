using System;
using System.Globalization;
using System.IO;
using Colossal.Logging;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// Only the owning queue calls this writer. No patch or subscription on shared logging.
internal sealed class BridgeLoggingFallback
{
    private static readonly object FileGate = new();
    private readonly string _userData;
    [ThreadStatic] private static bool _writing;

    internal BridgeLoggingFallback(string userData) => _userData = userData;

    internal void Write(ILog sink, Level level, string message, Exception? cause)
    {
        try
        {
            sink.Internal_WriteStream(null, level, "[" + level + "]  " + message, cause, null);
        }
        catch (NullReferenceException failure) when (
            sink is UnityLogger logger && !logger.isOpen &&
            logger.name is "BridgeBuilder" or "BridgeBuilder.SelfCheck" or "BridgeBuilder.Deletion")
        {
            if (!TryWrite(sink.name, level.ToString(), message, cause, failure)) throw;
        }
    }

    private bool TryWrite(string category, string level, string message, Exception? supplied, Exception failure)
    {
        if (_writing) return false;
        _writing = true;
        try
        {
            var record = "[" + DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture) + "] [" + category
                + "] [" + level + "] [logging fallback; category-file write failed] " + message
                + (supplied == null ? "" : Environment.NewLine + supplied)
                + Environment.NewLine + "Logging failure: " + failure;
            try
            {
                // A fixed format prevents braces in the original message from being interpreted.
                var handlerType = typeof(Debug).Assembly.GetType("UnityEngine.DebugLogHandler", true)!;
                var handler = (ILogHandler)Activator.CreateInstance(handlerType, true)!;
                handler.LogFormat(LogType.Warning, null, "{0}", record);
                return true;
            }
            catch (Exception sinkError)
            {
                if (string.IsNullOrEmpty(_userData) || !BridgeLogRotation.Ready) return false;
                var path = Path.Combine(_userData, "Logs", "BridgeBuilder.LoggingFallback.log");
                lock (FileGate)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.AppendAllText(path, record + Environment.NewLine
                        + "Default sink failure: " + sinkError + Environment.NewLine);
                }
                return true;
            }
        }
        catch (Exception) { return false; } // Preserve the original write failure for the queue.
        finally { _writing = false; }
    }
}
