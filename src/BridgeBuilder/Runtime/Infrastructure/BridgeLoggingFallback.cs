using System;
using System.Globalization;
using System.IO;
using Colossal.Logging;
using HarmonyLib;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// Recover only the failed native file-output boundary; ordinary log policy stays native.
internal static class BridgeLoggingFallback
{
    private const string HarmonyId = "BridgeBuilder.LoggingFallback";
    private static readonly object FileGate = new();
    private static string? _fallbackPath;
    private static bool _installed;
    [ThreadStatic] private static bool _writing;

    internal static void Start()
    {
        if (_installed) return;
        _fallbackPath = Path.Combine(Application.persistentDataPath, "Logs", "BridgeBuilder.LoggingFallback.log");
        try
        {
            var method = AccessTools.DeclaredMethod(typeof(UnityLogger), "Internal_WriteStream",
                new[] { typeof(UnityEngine.Object), typeof(Level), typeof(string), typeof(Exception), typeof(TextWriter) });
            var writer = AccessTools.Field(typeof(UnityLogger), "m_StreamWriter");
            if (method == null || writer == null || !typeof(TextWriter).IsAssignableFrom(writer.FieldType))
                throw new MissingMemberException("Native UnityLogger stream boundary is unavailable.");
            new Harmony(HarmonyId).Patch(method,
                finalizer: new HarmonyMethod(typeof(BridgeLoggingFallback), nameof(FinalizeWrite)));
            _installed = true;
        }
        catch (Exception error)
        {
            new Harmony(HarmonyId).UnpatchAll(HarmonyId);
            TryWrite("BridgeBuilder", "Error", "Logging fallback could not be installed; native logging retained.", null, error);
        }
    }

    internal static void Stop()
    {
        if (!_installed) return;
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
        _installed = false;
    }

    private static Exception? FinalizeWrite(Exception? __exception, UnityLogger __instance,
        object? ___m_StreamWriter, Level level, string format, Exception exception)
    {
        if (__exception is not NullReferenceException || ___m_StreamWriter != null) return __exception;
        return TryWrite(__instance.name, level?.ToString() ?? "Unknown", format, exception, __exception)
            ? null : __exception;
    }

    private static bool TryWrite(string category, string level, string message, Exception? supplied, Exception failure)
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
                if (_fallbackPath == null || !BridgeLogRotation.Ready) return false;
                lock (FileGate)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_fallbackPath)!);
                    File.AppendAllText(_fallbackPath, record + Environment.NewLine
                        + "Default sink failure: " + sinkError + Environment.NewLine);
                }
                return true;
            }
        }
        catch (Exception) { return false; } // Leave the original exception to the native handler.
        finally { _writing = false; }
    }
}
