using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BridgeBuilder.Runtime;

// Native Surface v1 IO transformation. Unrelated dictionary/VT bytes are retained verbatim.
internal static class BridgeReceiverSurfaceFormat
{
    internal static byte[] Upgrade(byte[] input)
    {
        using var stream = new MemoryStream(input, false);
        using var reader = new BinaryReader(stream, Encoding.UTF8);
        if (reader.ReadUInt16() != 1) throw new InvalidDataException("Unsupported receiver Surface version.");
        reader.ReadInt32();
        if (reader.ReadBoolean())
        {
            int stacks = reader.ReadInt32();
            if (stacks < 0 || stacks > 2) throw new InvalidDataException("Invalid receiver VT stack count.");
            Skip(272); if (Present()) Skip(16);
        }
        int floatStart = (int)stream.Position;
        var floats = new List<(string Key, float Value)>();
        if (Present()) for (int n = Count(); n > 0; n--) floats.Add((reader.ReadString(), reader.ReadSingle()));
        int floatEnd = (int)stream.Position;
        Dictionary(4); Dictionary(16); Dictionary(16);
        if (Present()) for (int n = Count(); n > 0; n--) { reader.ReadString(); if (Present()) Skip(16); }
        int keywordStart = (int)stream.Position;
        var keywords = new List<string>();
        if (Present()) for (int n = Count(); n > 0; n--) keywords.Add(reader.ReadString());
        if (stream.Position != stream.Length) throw new InvalidDataException("Unexpected receiver Surface trailing data.");
        if (floats.Any(p => p.Key == "_SupportDecals" && p.Value == 1f) && !keywords.Contains("_DISABLE_DECALS")) return input;
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output, Encoding.UTF8);
        writer.Write(input, 0, floatStart);
        writer.Write((byte)255); writer.Write(floats.Count + (floats.Any(p => p.Key == "_SupportDecals") ? 0 : 1));
        foreach (var pair in floats) { writer.Write(pair.Key); writer.Write(pair.Key == "_SupportDecals" ? 1f : pair.Value); }
        if (!floats.Any(p => p.Key == "_SupportDecals")) { writer.Write("_SupportDecals"); writer.Write(1f); }
        writer.Write(input, floatEnd, keywordStart - floatEnd);
        keywords.RemoveAll(k => k == "_DISABLE_DECALS");
        writer.Write((byte)255); writer.Write(keywords.Count); foreach (var keyword in keywords) writer.Write(keyword);
        return output.ToArray();

        bool Present() { byte marker = reader.ReadByte(); if (marker != 0 && marker != 255) throw new InvalidDataException("Invalid Surface null marker."); return marker != 0; }
        int Count() { int count = reader.ReadInt32(); if (count < 0 || count > stream.Length - stream.Position) throw new InvalidDataException("Invalid Surface collection size."); return count; }
        void Skip(int count) { if (count > stream.Length - stream.Position) throw new EndOfStreamException(); stream.Position += count; }
        void Dictionary(int size) { if (Present()) for (int n = Count(); n > 0; n--) { reader.ReadString(); Skip(size); } }
    }
}
