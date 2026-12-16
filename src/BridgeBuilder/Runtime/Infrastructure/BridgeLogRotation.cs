using System;
using System.IO;
using System.Threading.Tasks;

namespace BridgeBuilder.Runtime;

internal static class BridgeLogRotation
{
    private const string Key = "BridgeBuilder.StartupLogRotation";
    private static volatile Task _startup = Task.CompletedTask;

    // OnLoad runs on the game thread. Keep the task across mod unloads, including
    // a new copy of the assembly in the same game domain.
    internal static Task Start(string userData)
    {
        var domain = AppDomain.CurrentDomain;
        if (domain.GetData(Key) is Task existing)
            return _startup = existing;
        try
        {
            _startup = Task.Run(() => Rotate(userData));
            domain.SetData(Key, _startup);
        }
        catch (Exception) { /* Logging cannot prevent startup. */ }
        return _startup;
    }

    // Direct emergency writers must not wait for disk or race a rename.
    internal static bool Ready => _startup.IsCompleted;

    private static void Rotate(string root)
    {
        RotateFile(root, "BridgeBuilder.LoggingFallback");
        RotateFile(root, "BridgeBuilder.Deletion.Shutdown");
        RotateFile(root, "BridgeBuilder");
        RotateFile(root, "BridgeBuilder.SelfCheck");
        RotateFile(root, "BridgeBuilder.Deletion");
    }

    private static void RotateFile(string root, string channel)
    {
        try
        {
            var path = Path.Combine(root, "Logs", channel);
            var current = path + ".log";
            if (!File.Exists(current)) return;
            var previous = path + "-prev.log";
            if (File.Exists(previous)) File.Replace(current, previous, null);
            else File.Move(current, previous);
        }
        catch (Exception) { /* One unavailable channel must not affect the others. */ }
    }
}
