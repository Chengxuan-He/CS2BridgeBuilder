using System;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal static partial class BridgePreviewCleanup
{
    internal static void Destroy(UnityEngine.Object? resource)
    {
        try
        {
            if (resource != null) UnityEngine.Object.DestroyImmediate(resource);
        }
        catch (Exception error) { Warn(error, "Could not destroy a private preview object."); }
    }

    internal static void Release(RenderTexture? target)
    {
        try
        {
            if (target != null) target.Release();
        }
        catch (Exception error) { Warn(error, "Could not release a preview render target."); }
        Destroy(target);
    }
}
