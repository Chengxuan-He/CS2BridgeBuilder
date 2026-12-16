using System;

namespace BridgeBuilder.Runtime;

/// <summary>Nonrecursive diagnostic boundary for inspection, including failed log sinks.</summary>
internal static class BridgeInspectionLog
{
    private static readonly CS2Mods.Shared.Infrastructure.QueuedLog Log = new("BridgeBuilder.SelfCheck", false);
    internal static void Info(string message) => Log.Info(message);
    internal static void Warn(string message) => Log.Warn(message);
    internal static void Error(string message) => Log.Error(message);

    internal static void Error(Exception cause, string message) => Log.Error(cause, message);

    internal static void Run(string stage, Action action)
    {
        try { action(); }
        catch (Exception error) when (error is not UnauthorizedAccessException) { Error(error, "Bridge inspection " + stage); }
    }
}
