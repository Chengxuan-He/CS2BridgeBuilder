"""Emit native root unlock inputs and the source's operating effect."""
import argparse
import json
from pathlib import Path
from SwingBridge import Numbers


def main():
    parser=argparse.ArgumentParser();parser.add_argument('components',type=Path);parser.add_argument('native_map',type=Path);parser.add_argument('output',type=Path)
    args=parser.parse_args();root=json.loads(args.components.read_text())['SwingBridge'];mapping={r['guid']:r for r in json.loads(args.native_map.read_text())};c={x['name']:x for x in root['components']};n=Numbers()
    refs=[s['m_Section'] for s in root['m_Sections']]+[root['m_AggregateType'],c['ServiceObject']['m_Service'],c['UIObject']['m_Group'],c['ContentPrerequisite']['m_ContentPrerequisite']]+[x['m_Effect'] for x in c['EffectSource']['m_Effects']]+c['AssetPackItem']['m_Packs']
    def identifier(ref):
        entry=mapping[ref.removeprefix('UnityGUID:')]
        return 'new PrefabID('+json.dumps(entry['type'])+', '+json.dumps(entry['name'])+')'
    lines=['// Generated from SwingBridge.cok revision 1 native root dependencies.',
        'using System;', 'using System.Collections.Generic;', 'using System.Linq;', 'using CS2Mods.Shared.Infrastructure;',
        'using Game.Prefabs;', 'using Unity.Mathematics;', 'namespace BridgeBuilder.Bridges;',
        'internal static class SwingBridgeNativeRules', '{',
        '    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_SwingBridge_Rules");',
        '    internal static bool ApplyUnlocks(NetGeometryPrefab target, ExportReport report, List<PrefabBase> created) =>',
        '        MovableUnlockInputs.Apply(target, report, created, Dependencies, RequireAll, RequireAny, false);']
    for name,values in [('Dependencies',refs),('RequireAll',c['Unlockable']['m_RequireAll']),('RequireAny',c['Unlockable']['m_RequireAny'])]:
        lines+=['    private static readonly PrefabID[] '+name+' = new PrefabID[]', '    {']
        lines+=['        '+identifier(v)+',' for v in values];lines+=['    };']
    lines+=['    internal static void Apply(NetGeometryPrefab target, TowerFactory factory)', '    {',
        f'        target.m_MaxSlopeSteepness = {n.f(root["m_MaxSlopeSteepness"])};',
        '        var content = target.AddOrGetComponent<ContentPrerequisite>();',
        '        content.m_ContentPrerequisite = factory.ResolveOriginal<ContentPrefab>("BridgesAndPorts");',
        '        var effects = target.AddOrGetComponent<EffectSource>();',
        '        effects.m_Effects = effects.m_Effects == null ? new List<EffectSource.EffectSettings>() : new List<EffectSource.EffectSettings>(effects.m_Effects);']
    for e in c['EffectSource']['m_Effects']:
        name=mapping[e['m_Effect'].removeprefix('UnityGUID:')]['name']
        lines+=[f'        var nativeEffect = factory.ResolveOriginal<EffectPrefab>({json.dumps(name)});',
            '        if (!effects.m_Effects.Any(item => item.m_Effect == nativeEffect))',
            '            effects.m_Effects.Add(new EffectSource.EffectSettings', '            {',
            '                m_Effect = nativeEffect,',f'                m_PositionOffset = {n.vector("float3",e["m_PositionOffset"])},',
            f'                m_Rotation = {n.vector("quaternion",e["m_Rotation"]["value"])},',
            f'                m_Scale = {n.vector("float3",e["m_Scale"])},',f'                m_Intensity = {n.f(e["m_Intensity"])},',
            f'                m_ParentMesh = {n.i(e["m_ParentMesh"])},',f'                m_AnimationIndex = {n.i(e["m_AnimationIndex"])}', '            });']
    lines+=['    }','}']
    args.output.mkdir(parents=True,exist_ok=True)
    (args.output/'SwingBridgeNativeRules.g.cs').write_text('\n'.join(lines)+'\n')
    n.write(args.output/'Types_SwingBridge_Rules.bin')


if __name__=='__main__':main()
