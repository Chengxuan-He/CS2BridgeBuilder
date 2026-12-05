using System;
using System.Collections.Generic;

namespace BridgeBuilder.Bridges;

// Omission changes only the new descriptor; source dictionaries remain owned by their source.
internal static class MovableMaterialProperties
{
    private static readonly HashSet<string> Warnings = new HashSet<string>(StringComparer.Ordinal);

    internal static Dictionary<string, T> Retain<T>(IReadOnlyDictionary<string, T> source,
        Func<string, bool> supported, Action<string> omitted)
    {
        var result = new Dictionary<string, T>();
        foreach (var pair in source)
            if (supported(pair.Key)) result.Add(pair.Key, pair.Value);
            else omitted(pair.Key);
        return result;
    }

    internal static void WarnOnce(string sourceShader, string targetShader, string property, Action<string> warning)
    {
        string key = sourceShader + " -> " + targetShader + ": " + property;
        if (Warnings.Add(key)) warning("Unsupported material property omitted: " + key);
    }
}
