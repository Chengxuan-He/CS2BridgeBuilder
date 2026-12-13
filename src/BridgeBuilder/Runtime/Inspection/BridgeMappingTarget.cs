using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using static BridgeBuilder.Runtime.BridgeFileAccess;

namespace BridgeBuilder.Runtime;

// Inspect a link itself before opening its target. GetFinalPathNameByHandle and
// Directory.Exists would already have followed a UNC or mapped-drive redirect.
internal static class BridgeMappingTarget
{
    internal static string Local(string link)
    {
        var visited = new HashSet<string>(PathComparer);
        string Resolve(string path)
        {
            if (visited.Count >= 64 || !visited.Add(path))
                throw new IOException("Directory mapping cycle: " + path);
            var value = ReadLink(path);
            if (value.StartsWith(@"\??\", StringComparison.Ordinal)) value = value.Substring(4);
            value = Logical(value);
            if (value.StartsWith(@"\\", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal)
                || value.StartsWith(@"UNC\", StringComparison.OrdinalIgnoreCase))
                throw new IOException("Remote bridge mapping: " + path);
            var full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, value));
            string root = Path.GetPathRoot(full)!;
            if (Path.DirectorySeparatorChar == '\\' &&
                (root.Length != 3 || root[1] != ':' || GetDriveTypeW(root) is not (2 or 3 or 6)))
                throw new IOException("Non-local bridge mapping: " + path);
            string current = root;
            foreach (string part in full.Substring(root.Length).Split(Path.DirectorySeparatorChar))
            {
                current = Path.Combine(current, part);
                var attributes = File.GetAttributes(Native(current));
                if ((attributes & FileAttributes.ReparsePoint) != 0) current = Resolve(current);
                else if ((attributes & FileAttributes.Directory) == 0)
                    throw new IOException("Directory link target is a file: " + current);
            }
            visited.Remove(path);
            return Physical(current);
        }
        return Resolve(link);
    }

    private static string ReadLink(string path)
    {
        var data = new byte[16384];
        if (Path.DirectorySeparatorChar != '\\')
        {
            long length = readlink(path, data, (UIntPtr)data.Length).ToInt64();
            if (length <= 0 || length >= data.Length) throw new IOException("Cannot read directory link: " + path);
            return new UTF8Encoding(false, true).GetString(data, 0, (int)length);
        }

        // FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT.
        using var handle = CreateFileW(Native(path), 0, 7, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
        if (handle.IsInvalid) ThrowNativePathError(path);
        if (!DeviceIoControl(handle, 0x000900A8, IntPtr.Zero, 0, data, data.Length, out int used, IntPtr.Zero))
            ThrowNativePathError(path);
        // FSCTL_GET_REPARSE_POINT returns the substitute name as a UTF-16 byte range.
        int start = BitConverter.ToUInt32(data, 0) switch
        {
            0xA0000003 => 16, // junction
            0xA000000C => 20, // symbolic link
            _ => throw new IOException("Unsupported bridge mapping: " + path)
        };
        start += BitConverter.ToUInt16(data, 8);
        int count = BitConverter.ToUInt16(data, 10);
        if (count == 0 || start + count > used) throw new IOException("Invalid directory mapping: " + path);
        return Encoding.Unicode.GetString(data, start, count);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetDriveTypeW(string root);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle handle, uint code,
        IntPtr input, int inputLength, [Out] byte[] output, int capacity, out int used, IntPtr overlapped);
    [DllImport("libc", SetLastError = true)]
    private static extern IntPtr readlink(string path, byte[] target, UIntPtr size);
}
