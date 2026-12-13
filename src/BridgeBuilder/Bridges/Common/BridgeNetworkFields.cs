using System;
using System.Collections.Generic;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

// Native dependency enumeration and network initialization read these records
// directly. Follow only their concrete links, without querying or changing the
// registry. Each preview, export or loaded root owns its own traversal.
internal sealed class BridgeNetworkFields
{
    internal sealed class MissingRequiredException : InvalidOperationException
    {
        internal MissingRequiredException(string owner, string field)
            : base($"Missing required network data on '{owner}': {field}.") { }
    }

    private readonly Stack<PrefabBase> _pending = new();
    private readonly HashSet<PrefabBase> _seen = new();

    internal static void Require(NetGeometryPrefab root) => new BridgeNetworkFields().RequirePrefab(root);

    internal void RequirePrefab(PrefabBase root)
    {
        if (root == null) throw new MissingRequiredException("bridge", "prefab");
        Schedule(root);
        while (_pending.Count != 0)
        {
            var current = _pending.Pop();
            switch (current)
            {
                case NetGeometryPrefab net:
                    Records(net, "m_Sections", net.m_Sections, s => s.m_Section);
                    Records(net, "m_EdgeStates", net.m_EdgeStates, optional: true);
                    Records(net, "m_NodeStates", net.m_NodeStates, optional: true);
                    break;
                case NetSectionPrefab section:
                    Records(section, "m_SubSections", section.m_SubSections, s => s.m_Section, optional: true);
                    Records(section, "m_Pieces", section.m_Pieces, p => p.m_Piece, optional: true);
                    break;
                case NetLaneGeometryPrefab lane:
                    Records(lane, "m_Meshes", lane.m_Meshes, m => m.m_Mesh, optional: true);
                    break;
                case ObjectGeometryPrefab obj:
                    // ObjectGeometryPrefab allows a missing mesh on a present record.
                    Records(obj, "m_Meshes", obj.m_Meshes, optional: true);
                    break;
            }

            if (current.components == null)
                throw new MissingRequiredException(current.name, "components");
            foreach (var part in current.components)
            {
                // NetInitializeSystem looks up both section extensions directly
                // through GetComponent, which also returns inactive components.
                if (part == null || (!part.active && part is not OverheadNetSections
                    && part is not UndergroundNetSections)) continue;
                switch (part)
                {
                    case OverheadNetSections overhead:
                        Records(current, "OverheadNetSections.m_Sections", overhead.m_Sections, s => s.m_Section);
                        break;
                    case UndergroundNetSections underground:
                        Records(current, "UndergroundNetSections.m_Sections", underground.m_Sections, s => s.m_Section);
                        break;
                    case AuxiliaryNets nets:
                        Records(current, "m_AuxiliaryNets", nets.m_AuxiliaryNets, n => n.m_Prefab);
                        break;
                    case Bridge bridge:
                        Records(current, "m_FixedSegments", bridge.m_FixedSegments, optional: true);
                        break;
                    case NetSubObjects objects:
                        Records(current, "NetSubObjects.m_SubObjects", objects.m_SubObjects, o => o.m_Object);
                        break;
                    case ObjectSubObjects children:
                        // ObjectInitializeSystem skips a missing optional child target.
                        Records(current, "ObjectSubObjects.m_SubObjects", children.m_SubObjects,
                            o => o.m_Object, optionalTarget: true);
                        break;
                    case NetPieceObjects objects:
                        Records(current, "m_PieceObjects", objects.m_PieceObjects, o => o.m_Object);
                        break;
                    case NetPieceLanes lanes:
                        Records(current, "m_Lanes", lanes.m_Lanes, l => l.m_Lane, optional: true);
                        break;
                    case NetPieceCrosswalk crosswalk:
                        if (crosswalk.m_Lane == null)
                            throw new MissingRequiredException(current.name, "NetPieceCrosswalk.m_Lane");
                        Schedule(crosswalk.m_Lane);
                        break;
                    case AuxiliaryLanes lanes:
                        Records(current, "m_AuxiliaryLanes", lanes.m_AuxiliaryLanes, l => l.m_Lane);
                        break;
                    case SecondaryLane secondary:
                        Records(current, "m_LeftLanes", secondary.m_LeftLanes, l => l.m_Lane, optional: true);
                        Records(current, "m_RightLanes", secondary.m_RightLanes, l => l.m_Lane, optional: true);
                        Records(current, "m_CrossingLanes", secondary.m_CrossingLanes, l => l.m_Lane, optional: true);
                        break;
                }
            }
        }
    }

    private void Schedule(PrefabBase prefab)
    {
        if (_seen.Add(prefab)) _pending.Push(prefab);
    }

    private void Records<T>(PrefabBase owner, string field, T[]? entries,
        Func<T, PrefabBase?>? target = null, bool optional = false, bool optionalTarget = false)
        where T : class
    {
        if (entries == null)
        {
            if (optional) return;
            throw new MissingRequiredException(owner.name, field);
        }
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry == null) throw new MissingRequiredException(owner.name, $"{field}[{i}]");
            if (target == null) continue;
            var child = target(entry);
            if (child != null) Schedule(child);
            else if (!optionalTarget) throw new MissingRequiredException(owner.name, $"{field}[{i}] target");
        }
    }
}
