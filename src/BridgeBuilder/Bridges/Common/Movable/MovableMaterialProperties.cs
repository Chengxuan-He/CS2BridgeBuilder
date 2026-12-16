using System;
using System.Collections.Generic;

namespace BridgeBuilder.Bridges;

// Omission changes only the new descriptor; source dictionaries remain owned by their source.
internal static class MovableMaterialProperties
{
    internal const int WarningLimit = 32;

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
        var request = GenerationParameters.Capture();
        if (request != null)
        {
            var seen = request.OmittedProperties ??= new();
            if (seen.Count > WarningLimit || !seen.Add((sourceShader, targetShader, property))) return;
            if (seen.Count > WarningLimit)
            {
                warning($"Further unsupported material properties omitted in this request after {WarningLimit} distinct warnings.");
                return;
            }
        }
        warning($"Unsupported material property omitted: {sourceShader} -> {targetShader}: {property}");
    }
}
