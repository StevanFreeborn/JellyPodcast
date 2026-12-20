using System.Runtime.InteropServices;

namespace Jellyfin.Plugin.Podcast.Services;

/// <summary>
/// Unit used by a filesystem when reporting its maximum filename component length.
/// </summary>
public enum FileNameLengthUnit
{
  /// <summary>
  /// The limit is measured in bytes.
  /// </summary>
  Bytes,

  /// <summary>
  /// The limit is measured in characters.
  /// </summary>
  Characters,
}

/// <summary>
/// Maximum filename component length for a filesystem.
/// </summary>
/// <param name="MaxComponentLength">Maximum filename component length.</param>
/// <param name="Unit">Unit used for the reported length.</param>
/// <param name="IsFallback">Whether a conservative fallback was used.</param>
public sealed record FileSystemNameLimit(
  int MaxComponentLength,
  FileNameLengthUnit Unit,
  bool IsFallback
);

/// <summary>
/// Reads the filename component limit for a directory's filesystem.
/// </summary>
public static class FileSystemNameLimitProvider
{
  private const int ConservativeFallbackLength = 120;
  private const int LinuxPcNameMax = 3;
  private const int MacOsPcNameMax = 4;

  /// <summary>
  /// Gets the maximum filename component length for the filesystem containing <paramref name="directoryPath"/>.
  /// </summary>
  /// <param name="directoryPath">Directory path whose filesystem should be inspected.</param>
  /// <returns>The filesystem limit, or a conservative UTF-8 byte limit when it cannot be determined.</returns>
  public static FileSystemNameLimit GetLimit(string directoryPath)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);

    var existingDirectory = GetExistingDirectory(directoryPath);

    if (OperatingSystem.IsWindows())
    {
      return GetWindowsLimit(existingDirectory);
    }

    if (OperatingSystem.IsLinux())
    {
      return GetPosixLimit(existingDirectory, LinuxPcNameMax);
    }

    if (OperatingSystem.IsMacOS())
    {
      return GetPosixLimit(existingDirectory, MacOsPcNameMax);
    }

    return CreateFallback();
  }

  private static FileSystemNameLimit GetPosixLimit(string directoryPath, int nameMaxSelector)
  {
    try
    {
      var maxComponentLength = Pathconf(directoryPath, nameMaxSelector).ToInt64();
      return maxComponentLength is > 0 and <= int.MaxValue
        ? new FileSystemNameLimit((int)maxComponentLength, FileNameLengthUnit.Bytes, false)
        : CreateFallback();
    }
    catch (DllNotFoundException)
    {
      return CreateFallback();
    }
    catch (EntryPointNotFoundException)
    {
      return CreateFallback();
    }
  }

  private static FileSystemNameLimit GetWindowsLimit(string directoryPath)
  {
    var volumeRoot = Path.GetPathRoot(directoryPath);

    if (string.IsNullOrEmpty(volumeRoot))
    {
      return CreateFallback();
    }

    try
    {
      var succeeded = GetVolumeInformation(
        volumeRoot,
        IntPtr.Zero,
        0,
        IntPtr.Zero,
        out var maxComponentLength,
        out _,
        IntPtr.Zero,
        0
      );

      return succeeded && maxComponentLength is > 0 and <= int.MaxValue
        ? new FileSystemNameLimit((int)maxComponentLength, FileNameLengthUnit.Characters, false)
        : CreateFallback();
    }
    catch (DllNotFoundException)
    {
      return CreateFallback();
    }
    catch (EntryPointNotFoundException)
    {
      return CreateFallback();
    }
  }

  private static string GetExistingDirectory(string path)
  {
    var fullPath = Path.GetFullPath(path);
    var current = new DirectoryInfo(fullPath);

    while (current.Exists is false)
    {
      current = current.Parent ?? throw new DirectoryNotFoundException($"No existing parent directory found for '{path}'.");
    }

    return current.FullName;
  }

  private static FileSystemNameLimit CreateFallback()
  {
    return new FileSystemNameLimit(ConservativeFallbackLength, FileNameLengthUnit.Bytes, true);
  }

  [DllImport("libc", EntryPoint = "pathconf", SetLastError = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
  [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
  [return: MarshalAs(UnmanagedType.SysInt)]
  private static extern IntPtr Pathconf([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int name);

  [DllImport("kernel32.dll", EntryPoint = "GetVolumeInformationW", CharSet = CharSet.Unicode, SetLastError = true)]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool GetVolumeInformation(
    string rootPathName,
    IntPtr volumeNameBuffer,
    uint volumeNameSize,
    IntPtr volumeSerialNumber,
    out uint maximumComponentLength,
    out uint fileSystemFlags,
    IntPtr fileSystemNameBuffer,
    uint fileSystemNameSize
  );
}
