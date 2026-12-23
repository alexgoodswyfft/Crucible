using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Crucible.Infrastructure;

internal static partial class BuildInputFile
{
    private const int UnixTypeMask = 0xf000;
    private const int UnixRegular = 0x8000;

    // Check before opening: on Unix an open on a FIFO can block waiting for a writer.
    // These checks assume the API's source is stable until the copy finishes.
    public static bool IsOrdinary(string path)
    {
        if (OperatingSystem.IsLinux())
        {
            const int currentDirectory = -100;
            const int noFollow = 0x100;
            const uint typeAndLinks = 0x5;
            return Statx(currentDirectory, path, noFollow, typeAndLinks, out var stat) == 0 &&
                (stat.Mask & typeAndLinks) == typeAndLinks &&
                (stat.Mode & UnixTypeMask) == UnixRegular && stat.Links == 1;
        }

        if (OperatingSystem.IsMacOS())
        {
            var result = RuntimeInformation.ProcessArchitecture == Architecture.X64
                ? MacStatInode64(path, out var stat)
                : MacStat(path, out stat);
            return result == 0 && (stat.Mode & UnixTypeMask) == UnixRegular && stat.Links == 1;
        }

        return OperatingSystem.IsWindows();
    }

    public static bool IsOrdinary(FileStream stream) =>
        stream.CanSeek && (!OperatingSystem.IsWindows() ||
            (GetFileInformationByHandle(stream.SafeFileHandle, out var information) != 0 && information.Links == 1));

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Statx(int fd, string path, int flags, uint mask, out LinuxFileStatus status);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("/usr/lib/libSystem.B.dylib", EntryPoint = "lstat$INODE64", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int MacStatInode64(string path, out MacFileStatus status);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("/usr/lib/libSystem.B.dylib", EntryPoint = "lstat", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int MacStat(string path, out MacFileStatus status);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("kernel32.dll")]
    private static partial int GetFileInformationByHandle(SafeFileHandle handle, out WindowsFileInformation information);

    // Native ABI buffers. Only the file type and link count are used.
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct LinuxFileStatus
    {
        [FieldOffset(0)] public uint Mask;
        [FieldOffset(16)] public uint Links;
        [FieldOffset(28)] public ushort Mode;
    }

    [StructLayout(LayoutKind.Explicit, Size = 144)]
    private struct MacFileStatus
    {
        [FieldOffset(4)] public ushort Mode;
        [FieldOffset(6)] public ushort Links;
    }

    [StructLayout(LayoutKind.Explicit, Size = 52)]
    private struct WindowsFileInformation
    {
        [FieldOffset(40)] public uint Links;
    }
}
