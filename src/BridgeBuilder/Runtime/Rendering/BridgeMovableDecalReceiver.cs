using System;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// Current receiver capability shared by generation and persistent self-check migration.
internal static class BridgeMovableDecalReceiver
{
    internal static bool Supports(Material material)
        => material != null && material.renderQueue <= 2500 && material.HasProperty("_SupportDecals");

}
