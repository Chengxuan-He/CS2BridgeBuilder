namespace Colossal.Logging
{
internal interface ILog
{
    ILog SetShowsErrorsInUI(bool value);
    void Info(string message);
    void Warn(string message);
    void Error(string message);
}
internal static class LogManager
{
    internal static ILog GetLogger(string name) => new FixtureLog();
    private sealed class FixtureLog : ILog
    {
        public ILog SetShowsErrorsInUI(bool value) => this;
        public void Info(string message) => BridgeBuilder.Mod.Log.Info(message);
        public void Warn(string message) { }
        public void Error(string message) { }
    }
}
}

namespace CS2Mods.Shared.Infrastructure
{
    internal sealed class QueuedLog(string name, bool showsErrorsInUI)
    {
        private readonly Colossal.Logging.ILog sink = Colossal.Logging.LogManager.GetLogger(name).SetShowsErrorsInUI(showsErrorsInUI);
        public void Info(string message) => sink.Info(message);
        public void Warn(string message) => sink.Warn(message);
        public void Error(Exception cause, string message) => sink.Error(message + cause.Message);
        public void Error(string message) => sink.Error(message);
    }
}
