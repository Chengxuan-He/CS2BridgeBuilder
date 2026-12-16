using BridgeBuilder.Runtime;
using System.Text;

// Minimal native envelopes. Pixel/index data is not decoded by dependency inspection.
internal static class NativePayloadCheck
{
    internal static byte[] Prefab(string text)
    {
        using var output = new MemoryStream();
        using var w = new BinaryWriter(output);
        void Write(string s) { w.Write((byte)1); w.Write(s.Length); w.Write(Encoding.Unicode.GetBytes(s)); }
        w.Write((byte)2); w.Write((byte)47); w.Write(0); Write("Game.Prefabs.NetSectionPrefab, Game");
        w.Write(0);
        w.Write((byte)6); w.Write(1L); w.Write((byte)4); w.Write((byte)46);
        w.Write((byte)39); Write("m_Name"); Write(text);
        w.Write((byte)5); w.Write((byte)7); w.Write((byte)5);
        return output.ToArray();
    }

    internal static byte[] Geometry(bool shapes = false)
    {
        using var output = new MemoryStream();
        using var w = new BinaryWriter(output);
        w.Write((ushort)1); w.Write(1); w.Write(shapes ? 259 : 3);
        w.Write(new byte[12]); w.Write(12); w.Write(new byte[13 * 4]);
        w.Write(6); w.Write(0); w.Write(3); w.Write(3); w.Write(1);
        w.Write(new byte[40 + 6 + 12]);
        if (shapes) { w.Write(4); w.Write(new byte[24 + 4]); }
        return output.ToArray();
    }

    internal static byte[] VTTexture(int levels = 3)
    {
        using var output = new MemoryStream();
        using var w = new BinaryWriter(output);
        w.Write((ushort)1); w.Write((byte)255); w.Write(new byte[16]);
        w.Write((ushort)0); w.Write((ushort)512); w.Write((ushort)1024); w.Write((ushort)1024);
        w.Write((ushort)levels); w.Write(new byte[]{11,108,2,1,16});
        w.Write(4); w.Write(0); w.Write(2); w.Write(4); w.Write(8); w.Write(new byte[8]);
        return output.ToArray();
    }

    internal static byte[] VTSurface()
    {
        var bytes = new byte[498 + 4 + 8 + 4];
        void Set(int offset, int value) => BitConverter.GetBytes(value).CopyTo(bytes, offset);
        bytes[0] = 1; Set(18, 512); Set(26, 512); Set(30, 512); Set(34, 1); Set(46, 502);
        Set(50, 1); bytes[106] = 1; Set(122, 4); Set(126, 3);
        Set(490, 1); Set(494, 510); Set(510, 8);
        return bytes;
    }

    internal static void Run()
    {
        CheckTextures();
        var raw = new byte[18 + 16 + 16 + 16];
        FixturePersistence.Texture()[..14].CopyTo(raw, 0);
        raw[8] = 3; raw[9] = 109; BitConverter.GetBytes(-1).CopyTo(raw, 14);
        foreach (var (ext, bytes) in new[] { (".Prefab", Prefab("CID:" + new string('a',32))),
                     (".Geometry", Geometry()), (".Geometry", Geometry(true)), (".Texture", raw),
                     (".VTTexture", VTTexture()), (".VTSurface", VTSurface()) })
        {
            if (!BridgeDependencyPersistence.CompletePayload(ext, bytes, out var levels))
                throw new Exception("Complete envelope rejected: " + ext);
            if (levels != (ext is ".VTTexture" or ".VTSurface" ? 3 : 0))
                throw new Exception("Incorrect native mip count: " + ext);
            for (int i = 0; i < bytes.Length; i++)
                if (BridgeDependencyPersistence.CompletePayload(ext, bytes[..i], out _))
                    throw new Exception("Truncated " + ext + " accepted: " + i);
            Console.WriteLine($"PASS {ext} rejects all {bytes.Length} strict prefixes");
        }
        var vt = VTTexture();
        BitConverter.GetBytes(int.MaxValue).CopyTo(vt, 42);
        var surface = VTSurface();
        BitConverter.GetBytes(int.MaxValue).CopyTo(surface, 510);
        if (BridgeDependencyPersistence.CompletePayload(".VTTexture", vt, out _) ||
            BridgeDependencyPersistence.CompletePayload(".VTSurface", surface, out _))
            throw new Exception("Out-of-bounds tile directory accepted");
    }

    private static void CheckTextures()
    {
        static byte[] Raw(int version, int w, int h, byte levels, byte format, int length,
            string legacy = "", byte dimension = 2, int depth = 1)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write((ushort)version); writer.Write((ushort)w); writer.Write((ushort)h);
            if (version >= 4) writer.Write((ushort)depth);
            writer.Write(levels);
            if (version < 3) writer.Write(legacy);
            else writer.Write(format);
            if (version >= 4) writer.Write(dimension);
            if (version >= 2) writer.Write(new byte[] { 2, 1, 16 });
            if (version >= 5) writer.Write(-1);
            writer.Write(new byte[length]);
            return stream.ToArray();
        }
        static void Expect(byte[] bytes, bool valid, string label)
        {
            if (BridgeDependencyPersistence.CompletePayload(".Texture", bytes, out _) != valid)
                throw new Exception($"Texture {label} expected valid={valid}, length={bytes.Length}");
        }
        static void Complete(byte[] bytes, string label)
        {
            Expect(bytes, true, label);
            for (int size = 0; size < bytes.Length; size++) Expect(bytes[..size], false, label);
            Expect(bytes.Append((byte)0).ToArray(), false, label + " trailing data");
        }

        // Odd dimensions, partial chains, sub-block mips, array slices and legacy names.
        for (int version = 1; version <= 5; version++)
            Complete(Raw(version, 7, 5, 3, 109, 96, "RGBA_BC7_UNorm"), $"v{version} BC7");
        Complete(Raw(1, 8, 4, 2, 96, 24, "RGB_DXT1_SRGB"), "legacy DXT1 alias");
        Complete(Raw(2, 3, 2, 2, 48, 56, "R16G16B16A16_SFloat"), "legacy half");
        Complete(Raw(3, 4, 1, 3, 8, 28), "byte RGBA");
        Complete(Raw(4, 7, 5, 3, 109, 288, dimension: 5, depth: 3), "array BC7");
        Complete(Raw(5, 9, 1, 2, 102, 64, dimension: 5, depth: 2), "partial array BC4");
        Complete(Raw(5, 5, 7, 1, 131, 32), "ASTC 5x5");
        Complete(Raw(5, 4, 4, 1, 8, 64, dimension: 5), "one-layer array");
        Expect(Raw(1, 1, 1, 1, 0, 4, "Unsupported"), false, "unknown name");
        Expect(Raw(2, 1, 1, 1, 0, 4, "R8_SRGB,R8_UNorm"), false, "multiple names");
        Expect(Raw(3, 1, 1, 1, 255, 4), false, "unknown format");
        Expect(Raw(0, 4, 4, 1, 8, 64, "R8G8B8A8_UNorm"), false, "version zero");
        Expect(Raw(6, 4, 4, 1, 8, 64), false, "unknown version");
        Expect(Raw(4, 4, 4, 1, 109, 16, depth: 2), false, "2D BC7 with wrong depth");
        Expect(Raw(5, 4, 4, 1, 109, 16, dimension: 5, depth: 2), false, "missing slice");
        Expect(Raw(5, 4, 4, 1, 109, 16, dimension: 5, depth: 0), false, "zero slices");
        Expect(Raw(5, 4, 4, 1, 109, 16, dimension: 3), false, "unsupported dimension");
        Expect(Raw(5, 1, 1, 2, 109, 32), false, "excess mips");
        Expect(Raw(5, 1, 1, 0, 109, 16), false, "zero mips");
        Expect(Raw(5, 0, 4, 1, 8, 1), false, "zero width");
        Expect(Raw(5, 65535, 65535, 1, 52, 16, dimension: 5, depth: 65535), false, "size overflow");

        var packed = FixturePersistence.Texture();
        Complete(packed, "v5 Zstandard");
        foreach (int field in new[] { 2, 4, 6, 8, 14, 18, 23, 24, 60 })
        {
            var changed = packed.ToArray();
            changed[field] ^= 1;
            Expect(changed, false, "packed field at " + field);
        }
        for (int size = 19; size < packed.Length; size++)
        {
            var cut = packed[..size];
            BitConverter.GetBytes(size - 18).CopyTo(cut, 14);
            Expect(cut, false, "short frame with adjusted packed length");
        }
        // A two-byte frame content size stores its length minus 256.
        var run = Raw(5, 8, 8, 1, 8, 0).Concat(new byte[] {
            0x28, 0xb5, 0x2f, 0xfd, 0x60, 0, 0, 3, 8, 0, 0 }).ToArray();
        BitConverter.GetBytes(run.Length - 18).CopyTo(run, 14);
        Complete(run, "two-byte Zstandard content size");
        run[25] = 11;
        Expect(run, false, "decoded run exceeds declared content size");
        packed[4] = 2; packed[6] = 2; packed[10] = 5;
        Complete(packed, "v5 Zstandard array");
        packed[6] = 3;
        Expect(packed, false, "compressed array missing slice");
        Console.WriteLine("PASS Texture v1-v5, array slices, mip sizes, block rounding, Zstandard and strict prefixes");
    }
}
