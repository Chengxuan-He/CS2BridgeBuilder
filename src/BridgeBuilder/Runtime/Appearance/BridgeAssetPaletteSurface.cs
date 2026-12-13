using System;
using System.IO;
using System.Text;
using Game.Rendering;

namespace BridgeBuilder.Runtime;

// Patch only the three existing linear RGB vectors in a native Surface v1 payload.
// Alpha, descriptor identity, texture references and every other byte remain unchanged.
internal static class BridgeAssetPaletteSurface
{
    internal static byte[] Apply(byte[] input, ColorSet palette)
    {
        // The three vectors precede textures and keywords. A truncated suffix
        // must fail the edit before any descriptor in this batch is replaced.
        if (!BridgeSurfaceReferences.TryRead(input, (_, _) => false, out _, out var error))
            throw new InvalidDataException(error);
        using var stream = new MemoryStream(input, false);
        using var reader = new BinaryReader(stream, Encoding.UTF8);
        if (reader.ReadUInt16() != 1) throw new InvalidDataException("Unsupported palette Surface version.");
        reader.ReadInt32();
        if (reader.ReadBoolean())
        {
            int stacks = reader.ReadInt32();
            if (stacks < 0 || stacks > 2) throw new InvalidDataException("Invalid Surface VT stack count.");
            Skip(272); if (Present()) Skip(16);
        }
        Dictionary(4); Dictionary(4); // Native order: floats, ints, vectors, colors.
        byte[]? output = null; int channels = 0;
        if (Present()) for (int n = Count(); n > 0; n--)
        {
            string name = reader.ReadString();
            int position = (int)stream.Position;
            Skip(16);
            for (int channel = 0; channel < 3; channel++)
            {
                if (name != "_BridgeBuilderPalette" + channel) continue;
                if ((channels & (1 << channel)) != 0)
                    throw new InvalidDataException("Duplicate native palette vector: " + name);
                channels |= 1 << channel;
                var color = palette[channel].linear;
                if (!BridgeAppearanceState.Finite(color)) throw new InvalidDataException("Invalid linear bridge palette.");
                var values = new[] { color.r, color.g, color.b };
                for (int component = 0; component < 3; component++)
                {
                    int offset = position + component * 4;
                    if (BitConverter.ToSingle(input, offset) == values[component]) continue;
                    output ??= (byte[])input.Clone();
                    Buffer.BlockCopy(BitConverter.GetBytes(values[component]), 0, output, offset, 4);
                }
            }
        }
        if (channels != 7) throw new InvalidDataException("Network palette Surface lacks required current-format vectors.");
        return output ?? input;
        bool Present() { byte marker = reader.ReadByte(); if (marker != 0 && marker != 255) throw new InvalidDataException("Invalid Surface marker."); return marker != 0; }
        int Count() { int count = reader.ReadInt32(); if (count < 0 || count > stream.Length - stream.Position) throw new InvalidDataException("Invalid Surface collection size."); return count; }
        void Skip(int count) { if (count > stream.Length - stream.Position) throw new EndOfStreamException(); stream.Position += count; }
        void Dictionary(int size) { if (Present()) for (int n = Count(); n > 0; n--) { reader.ReadString(); Skip(size); } }
    }
}
