using BridgeBuilder.Bridges;
using Game.Prefabs;
using Game.Tools;
using Game.UI.InGame;

namespace BridgeBuilder.Runtime;

// NetToolSystem raises EventPrefabChanged inside its setter, before ToolSystem
// switches active tools. Coalesce both events and inspect the settled selection
// during UIUpdate instead of changing tools inside a native selection callback.
internal sealed class BridgePlacementWatch
{
    private ToolSystem? _tools;
    internal bool Attached => _tools != null;
    internal bool Dirty { get; private set; }

    internal void Attach(ToolSystem? tools)
    {
        if (ReferenceEquals(_tools, tools)) return;
        if (_tools != null)
        {
            _tools.EventPrefabChanged -= Changed;
            _tools.EventToolChanged -= Changed;
        }
        _tools = tools;
        Dirty = tools != null;
        if (tools == null) return;
        tools.EventPrefabChanged += Changed;
        tools.EventToolChanged += Changed;
    }

    private void Changed(object _) => Dirty = true;

    internal void Check(ToolbarUISystem? toolbar)
    {
        if (!Dirty) return;
        Dirty = false;
        var tools = _tools;
        if (tools?.activePrefab is not NetGeometryPrefab active || !BridgeUnlockPolicy.PlacementBlocked(active)) return;
        try { toolbar?.ClearAssetSelection(); }
        finally
        {
            if (ReferenceEquals(tools.activePrefab, active)) tools.ActivatePrefabTool(null);
        }
    }
}
