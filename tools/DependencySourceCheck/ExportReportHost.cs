namespace CS2Mods.Shared.Infrastructure;

// The check exercises the production exception classifier without initializing the game.
internal static class ExportPaths
{
    internal static string ReportFile => throw new NotSupportedException();
    internal static void EnsureDataDirectory() => throw new NotSupportedException();
}

internal static class ModHost
{
    internal const string Id = "test";
    internal static readonly Logger Log = new();

    internal sealed class Logger
    {
        internal void Error(Exception exception, string message) => throw new NotSupportedException();
        internal void Error(string message) => throw new NotSupportedException();
        internal void Warn(string message) => throw new NotSupportedException();
    }
}
