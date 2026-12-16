using System;
using System.IO;
using Game.Rendering;

namespace BridgeBuilder.Runtime;

// Patch only the three existing linear RGB vectors in a native Surface v1 payload.
// Alpha, descriptor identity, texture references and every other byte remain unchanged.
internal static class BridgeAssetPaletteSurface
{
    internal static byte[] Apply(byte[] input, ColorSet palette)
    {
        // Locate the editable v1 vectors in the same parse that checks the entire
        // file, including the textures and keywords following these vectors.
        var positions = new[] { -1, -1, -1 };
        void Locate(string name, int offset)
        {
            int channel = name switch
            {
                "_BridgeBuilderPalette0" => 0,
                "_BridgeBuilderPalette1" => 1,
                "_BridgeBuilderPalette2" => 2,
                _ => -1
            };
            if (channel < 0) return;
            if (positions[channel] >= 0)
                throw new InvalidDataException("Duplicate native palette vector: " + name);
            positions[channel] = offset;
        }
        if (!BridgeSurfaceReferences.TryRead(input, (_, _) => false, out _, out var error, Locate))
            throw new InvalidDataException(error);
        byte[]? output = null;
        for (int channel = 0; channel < 3; channel++)
        {
            if (positions[channel] < 0)
                throw new InvalidDataException("Network palette Surface lacks required current-format vectors.");
            var color = palette[channel].linear;
            var values = new[] { color.r, color.g, color.b };
            for (int component = 0; component < 3; component++)
            {
                int offset = positions[channel] + component * 4;
                if (BitConverter.ToSingle(input, offset) == values[component]) continue;
                output ??= (byte[])input.Clone();
                Buffer.BlockCopy(BitConverter.GetBytes(values[component]), 0, output, offset, 4);
            }
        }
        return output ?? input;
    }
}
