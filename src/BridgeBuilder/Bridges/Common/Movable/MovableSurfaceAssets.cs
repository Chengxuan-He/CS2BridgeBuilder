using System.Linq;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Bridges;

// Compatibility belongs to the actual shader/vertex protocol, not the source CID
// or template number. Custom templates using these native shaders retain every
// authored property and layer through direct reuse. Other shaders need their own
// complete native renderer integration; a keyword alone cannot establish it.
internal static class MovableSurfaceAssets
{
    internal static bool IsObjectSurface(SurfaceAsset surface)
    {
        var library = AssetDatabase.global.resources.materialLibrary;
        var template = library.GetMaterial(surface.materialTemplateHash);
        var first = library.GetMaterial(0);
        var second = library.GetMaterial(11);
        return template != null && template.shader != null &&
            ((first != null && template.shader == first.shader) || (second != null && template.shader == second.shader));
    }
    // Descriptor availability is not receiver compatibility. Only the common
    // material conversion entry may authorize binding to evaluated objects.
    internal static bool TryReadSource(SurfaceAsset source, out SurfaceAsset result, out string? error,
        string? evaluatedRoadStyle = null)
    {
        result=null!;error=null;
        if (source == null) { error = "Original Surface is unavailable."; return false; }
        try
        {
            source.LoadHeader();
            var library=AssetDatabase.global.resources.materialLibrary;
            var template=library.GetMaterial(source.materialTemplateHash);
            bool unavailable=template==null || template.shader==null || !template.shader.isSupported;
            if(!unavailable && source.isVTMaterial)
            {
                var stacks=library.GetMaterialDescription(source.materialTemplateHash)?.m_Stacks;
                unavailable=stacks==null || stacks.Length==0 || stacks.Length<source.stackCount ||
                    stacks.Any(stack=>stack?.m_PropertyNames==null || stack.m_PropertyNames.Length>4);
            }
            if(unavailable && evaluatedRoadStyle==null)
            {error="Original Surface template/shader is unavailable: "+source.materialTemplateHash;return false;}
            using (new BridgeSurfaceLease(source))
            {
                // Explicitly unbound optional slots use the original shader defaults.
                // Only a non-null unresolved native handle is a missing dependency.
                // VT author texture IDs can be provenance only. Their actual backing
                // graph remains validated by the existing forward dependency path.
                if(!source.isVTMaterial)
                foreach(var pair in source.textures)
                    if(pair.Value!=null && pair.Value.isDummy)
                    {error="Original Surface texture is unavailable: "+pair.Key;return false;}
            }
            if(unavailable)
                return TryDefaultRoad(source,evaluatedRoadStyle!,"unavailable template, shader or VT layout",out result,out error);
            result=source;return true;
        }
        catch(System.Exception exception)
        {BridgeCreationDiagnostics.Capture(exception); result=null!;error="Original Surface reuse failed: "+exception.GetType().Name+": "+exception.Message;return false;}
    }

    // Only evaluated road/lane slots may borrow this immutable object Surface.
    // A missing descriptor, failed read or missing required texture stays a failure.
    internal static bool TryDefaultRoad(SurfaceAsset source, string styleId, string reason,
        out SurfaceAsset result, out string? error)
    {
        result = null!;
        var road = BridgePreparedMaterials.Road(styleId);
        var candidate = road.Value;
        if (!road.Success || candidate == null)
        { error = road.Error ?? "Prepared road surface is unavailable."; return false; }
        if (!TryReadSource(candidate, out _, out error)) return false;
        if (!IsObjectSurface(candidate))
        { error = "Prepared road surface has no native object shader."; return false; }
        if (!TryValidateObjectProtocol(candidate, out error)) return false;
        using (new BridgeSurfaceLease(candidate))
        {
            foreach (var property in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap", "_ControlMask" })
                if (!candidate.TryGetTexture(property, out var texture) || texture == null || texture.isDummy)
                { error = "Prepared road surface is missing " + property; return false; }
        }
        Mod.Log.Warn($"Using prepared road surface: style={styleId}; source={source.id}; template={source.materialTemplateHash}; reason={reason}; fallback={candidate.id}.");
        result = candidate;
        return true;
    }
    internal static bool TryValidateObjectProtocol(SurfaceAsset surface, out string? error)
    {
        error = null;
        try
        {
            var template = AssetDatabase.global.resources.materialLibrary.GetMaterial(surface.materialTemplateHash);
            if (template == null || template.shader == null)
            { error = "Native object material or shader is unavailable."; return false; }
            using (new BridgeSurfaceLease(surface))
            {
                // These modes consume additional instance/vertex buffers. Native
                // procedural bones alone do not supply shape, curve or flow data.
                foreach (var keyword in new[] { "_GPU_ANIMATION_NORMAL", "_GPU_ANIMATION_SHAPE",
                    "COLOSSAL_GEOMETRY_TILING", "COLOSSAL_GEOMETRY_DILATED" })
                    if (template.IsKeywordEnabled(keyword) || surface.keywords.Contains(keyword))
                    { error = "Original object material needs additional native buffers: " + keyword; return false; }
                return true;
            }
        }
        catch (System.Exception exception) {BridgeCreationDiagnostics.Capture(exception);  error = "Object material protocol read failed: " + exception; return false; }
    }
}
