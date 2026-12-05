using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

var root = Path.GetFullPath(args[0]);
using var stream = File.OpenRead(args[1]);
using var pe = new PEReader(stream);
var metadata = pe.GetMetadataReader();
var catalogue = File.ReadAllText(Path.Combine(root,"src/BridgeBuilder/Bridges/BridgeStyleCatalog.cs"));
var routes = File.ReadAllText(Path.Combine(root,"src/BridgeBuilder/Bridges/BridgeGeneratorRouter.cs"));
var types = metadata.TypeDefinitions.Where(h=>metadata.GetString(metadata.GetTypeDefinition(h).Namespace)=="BridgeBuilder.Bridges").ToDictionary(h=>metadata.GetString(metadata.GetTypeDefinition(h).Name));
var ids = Regex.Matches(catalogue,"AddRecorded(?:Fixed)?\\(\"([^\"]+)\"").Select(m=>m.Groups[1].Value).Distinct().ToArray();
foreach(var id in ids)
{
    var match = Regex.Match(routes,"\\[\""+Regex.Escape(id)+"\"\\].*?new ([A-Za-z0-9_]+)\\(");
    if(!match.Success) throw new Exception("Missing route: "+id);
    var type = metadata.GetTypeDefinition(types[match.Groups[1].Value]);
    var methods = type.GetMethods().Select(h=>(Handle:h,Definition:metadata.GetMethodDefinition(h))).ToArray();
    var ownUnlock = methods.Any(m=>metadata.GetString(m.Definition.Name)=="ApplyUnlocks");
    var roadGetter = methods.FirstOrDefault(m=>metadata.GetString(m.Definition.Name)=="get_SelectedRoadUnlocks");
    var selectedRoad = !roadGetter.Handle.IsNil && pe.GetMethodBody(roadGetter.Definition.RelativeVirtualAddress).GetILBytes()!.SequenceEqual(new byte[]{0x17,0x2a});
    if(!ownUnlock&&!selectedRoad) throw new Exception("Recorded permanent creation reaches live donor unlock fallback: "+id);
    Console.WriteLine($"PASS {id}: {(selectedRoad?"selected-road native unlocks":"recorded generator unlock override")}");
}
Console.WriteLine($"PASS {ids.Length} recorded catalogue routes checked against compiled unlock dispatch; no native game execution.");
