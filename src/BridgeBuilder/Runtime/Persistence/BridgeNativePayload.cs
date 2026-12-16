using System;
using System.Collections.Generic;
using System.IO;

namespace BridgeBuilder.Runtime;

// Structural checks at the file boundary only. Never deserialize a Prefab,
// allocate its declared arrays or decompress graphics data during inspection.
internal static class BridgeNativePayload
{
    // Colossal.OdinSerializer.BinaryEntryType. A complete reference root must
    // close at a token boundary, including any nested struct and array entries.
    internal static bool BinaryPrefab(byte[] bytes)
    {
        if (bytes.Length < 2 || bytes[0] != 2 || bytes[1] != 47) return false;
        var ends = new Stack<byte>();
        int pos = 0;
        bool Skip(long length)
        {
            if (length < 0 || length > bytes.Length - pos) return false;
            pos += (int)length;
            return true;
        }
        bool Text()
        {
            if (!Skip(5)) return false;
            int wide = bytes[pos - 5];
            return wide <= 1 && Skip((1L + wide) * BitConverter.ToInt32(bytes, pos - 4));
        }

        while (pos < bytes.Length)
        {
            byte tag = bytes[pos++];
            // Named entries are odd except for the later external string tag.
            if ((tag == 50 || tag <= 46 && (tag & 1) != 0 && tag != 5 && tag != 7) && !Text()) return false;
            switch (tag)
            {
                case 1: case 2: case 3: case 4:
                    if (!Skip(1)) return false;
                    byte type = bytes[pos - 1];
                    if (type != 46 && (type != 47 && type != 48 || !Skip(4) || type == 47 && !Text())) return false;
                    if (tag <= 2 && !Skip(4)) return false;
                    ends.Push(5);
                    break;
                case 6:
                    if (!Skip(8) || BitConverter.ToInt64(bytes, pos - 8) < 0) return false;
                    ends.Push(7);
                    break;
                case 5: case 7:
                    if (ends.Count == 0 || ends.Pop() != tag) return false;
                    if (ends.Count == 0) return pos == bytes.Length;
                    break;
                case 8:
                    if (!Skip(8)) return false;
                    int count = BitConverter.ToInt32(bytes, pos - 8), size = BitConverter.ToInt32(bytes, pos - 4);
                    if (size <= 0 || !Skip((long)count * size)) return false;
                    break;
                case 39: case 40: case 50: case 51:
                    if (!Text()) return false;
                    break;
                default:
                    int width = tag switch
                    {
                        45 or 46 => 0, 15 or 16 or 17 or 18 or 43 or 44 => 1,
                        19 or 20 or 21 or 22 or 37 or 38 => 2,
                        9 or 10 or 11 or 12 or 23 or 24 or 25 or 26 or 31 or 32 => 4,
                        27 or 28 or 29 or 30 or 33 or 34 => 8,
                        13 or 14 or 35 or 36 or 41 or 42 => 16,
                        _ => -1
                    };
                    if (!Skip(width)) return false;
                    break;
            }
        }
        return false;
    }

    // GeometryAssetSave writes a 10-byte prefix, 88-byte MeshInfoHeaders,
    // 40-byte SubMeshInfos, index/attribute buffers and optional shape data.
    // The normal owned-file path only needs to read the headers and sizes.
    internal static bool Geometry(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        long length = stream.Length - stream.Position;
        if (length < 10 || reader.ReadUInt16() != 1) return false;
        int meshes = reader.ReadInt32();
        bool shapes = (reader.ReadUInt32() & 0xfff00u) != 0;
        long end = 10 + 88L * meshes;
        if (meshes < 1 || meshes > 1000 || end > length) return false;
        for (int mesh = 0; mesh < meshes; mesh++)
        {
            reader.ReadUInt64(); reader.ReadUInt32(); // attribute formats and dimensions
            for (int i = 0; i < 15; i++)
            {
                int size = reader.ReadInt32(); // 14 attributes then indices
                if (size < 0 || i == 14 && size == 0) return false;
                end += size;
            }
            reader.ReadUInt32();
            int vertices = reader.ReadInt32(), indices = reader.ReadInt32(), parts = reader.ReadInt32();
            if (vertices < 1 || vertices > 100000000 || indices < 1 || indices > 100000000 ||
                parts < 1 || parts > 1000) return false;
            end += 40L * parts;
        }
        if (!shapes) return end == length;
        if (end + 28L * meshes > length) return false;
        stream.Position = stream.Length - length + end;
        for (int mesh = 0; mesh < meshes; mesh++)
        {
            int size = reader.ReadInt32();
            if (size < 0) return false;
            end += 28L + size; // size field and two float3 extents
        }
        return end == length;
    }

    // TextureAsset.ReadHeader stores a GraphicsFormat name in v1/v2 and a byte
    // from v3. These wire names (including both legacy DXT1 aliases) keep this
    // disk check independent of the Unity renderer and available before loading.
    private enum TextureFormat
    {
        R8_SRGB = 1, R8G8_SRGB, R8G8B8_SRGB, R8G8B8A8_SRGB,
        R8_UNorm, R8G8_UNorm, R8G8B8_UNorm, R8G8B8A8_UNorm,
        R8_SNorm, R8G8_SNorm, R8G8B8_SNorm, R8G8B8A8_SNorm,
        R8_UInt, R8G8_UInt, R8G8B8_UInt, R8G8B8A8_UInt,
        R8_SInt, R8G8_SInt, R8G8B8_SInt, R8G8B8A8_SInt,
        R16_UNorm = 21, R16G16_UNorm, R16G16B16_UNorm, R16G16B16A16_UNorm,
        R16_SNorm, R16G16_SNorm, R16G16B16_SNorm, R16G16B16A16_SNorm,
        R16_UInt, R16G16_UInt, R16G16B16_UInt, R16G16B16A16_UInt,
        R16_SInt, R16G16_SInt, R16G16B16_SInt, R16G16B16A16_SInt,
        R32_UInt = 37, R32G32_UInt, R32G32B32_UInt, R32G32B32A32_UInt,
        R32_SInt, R32G32_SInt, R32G32B32_SInt, R32G32B32A32_SInt,
        R16_SFloat = 45, R16G16_SFloat, R16G16B16_SFloat, R16G16B16A16_SFloat,
        R32_SFloat, R32G32_SFloat, R32G32B32_SFloat, R32G32B32A32_SFloat,
        B8G8R8_SRGB = 56, B8G8R8A8_SRGB, B8G8R8_UNorm, B8G8R8A8_UNorm,
        B8G8R8_SNorm, B8G8R8A8_SNorm, B8G8R8_UInt, B8G8R8A8_UInt, B8G8R8_SInt, B8G8R8A8_SInt,
        R4G4B4A4_UNormPack16 = 66, B4G4R4A4_UNormPack16, R5G6B5_UNormPack16, B5G6R5_UNormPack16,
        R5G5B5A1_UNormPack16, B5G5R5A1_UNormPack16, A1R5G5B5_UNormPack16,
        E5B9G9R9_UFloatPack32 = 73, B10G11R11_UFloatPack32, A2B10G10R10_UNormPack32,
        A2B10G10R10_UIntPack32, A2B10G10R10_SIntPack32, A2R10G10B10_UNormPack32,
        A2R10G10B10_UIntPack32, A2R10G10B10_SIntPack32, A2R10G10B10_XRSRGBPack32,
        A2R10G10B10_XRUNormPack32, R10G10B10_XRSRGBPack32, R10G10B10_XRUNormPack32,
        A10R10G10B10_XRSRGBPack32, A10R10G10B10_XRUNormPack32,
        D16_UNorm = 90, D24_UNorm, D24_UNorm_S8_UInt, D32_SFloat, D32_SFloat_S8_UInt, S8_UInt,
        RGB_DXT1_SRGB = 96, RGBA_DXT1_SRGB = 96, RGB_DXT1_UNorm = 97, RGBA_DXT1_UNorm = 97,
        RGBA_DXT3_SRGB, RGBA_DXT3_UNorm, RGBA_DXT5_SRGB, RGBA_DXT5_UNorm,
        R_BC4_UNorm, R_BC4_SNorm, RG_BC5_UNorm, RG_BC5_SNorm, RGB_BC6H_UFloat, RGB_BC6H_SFloat,
        RGBA_BC7_SRGB, RGBA_BC7_UNorm,
        RGB_PVRTC_2Bpp_SRGB = 110, RGB_PVRTC_2Bpp_UNorm, RGB_PVRTC_4Bpp_SRGB, RGB_PVRTC_4Bpp_UNorm,
        RGBA_PVRTC_2Bpp_SRGB, RGBA_PVRTC_2Bpp_UNorm, RGBA_PVRTC_4Bpp_SRGB, RGBA_PVRTC_4Bpp_UNorm,
        RGB_ETC_UNorm = 118, RGB_ETC2_SRGB, RGB_ETC2_UNorm, RGB_A1_ETC2_SRGB, RGB_A1_ETC2_UNorm,
        RGBA_ETC2_SRGB, RGBA_ETC2_UNorm, R_EAC_UNorm, R_EAC_SNorm, RG_EAC_UNorm, RG_EAC_SNorm,
        RGBA_ASTC4X4_SRGB = 129, RGBA_ASTC4X4_UNorm, RGBA_ASTC5X5_SRGB, RGBA_ASTC5X5_UNorm,
        RGBA_ASTC6X6_SRGB, RGBA_ASTC6X6_UNorm, RGBA_ASTC8X8_SRGB, RGBA_ASTC8X8_UNorm,
        RGBA_ASTC10X10_SRGB, RGBA_ASTC10X10_UNorm, RGBA_ASTC12X12_SRGB, RGBA_ASTC12X12_UNorm,
        YUV2, RGBA_ASTC4X4_UFloat = 145, RGBA_ASTC5X5_UFloat, RGBA_ASTC6X6_UFloat,
        RGBA_ASTC8X8_UFloat, RGBA_ASTC10X10_UFloat, RGBA_ASTC12X12_UFloat, D16_UNorm_S8_UInt
    }

    internal static bool Texture(byte[] bytes)
    {
        if (bytes.Length < 8) return false;
        int version = BitConverter.ToUInt16(bytes, 0);
        int width = BitConverter.ToUInt16(bytes, 2), height = BitConverter.ToUInt16(bytes, 4);
        if (version is < 1 or > 5 || width == 0 || height == 0) return false;
        if (version >= 4 && bytes.Length < 14) return false;
        int depth = version >= 4 ? BitConverter.ToUInt16(bytes, 6) : 1;
        int pos = version >= 4 ? 8 : 6;
        int levels = bytes[pos++], format = bytes[pos++];
        if (version < 3)
        {
            // BinaryWriter's 7-bit byte count fits one byte for every native name.
            int length = format;
            if (length is 0 or > 127 || length > bytes.Length - pos) return false;
            string name = System.Text.Encoding.ASCII.GetString(bytes, pos, length);
            if (name.IndexOf(',') >= 0 || !Enum.TryParse<TextureFormat>(name, out var value)) return false;
            format = (int)value;
            pos += length;
        }
        int dimension = version >= 4 ? bytes[pos++] : 2;
        if (version >= 2) pos += 3; // filter, wrap and anisotropy
        if (format is < 1 or > 151 || levels == 0 || depth == 0) return false;
        if (dimension is not (2 or 5) || dimension == 2 && depth != 1) return false;
        // Every array slice retains the entire chain. Only width and height shrink.
        long size = 0;
        for (int level = 0; level < levels; level++)
        {
            long mip = TextureMipSize(format, width, height);
            if (mip <= 0) return false;
            size += mip * depth;
            if (size > int.MaxValue) return false;
            if (width == 1 && height == 1 && level + 1 < levels) return false;
            width = Math.Max(1, width / 2);
            height = Math.Max(1, height / 2);
        }
        if (version < 5) return size == bytes.Length - pos;
        if (bytes.Length - pos < 4) return false;
        int packed = BitConverter.ToInt32(bytes, pos);
        pos += 4;
        if (packed == -1) return size == bytes.Length - pos;
        return packed > 0 && packed == bytes.Length - pos && TextureFrame(bytes, pos, size);
    }

    // GraphicsFormat byte layout. Round each mip separately, including the
    // final partial block and PVRTC's minimum two-by-two block footprint.
    private static long TextureMipSize(int format, int width, int height)
    {
        long Blocks(int w, int h, int bytes, int minimum = 1) =>
            (long)Math.Max(minimum, (width + w - 1) / w) * Math.Max(minimum, (height + h - 1) / h) * bytes;
        int channels = (format - 1) % 4 + 1;
        int stride = format switch
        {
            >= 1 and <= 20 => channels,
            >= 21 and <= 36 or >= 45 and <= 48 => 2 * channels,
            >= 37 and <= 44 or >= 49 and <= 52 => 4 * channels,
            >= 56 and <= 65 => 3 + (format & 1),
            >= 66 and <= 72 or 90 => 2,
            >= 73 and <= 86 or 91 or 92 or 93 or 151 => 4,
            94 => 8, 95 => 1,
            _ => 0
        };
        if (stride != 0) return (long)width * height * stride;
        if (format is >= 96 and <= 109 or >= 118 and <= 128)
            return Blocks(4, 4, format is 96 or 97 or 102 or 103 or >= 118 and <= 122 or 125 or 126 ? 8 : 16);
        if (format is >= 110 and <= 117)
            return Blocks(format is 110 or 111 or 114 or 115 ? 8 : 4, 4, 8, 2);
        if (format == 141) return Blocks(2, 1, 4);
        if (format is >= 129 and <= 140 or >= 145 and <= 150)
        {
            int extent = (format < 145 ? (format - 129) / 2 : format - 145) switch
            { 0 => 4, 1 => 5, 2 => 6, 3 => 8, 4 => 10, _ => 12 };
            return Blocks(extent, extent, 16);
        }
        return 0;
    }

    // TextureAsset.Save(compress:true) writes one Zstandard frame. Compare its
    // content size with the mip chain and walk block envelopes without inflating.
    private static bool TextureFrame(byte[] bytes, int pos, long expected)
    {
        if (bytes.Length - pos < 6 || BitConverter.ToUInt32(bytes, pos) != 0xfd2fb528u) return false;
        int flags = bytes[pos + 4];
        bool single = (flags & 0x20) != 0;
        if ((flags & 8) != 0) return false;
        pos += single ? 5 : 6; // magic, descriptor and optional window
        int dictionary = (flags & 3) switch { 0 => 0, 1 => 1, 2 => 2, _ => 4 };
        int sizeBytes = 1 << (flags >> 6);
        if (sizeBytes == 1 && !single || bytes.Length - pos < dictionary + sizeBytes) return false;
        for (int i = 0; i < dictionary; i++)
            if (bytes[pos++] != 0) return false; // the native reader has no external dictionary
        ulong size = 0;
        for (int i = 0; i < sizeBytes; i++) size |= (ulong)bytes[pos++] << (8 * i);
        if (sizeBytes == 2) size += 256;
        if (size != (ulong)expected) return false;
        int end = bytes.Length - ((flags & 4) == 0 ? 0 : 4);
        long known = 0, possible = 0;
        bool last;
        do
        {
            if (end - pos < 3) return false;
            int block = bytes[pos] | bytes[pos + 1] << 8 | bytes[pos + 2] << 16;
            pos += 3;
            last = (block & 1) != 0;
            int kind = (block >> 1) & 3, count = block >> 3;
            if (kind == 3 || count > 131072 || kind == 2 && count == 0) return false;
            if (kind == 2) possible += 131072;
            else known += count;
            int stored = kind == 1 ? 1 : count;
            if (stored > end - pos) return false;
            pos += stored;
        } while (!last);
        return pos == end && known <= expected && known + possible >= expected;
    }

    // VT tables store cumulative compressed sizes relative to the tile area.
    private static bool Tiles(byte[] bytes, ref int table, int count, long available)
    {
        if (count < 0 || count > (bytes.Length - table) / 4) return false;
        int end = 0;
        for (int i = 0; i < count; i++, table += 4)
        {
            int next = BitConverter.ToInt32(bytes, table);
            if (next <= end || next > available) return false;
            end = next;
        }
        return end == available;
    }

    // Keep TryRequiredLevels usable on short header-only native streams.
    internal static bool VirtualTexture(byte[] bytes, bool surface, out int midMipLevels)
    {
        using var stream = new MemoryStream(bytes, false);
        if (!BridgeMidMipReferences.TryRequiredLevels(stream, surface, out midMipLevels, out _)) return false;
        int Read(int at) => BitConverter.ToInt32(bytes, at);
        if (!surface)
        {
            int header = (int)stream.Position, tail = Read(header - 4);
            if (tail < 0 || tail > bytes.Length - header - 4) return false;
            int table = header + tail, count = Read(table);
            table += 4;
            // VTTextureAsset.Save stores a single sized block for format 1.
            int format = BitConverter.ToUInt16(bytes, header - 19);
            if (format == 1) return count > 0 && count == bytes.Length - table;
            return format == 0 && count > 0 && Tiles(bytes, ref table, count, bytes.Length - table - 4L * count);
        }

        // VTSurfaceDataHandler: compressed and high mip offsets are relative
        // to the end of the header. Tiles and the footer use absolute offsets.
        const int start = 498;
        int stacks = Read(490), footer = Read(494);
        if (footer < start || footer > bytes.Length) return false;
        int cursor = footer;
        long end = start;
        for (int stack = 0; stack < stacks; stack++)
        {
            int at = 26 + stack * 40, layers = Read(at + 24);
            if (start + (long)Read(at + 12) != end) return false;
            bool tiled = false;
            long high = 0;
            for (int layer = 0; layer < layers; layer++)
            {
                int p = 106 + (stack * 4 + layer) * 48;
                if (bytes[p] == 0) continue;
                int format = BitConverter.ToUInt16(bytes, p + 8);
                if (format == 0)
                {
                    if (Read(p + 16) < 0) return false;
                    high += Read(p + 16);
                    tiled = true;
                }
                else if (format == 1 && Read(p + 28) > 0) end += Read(p + 28);
                else return false;
            }
            if (start + (long)Read(at + 16) != end) return false;
            end += high;
            int first = Read(at + 20), limit = stack + 1 == stacks ? footer : Read(at + 60);
            if (first < end || limit > footer || !Tiles(bytes, ref cursor, tiled ? Read(at + 8) : 0, (long)limit - first)) return false;
        }
        return cursor == bytes.Length && end == (stacks == 0 ? footer : Read(46));
    }
}
