using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Crucible.Core.Workspaces;

internal static class WorkspaceManifestFile
{
    internal const int MaximumBytes = 1_048_576;
    private const int LinuxNonBlocking = 0x800;
    private const int LinuxCloseOnExec = 0x80000;

    public static ReadOnlyMemory<byte> Read(string workspace)
    {
        var path = Path.Combine(workspace, WorkspaceDirectory.ManifestName);
        var location = WorkspaceDirectory.ManifestLocation("$");
        try
        {
            var attributes = File.GetAttributes(path);
            WorkspaceDirectory.RejectLink(path, attributes, location);
            if ((attributes & FileAttributes.Directory) != 0)
            {
                throw new WorkspaceException("CRU-IO", location, "manifest path is a directory", "provide a readable manifest file.");
            }

            using var stream = OpenRead(path);
            if (!stream.CanSeek)
            {
                throw new WorkspaceException("CRU-IO", location, "manifest path is not a regular file", "provide a readable manifest file.");
            }

            if (stream.Length > MaximumBytes)
            {
                throw ManifestTooLarge();
            }

            // Read one byte beyond the limit so the stream itself is bounded.
            var buffer = GC.AllocateUninitializedArray<byte>(MaximumBytes + 1);
            var count = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            if (count > MaximumBytes)
            {
                throw ManifestTooLarge();
            }

            return buffer.AsMemory(0, count);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new WorkspaceException("CRU-IO", location, "manifest file does not exist", "select a workspace containing crucible.json.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new WorkspaceException("CRU-IO", location, "cannot read the manifest file", "check file and directory access.");
        }
    }

    private static FileStream OpenRead(string path)
    {
        if (!OperatingSystem.IsLinux())
        {
            return File.OpenRead(path);
        }

        // A blocking open on a FIFO would wait for a writer before we could inspect the stream.
        var handle = OpenLinux(Encoding.UTF8.GetBytes(path + '\0'), LinuxNonBlocking | LinuxCloseOnExec);
        if (handle.IsInvalid)
        {
            handle.Dispose();
            throw new IOException("Could not open the manifest file.");
        }

        try
        {
            return new FileStream(handle, FileAccess.Read);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    internal static WorkspaceException ManifestTooLarge()
    {
        return new WorkspaceException("CRU-SCHEMA", WorkspaceDirectory.ManifestLocation("$"), "manifest exceeds 1,048,576 bytes", "reduce its size or choose another workspace.");
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("libc", EntryPoint = "open", ExactSpelling = true)]
    private static extern SafeFileHandle OpenLinux(byte[] path, int flags);
}
