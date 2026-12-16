using BridgeBuilder.Runtime;using Game.Rendering;using Game.Prefabs;using UnityEngine;
int checks=0;void Check(bool v,string n){if(!v)throw new Exception(n);checks++;Console.WriteLine("PASS "+n);}
ColorSet original=new(){m_Channel0=new(.88f,.77f,.57f,0),m_Channel1=new(.2f,.3f,.4f,.7f),m_Channel2=new(.6f,.5f,.4f,1)};
ColorSet selected=new(){m_Channel0=new(.1f,.2f,.3f,0),m_Channel1=new(.7f,.8f,.9f,.7f),m_Channel2=new(.4f,.5f,.6f,1)};
var root=new NetGeometryPrefab();BridgeAssetPalette.Set(root,original);Check(BridgeAssetPalette.Original(root,original).Equals(original),"legacy principal source fallback");BridgeAssetPalette.Set(root,selected,original);Check(BridgeAssetPalette.Read(root,original).Equals(selected),"committed current palette");Check(BridgeAssetPalette.Original(root,selected).Equals(original),"Reset retains actual style source");root.TryGet<ColorProperties>(out var cp);Check(cp.m_ColorVariations.Count==2&&cp.m_VariationRanges.Equals(Unity.Mathematics.int3.zero),"original inactive with zero selection ranges");BridgeAssetPalette.Set(root,original,original);Check(BridgeAssetPalette.Read(root,selected).Equals(original),"Reset restores original");
using var ms=new MemoryStream();using(var w=new BinaryWriter(ms,System.Text.Encoding.UTF8,true)){w.Write((ushort)1);w.Write(123);w.Write(false);w.Write((byte)0);w.Write((byte)0);w.Write((byte)255);w.Write(4);for(int i=0;i<4;i++){w.Write(i<3?"_BridgeBuilderPalette"+i:"Unrelated");w.Write(.81f);w.Write(.72f);w.Write(.63f);w.Write(.54f);}w.Write(new byte[]{0,0,0});}
var before=ms.ToArray();var after=BridgeAssetPaletteSurface.Apply(before,selected);Check(!ReferenceEquals(before,after),"palette update creates changed payload");Check(ReferenceEquals(after,BridgeAssetPaletteSurface.Apply(after,selected)),"second patch returns original bytes without rewrite");Check(before.Length==after.Length,"payload size preserved");var offsets=new HashSet<int>();using(var r=new BinaryReader(new MemoryStream(before))){r.BaseStream.Position=9;r.ReadByte();r.ReadInt32();for(int i=0;i<4;i++){r.ReadString();int pos=(int)r.BaseStream.Position;for(int c=0;c<4;c++){float v=r.ReadSingle();if(i<3&&c<3){for(int b=0;b<4;b++)offsets.Add(pos+4*c+b);var expected=selected[i].linear;float e=c==0?expected.r:c==1?expected.g:expected.b;Check(BitConverter.ToSingle(after,pos+4*c)==e,"linear RGB "+i+"/"+c);}else Check(BitConverter.ToSingle(after,pos+4*c)==v,"alpha/unrelated "+i+"/"+c);}}}Check(before.Where((b,i)=>!offsets.Contains(i)&&b!=after[i]).Count()==0,"all identity alpha texture and unrelated bytes unchanged");Check(before.SequenceEqual(ms.ToArray()),"source payload never mutated");
// Reuse the complete native parser for both VT and non-VT vectors. Fail closed
// on a bad envelope even if all three requested offsets have already appeared.
void Reject(byte[] payload, string name)
{
    var saved = payload.ToArray();
    try { BridgeAssetPaletteSurface.Apply(payload, selected); throw new Exception("Accepted " + name); }
    catch (InvalidDataException) { Check(payload.SequenceEqual(saved), "unchanged on " + name); }
}
byte[] Renamed(string name) => System.Text.Encoding.Latin1.GetBytes(
    System.Text.Encoding.Latin1.GetString(before).Replace("_BridgeBuilderPalette1", name));
Reject(Renamed("_BridgeBuilderPalette0"), "duplicate vector");
Reject(Renamed("_BridgeBuilderPalette9"), "missing vector");
Reject(before[..^1], "truncated keywords");
Reject([..before, 0], "unexpected trailing byte");
Reject([0, 0, ..before[2..]], "unsupported palette version");
byte[] vt = [..before[..6], 1, 1, 0, 0, 0, ..new byte[272], 0, ..before[7..]];
var vtAfter = BridgeAssetPaletteSurface.Apply(vt, selected);
Check(vtAfter[..284].SequenceEqual(vt[..284]) && vtAfter[284..].SequenceEqual(after[7..]),
    "VT header preserved while patching the same RGB values");
vt[7] = 3;
Reject(vt, "invalid stack count");
CommitCases.Run(original, selected, before, Check);
foreach(var file in args){var bytes=File.ReadAllBytes(file);var patched=BridgeAssetPaletteSurface.Apply(bytes,selected);Check(!ReferenceEquals(bytes,patched),"actual native Surface RGB patch "+Path.GetFileName(file));Check(ReferenceEquals(patched,BridgeAssetPaletteSurface.Apply(patched,selected)),"actual native Surface second patch no-op "+Path.GetFileName(file));Check(File.ReadAllBytes(file).SequenceEqual(bytes),"actual native Surface source unchanged "+Path.GetFileName(file));}
Console.WriteLine($"{checks} assertions passed. Managed native boundary doubles; not an in-game refresh or full self-check test.");
