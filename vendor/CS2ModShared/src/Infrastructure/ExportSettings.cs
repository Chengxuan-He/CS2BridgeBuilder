using System;
using System.IO;

namespace CS2Mods.Shared.Infrastructure;

/// <summary>
/// Advanced knobs that have no place in the options page. Everything the player operates while
/// exporting lives in <see cref="Settings.ExporterSetting"/> instead.
/// </summary>
internal sealed class ExportSettings
{
    internal int QuietFrames { get; private set; } = 180;
    internal int MaxWaitFrames { get; private set; } = 3600;
    internal string NamePrefix { get; private set; } = ModHost.DefaultNamePrefix;

    internal static ExportSettings Load()
    {
        // Do not create defaults before self-check has had a chance to migrate published settings.
        try
        {
            if (!File.Exists(ExportPaths.SettingsFile)) return new ExportSettings();
            var data = JsonConfigurationFile.Read<Data>(ExportPaths.SettingsFile);
            // Keep the same bounds as the published INI migration, including
            // when the native JSON reader maps a null numeric value to zero.
            int quiet = Math.Max(30, Math.Min(3600, data.QuietFrames));
            return new ExportSettings
            {
                QuietFrames = quiet,
                MaxWaitFrames = Math.Max(quiet, Math.Min(36000, data.MaxWaitFrames)),
                NamePrefix = string.IsNullOrWhiteSpace(data.NamePrefix) ? ModHost.DefaultNamePrefix : data.NamePrefix
            };
        }
        catch (Exception error)
        {
            // A user configuration read must never abort world initialization.
            // Leave the original file intact so a later load can retry.
            ModHost.Log.Warn(error, "Could not read export settings. Using in-memory defaults.");
            return new ExportSettings();
        }
    }

    internal static void SaveCurrent(int quietFrames, int maxWaitFrames, string namePrefix)
    {
        ExportPaths.EnsureDataDirectory();
        JsonConfigurationFile.Write(ExportPaths.SettingsFile, new Data {
            QuietFrames = quietFrames, MaxWaitFrames = maxWaitFrames, NamePrefix = namePrefix }, overwrite: false);
    }

    internal sealed class Data
    {
        public int QuietFrames { get; set; } = 180;
        public int MaxWaitFrames { get; set; } = 3600;
        public string NamePrefix { get; set; } = ModHost.DefaultNamePrefix;
        public Data() { }
    }
}
