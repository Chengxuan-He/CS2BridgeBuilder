using BridgeBuilder.Bridges;
var warnings = new List<string>();
using var request = GenerationParameters.Begin();
void Warn(string key) => MovableMaterialProperties.WarnOnce("native-curved", "bone-decal", key, warnings.Add);
void Check<T>(T value)
{
 var input=new Dictionary<string,T>{{"_EdgeFadeDistance",value},{"_Supported",value},{"BridgeBuilder_RenderQueue",value}};
 var output=MovableMaterialProperties.Retain(input,k=>k!="_EdgeFadeDistance",Warn);
 if(output.ContainsKey("_EdgeFadeDistance") || output.Count!=2 || !output.ContainsKey("BridgeBuilder_RenderQueue") || !Equals(output["_Supported"],value))throw new Exception("Omission lost supported or persisted content");
 if(input.Count!=3)throw new Exception("Source mutated");
}
Check(0.5f);Check(2007);Check(new float[]{1,2,3,4});Check("color");Check(new object());
if(warnings.Count!=1)throw new Exception("Repeated typed dictionaries spam warnings");
MovableMaterialProperties.WarnOnce("native-other","bone-decal","_EdgeFadeDistance",warnings.Add);
if(warnings.Count!=2)throw new Exception("Independent shader pair warning suppressed");
Console.WriteLine("PASS all typed property values omitted without source mutation; supported content/queue retained; warnings deduplicated per shader pair/property");
using (GenerationParameters.Begin())
{
    Warn("_EdgeFadeDistance");
    if (warnings.Count != 3) throw new Exception("A new generation request lost its first warning");
    for (int i = 0; i < 1000; i++) Warn("dynamic-" + i);
    if (warnings.Count != MovableMaterialProperties.WarningLimit + 3 || !warnings[^1].Contains("Further unsupported"))
        throw new Exception("Dynamic properties exceeded the request warning budget");
}
var before = warnings.Count;
Warn("_EdgeFadeDistance");
if (warnings.Count != before) throw new Exception("A nested request lost the caller’s warning history");
Console.WriteLine("PASS warnings bounded and independent across generation requests");
CompatibilityCases.Run();
