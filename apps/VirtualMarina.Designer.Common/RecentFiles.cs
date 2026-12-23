using System.Security;

namespace VirtualMarina.Designer;

/// <summary>A design opened or saved lately, for the File ▸ Open Recent menu.</summary>
/// <param name="Name">The file's name.</param>
/// <param name="Location">Where it is: a path, or a browser file handle's key.</param>
/// <param name="Folder">The folder it is in, to tell files of the same name apart; null where a browser does not say.</param>
public sealed record RecentDesign(string Name, string Location, string? Folder = null);

/// <summary>
/// The design files last opened or saved, newest first, kept one path a line in a small text file between runs. Like
/// <see cref="LastFolder"/> it is a convenience, so a list that cannot be read or written is not an error.
/// </summary>
/// <param name="storePath">The file the list is kept in.</param>
public sealed class RecentFiles(string storePath)
{
    /// <summary>How many files are remembered.</summary>
    public const int Capacity = 10;

    private static readonly StringComparer PathComparer =
        OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    private IReadOnlyList<string> _paths = [];

    /// <summary>The list the desktop designer uses, under the user's local application data.</summary>
    public static RecentFiles ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VirtualMarina", "Designer", "recent-files.txt"));

    /// <summary>The files, newest first. Read afresh each time, so windows open side by side share one list.</summary>
    public IReadOnlyList<RecentDesign> Items =>
        Load().Select(path => new RecentDesign(Path.GetFileName(path), path, Path.GetDirectoryName(path))).ToList();

    /// <summary>Puts a file at the top of the list, dropping the oldest beyond <see cref="Capacity"/>.</summary>
    /// <param name="path">The file's full path.</param>
    public void Add(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _paths = Load().Where(other => !PathComparer.Equals(other, path)).Prepend(path).Take(Capacity).ToList();
        try
        {
            if (Path.GetDirectoryName(storePath) is { Length: > 0 } parent) Directory.CreateDirectory(parent);
            File.WriteAllLines(storePath, _paths);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            // Still remembered for as long as the app runs.
        }
    }

    private IReadOnlyList<string> Load()
    {
        try
        {
            if (File.Exists(storePath))
                _paths = File.ReadAllLines(storePath).Where(line => !string.IsNullOrWhiteSpace(line)).Take(Capacity).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            // What this run knows of has to do.
        }

        return _paths;
    }
}
