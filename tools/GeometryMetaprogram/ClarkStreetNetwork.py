"""Emit Clark Street's installed network fields, independently of source render data."""
import argparse
import json
from pathlib import Path
from ClarkStreet import Numbers


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('components', type=Path)
    p.add_argument('output', type=Path)
    a = p.parse_args()
    a.output.mkdir(parents=True, exist_ok=True)
    records = json.loads(a.components.read_text())
    road = records['ChicagoDrawBridgeRoad']
    components = {c['name']: c for c in road['components']}
    n = Numbers()
    lines = ['// Generated from installed Clark Street mod 155250 revision 2.',
             'using System;', 'using Game.Prefabs;', 'using Unity.Mathematics;',
             'namespace BridgeBuilder.Bridges;', 'internal static class ClarkStreetNetworkData', '{',
             '    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_ClarkStreet_Network");']

    def enums(values):
        return 'new NetPieceRequirements[] { ' + ', '.join('(NetPieceRequirements)' + n.i(v) for v in values) + ' }'

    lines += ['    internal static void ApplyBridge(Bridge target)', '    {']
    bridge = components['Bridge']
    lines += [f'        target.m_SegmentLength = {n.f(bridge["m_SegmentLength"])};']
    for key in ('m_Hanging', 'm_ElevationOnWater'):
        lines.append(f'        target.{key} = {n.f(bridge[key])};')
    for key in ('m_CanCurve', 'm_AllowMinimalLength'):
        lines.append(f'        target.{key} = {str(bridge[key]).lower()};')
    for key, typ in [('m_WaterFlow', 'BridgeWaterFlow'), ('m_BuildStyle', 'BridgeBuildStyle')]:
        lines.append(f'        target.{key} = ({typ}){n.i(bridge[key])};')
    lines += ['        target.m_FixedSegments = null;', '        target.active = true;', '    }',
              '    internal static void AddMechanismStates(NetGeometryPrefab target)', '    {']
    for member, typ in [('m_EdgeStates', 'NetEdgeStateInfo'), ('m_NodeStates', 'NetNodeStateInfo')]:
        states = []
        for state in road[member]:
            fields = [f'{key} = {enums(state[key])}' for key in ('m_RequireAll', 'm_RequireAny', 'm_RequireNone', 'm_SetState')]
            if 'm_MatchType' in state:
                fields.append('m_MatchType = (NetEdgeMatchType)' + n.i(state['m_MatchType']))
            states.append(f'new {typ} {{ ' + ', '.join(fields) + ' }')
        lines.append(f'        target.{member} = MovableNetworkStates.Append(target.{member}, new[] {{ ' + ', '.join(states) + ' });')
    lines += ['    }',
              f'    internal static float SamplingApproachLength => {n.f(bridge["m_SegmentLength"])};',
              f'    internal static float SamplingElevation => {n.f(bridge["m_ElevationOnWater"])};']
    placements = components['NetSubObjects']['m_SubObjects']
    for name, item, arg in [('MechanismPlacement', placements[3], 'mechanism'), ('RepeatingPillarPlacement', placements[0], 'pillar'), ('PillarPlacement', placements[1], 'pillar')]:
        fields = [f'm_Object = {arg}', 'm_Position = ' + n.vector('float3', item['m_Position']),
                  'm_Rotation = ' + n.vector('quaternion', item['m_Rotation']['value']),
                  'm_Placement = (NetObjectPlacement)' + n.i(item['m_Placement']),
                  'm_FixedIndex = ' + n.i(item['m_FixedIndex']), 'm_Spacing = ' + n.f(item['m_Spacing'])]
        fields += [f'{key} = {str(item[key]).lower()}' for key in ('m_AnchorTop', 'm_AnchorCenter', 'm_RequireElevated', 'm_RequireOutsideConnection', 'm_RequireDeadEnd', 'm_RequireOrphan')]
        lines += [f'    internal static NetSubObjectInfo {name}(ObjectPrefab {arg}) => new NetSubObjectInfo',
                  '    {', '        ' + ',\n        '.join(fields), '    };']
    # Keep the one authored role exception explicit. The caller binds this to its
    # measured selected-road role; no runtime original-prefab lookup is required.
    lines += ['    internal static MovableSectionConversion.Branch[] Branches(bool positiveOuterDrive)', '    {',
              '        return new[]', '        {']
    groups = [road['m_Sections'][i:i+3] for i in range(0,len(road['m_Sections']),3)]
    base = groups[0]
    for section in base:
        all_, any_, none = (enums(section[k]) for k in ('m_RequireAll','m_RequireAny','m_RequireNone'))
        half = '!' + 'positiveOuterDrive' if section['m_HalfLength'] else 'false'
        lines += [f'            new MovableSectionConversion.Branch({all_}, {any_}, {none}, (NetPieceLayerMask){n.i(section["m_HiddenLayers"])}, {half}),']
    lines += ['        };', '    }', '}']
    (a.output/'ClarkStreetNetworkData.g.cs').write_text('\n'.join(lines)+'\n')
    n.write(a.output/'Types_ClarkStreet_Network.bin')


if __name__ == '__main__':
    main()
