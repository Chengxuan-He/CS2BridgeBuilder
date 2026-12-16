"""Exercise actual variant factories and selection using the existing managed API doubles."""
import json
from pathlib import Path
import subprocess
import tempfile

repo = Path(__file__).resolve().parents[1]
root = repo / "src/BridgeBuilder"
work = repo / "work"
work.mkdir(exist_ok=True)

with tempfile.TemporaryDirectory(prefix="quasi-variants-", dir=work) as folder_path:
    base=Path(folder_path)/'check'
    base.mkdir()
    out=lambda f,t:(base/f).write_text(t,encoding='utf8')
    test=repo/'tools/RecordedVariantCheck'
    out('Check.csproj',(test/'RecordedVariantCheck.csproj').read_text().replace('../../src','../../../src').replace('</Project>','<Import Project="../../../tools/Directory.Build.targets" /></Project>'))
    out('Fakes.cs',(test/'Fakes.cs').read_text().replace('internal bool IsAvailable = true;', '''internal static BridgePrototypeSource RecordedBaseGame = new() { Key = "base" };
            internal static BridgePrototypeSource RecordedPorts = new();
            internal bool IsAvailable = true;'''))
    folder=root/'Bridges'
    code='using BridgeBuilder.Bridges;\nusing Game.Prefabs;\nnamespace BridgeBuilder.Bridges;\n'
    prog='using BridgeBuilder.Bridges;\nusing Game.Prefabs;\nusing var scope = GenerationParameters.Begin();\n'
    # Frozen comparison set from the native network inventory, independent of generator declarations.
    rows=[
        {'name': 'LeisurePier01Large01', 'domain': 'pier', 'contentPrerequisite': 'Game'},
        {'name': 'LeisurePier01Medium01', 'domain': 'pier', 'contentPrerequisite': 'Game'},
        {'name': 'LeisurePier01Small01', 'domain': 'pier', 'contentPrerequisite': 'Game'},
        {'name': 'QuayLarge01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuayMedium01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmall01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmall02', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWide01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWide02', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWithBikeLanes01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWithBikeLanes02', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'Ferry Pier', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'Fishing Pier', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier02Large01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier02Medium01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier02Small01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier03Large01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier03Medium01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier03Small01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier04Large01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier04Medium01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier04Small01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'Oil Pier', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'HarborQuay01', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayLarge02', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayLarge03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayMedium02', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayMedium03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuaySmall03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuaySmallWide03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'Hydroelectric_Power_Plant_01 Dam', 'domain': 'dam', 'contentPrerequisite': 'Game'}
    ]
    for id in ['Quay','Pier','Dam']:
        s=(folder/'Types'/id/(id+'BridgeGenerator.cs')).read_text('utf8')
        variant=s[s.index('    internal static IEnumerable<BridgeStyleVariant> Variants'):]
        variant=variant[:variant.index('\n    }')+6]
        props='\n'.join(l for l in s.splitlines() if 'private static HardcodedNumbers' in l)
        code+=f'internal static class {id}BridgeGenerator {{\n{props}\n{variant}\n}}\n'
        if 'internal static class Numeric_' in s:
            code+=s[s.index('internal static class Numeric_'):]
        for dlc in [False,True]:
            expected=[r['name'] for r in rows if r['domain']==id.lower() and (dlc or r['contentPrerequisite']=='Game')]
            prog+='Check("'+id+'",'+id+'BridgeGenerator.Variants('+str(dlc).lower()+'),new string[]{'+','.join(map(json.dumps,expected))+'});\n'
    s=(folder/'BridgeStyleCatalog.cs').read_text('utf8')
    fn=s[s.index('    internal static BridgeStyle? Find(string? id, string variantName)'):s.index('    internal static BridgeStyle? Find(string? id)')]
    code+='''internal static class Catalog {
     internal static BridgeStyle Style=null!;
     internal static BridgeStyle? Find(string? id) => Style;
    '''+fn+'}\n'
    out('Variants.cs',code)
    out('Program.cs',prog+'''void Check(string id,IEnumerable<BridgeStyleVariant> data,string[] expected) {
     var style = Catalog.Style = new BridgeStyle(id,id,()=>id);
     foreach(var v in data) style.Add(v);
     style.BindSources(Array.Empty<PrefabBase>());
     if(!style.Variants.Select(v=>v.Name).Order().SequenceEqual(expected.Order()))throw new Exception(id+" inventory");
     if(Catalog.Find(id,"")!=null||Catalog.Find(id,"missing")!=null) throw new Exception("stale");
     foreach(var v in style.Variants) {
       var filtered=Catalog.Find(id,v.Name)!;
       if(v.RoadWidth<=0||v.StructureWidth<=0||!v.IsRecorded||v.IsDoubleDeck||filtered.Select(11).Variant!=v||filtered.Select(55,false).Variant!=v||filtered.Select(12,true,true).Variant!=null)throw new Exception(v.Name);
       BridgePrototypeSource.RecordedPorts.IsAvailable=false;
       if((Catalog.Find(id,v.Name)!=null)!=(v.Source.Key=="base")||!style.IsInstalled||filtered.IsInstalled!=(v.Source.Key=="base"))throw new Exception("availability "+v.Name);
       BridgePrototypeSource.RecordedPorts.IsAvailable=true;
     }
     Console.WriteLine($"PASS {id} {expected.Length} variants, explicit selection, stale source + deck modes");
    }''')
    subprocess.run(['dotnet','run','--project',str(base)],cwd=repo,check=True)
