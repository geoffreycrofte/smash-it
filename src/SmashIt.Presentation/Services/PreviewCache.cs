using System.Diagnostics;

namespace SmashIt.Presentation.Services;

/// <summary>
/// Keeps a temporary copy of each image before it is compressed, so the before/after preview still works
/// once the original has gone to the Recycle Bin. One folder per app instance, removed on exit.
/// </summary>
public static class PreviewCache
{
    /// <summary>
    /// In the temporary folder on Windows, where it is the user's own. Linux shares one between every account: there,
    /// and on macOS, the copies stay in the user's folder.
    /// </summary>
    private static readonly string Root = OperatingSystem.IsWindows()
        ? Path.Combine(Path.GetTempPath(), "SmashIt", "Preview")
        : Path.Combine(AppSettings.Folder, "Preview");
    private static readonly string Folder = Path.Combine(Root, Environment.ProcessId.ToString());

    /// <summary>Copies <paramref name="path"/> into the cache; <c>null</c> if that failed (no preview then).</summary>
    public static string? Keep(string path)
    {
        try
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(Folder);
            else Directory.CreateDirectory(Folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var copy = Path.Combine(Folder, Guid.NewGuid().ToString("N") + Path.GetExtension(path));
            File.Copy(path, copy);
            return copy;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Forget(string? copy)
    {
        if (copy is null) return;
        try { File.Delete(copy); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Removes this instance's folder and the ones left by instances that are no longer running.</summary>
    public static void Clean(bool includeCurrent)
    {
        if (!Directory.Exists(Root)) return;
        foreach (var folder in Directory.EnumerateDirectories(Root))
        {
            var isCurrent = string.Equals(folder, Folder, StringComparison.OrdinalIgnoreCase);
            if (isCurrent && !includeCurrent) continue;
            if (!isCurrent && int.TryParse(Path.GetFileName(folder), out var pid) && IsRunning(pid)) continue;
            try { Directory.Delete(folder, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static bool IsRunning(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
