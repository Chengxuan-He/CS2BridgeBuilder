using System.IO;
using UnityEngine;

namespace CS2Mods.Shared.Infrastructure;

internal static class ExportPaths
{
    internal static string DataDirectory => Path.Combine(Application.persistentDataPath, "ModsData", ModHost.Id);
    internal static string SettingsFile => Path.Combine(DataDirectory, "settings.json");
    internal static string StateFile => Path.Combine(DataDirectory, "export-state.tsv");
    internal static string ReportFile => Path.Combine(DataDirectory, "last-export-report.txt");

    internal static string IconsDirectory => Path.Combine(DataDirectory, "Icons");

    internal static void EnsureDataDirectory() => Directory.CreateDirectory(DataDirectory);
    internal static void EnsureIconsDirectory() => Directory.CreateDirectory(IconsDirectory);
}
