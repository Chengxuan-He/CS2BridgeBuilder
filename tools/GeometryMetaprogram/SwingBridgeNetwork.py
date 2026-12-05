"""Emit the installed swing bridge's own network branches and placements."""
import argparse
import json
from pathlib import Path
from SwingBridge import Numbers


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('components', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    source = json.loads(args.components.read_text())['SwingBridge']
    components = {c['name']: c for c in source['components']}
    n = Numbers()
    lines = ['// Generated from installed SwingBridge.cok revision 1. No original Prefab dependency.',
             'using System;', 'using System.Linq;', 'using Game.Prefabs;', 'using Unity.Mathematics;',
             'namespace BridgeBuilder.Bridges;', 'internal static class SwingBridgeNetworkData', '{',
             '    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_SwingBridge_Network");']
    bridge = components['Bridge']
    lines += ['    internal static void ApplyBridge(Bridge bridge)', '    {']
    for key in ['m_SegmentLength', 'm_Hanging', 'm_ElevationOnWater']:
        lines.append(f'        bridge.{key} = {n.f(bridge[key])};')
    for key in ['m_CanCurve', 'm_AllowMinimalLength']:
        lines.append(f'        bridge.{key} = {str(bridge[key]).lower()};')
    for key, kind in [('m_WaterFlow', 'BridgeWaterFlow'), ('m_BuildStyle', 'BridgeBuildStyle')]:
        lines.append(f'        bridge.{key} = ({kind}){n.i(bridge[key])};')
    lines += ['        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();', '    }']
    placements = components['NetSubObjects']['m_SubObjects']
    for name, item in zip(['PillarEnd', 'PillarMiddle', 'MechanismPlacement'], placements[:3]):
        lines += [f'    internal static NetSubObjectInfo {name}(ObjectPrefab item) => new NetSubObjectInfo', '    {', '        m_Object = item,']
        for key, kind in [('m_Position', 'float3'), ('m_Rotation', 'quaternion')]:
            value = item[key]['value'] if key == 'm_Rotation' else item[key]
            lines.append(f'        {key} = {n.vector(kind, value)},')
        for key in ['m_Placement', 'm_FixedIndex']:
            cast = '(NetObjectPlacement)' if key == 'm_Placement' else ''
            lines.append(f'        {key} = {cast}{n.i(item[key])},')
        lines.append(f'        m_Spacing = {n.f(item["m_Spacing"])},')
        for key in ['m_AnchorTop', 'm_AnchorCenter', 'm_RequireElevated', 'm_RequireOutsideConnection', 'm_RequireDeadEnd', 'm_RequireOrphan']:
            lines.append(f'        {key} = {str(item[key]).lower()},')
        lines += ['    };']
    for name, branches in [('SpanBranches', source['m_Sections'][:3]), ('MedianBranches', [next(s for s in source['m_Sections'] if s['m_Median'])])]:
        lines += [f'    private static MovableSectionConversion.Branch[] {name}() => new[]', '    {']
        for b in branches:
            arrays = []
            for key in ['m_RequireAll', 'm_RequireAny', 'm_RequireNone']:
                arrays.append('new NetPieceRequirements[] { ' + ', '.join('(NetPieceRequirements)' + n.i(v) for v in b[key]) + ' }')
            hidden = -1 if b['m_HiddenLayers'] == 2**64-1 else b['m_HiddenLayers']
            lines.append('        new MovableSectionConversion.Branch(' + ', '.join(arrays) + f', (NetPieceLayerMask){n.i(hidden)}, {str(b["m_HalfLength"]).lower()}),')
        lines += ['    };']
    lines += ['    internal static void Apply(NetGeometryPrefab target, TowerFactory factory, StaticObjectPrefab pillar, StaticObjectPrefab mechanism)', '    {',
              '        var rules = target.m_Sections.Select(item => item.m_Median && ((item.m_RequireAll ?? Array.Empty<NetPieceRequirements>()).Contains(NetPieceRequirements.Intersection) || (item.m_RequireAny?.Length == 1 && item.m_RequireAny[0] == NetPieceRequirements.Intersection)) ? MedianBranches() : SpanBranches()).ToArray();',
              '        if (!MovableSectionConversion.TryConvert(target.name, target.m_Sections, rules, out var sections, out var created, out _, out var error)) throw new InvalidOperationException(error);',
              '        factory.AdoptMovableSections(created);', '        target.m_Sections = sections;',
              '        var bridge = target.AddOrGetComponent<Bridge>();', '        ApplyBridge(bridge);', '        bridge.active = true;',
              '        var objects = target.AddOrGetComponent<NetSubObjects>();',
              '        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item == null || item.m_RequireOutsideConnection || !item.m_RequireElevated).Concat(new[] { PillarEnd(pillar), PillarMiddle(pillar), MechanismPlacement(mechanism) }).ToArray();',
              '        objects.active = true;', '    }', '}']
    args.output.mkdir(parents=True, exist_ok=True)
    (args.output / 'SwingBridgeNetworkData.g.cs').write_text('\n'.join(lines) + '\n')
    n.write(args.output / 'Types_SwingBridge_Network.bin')


if __name__ == '__main__':
    main()
