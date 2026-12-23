using System.Security;

namespace VirtualMarina.Designer;

/// <summary>
/// The folder a file was last read from or written to, kept in a small text file between runs so the next file dialog
/// starts there. It is a convenience: when it cannot be read or written, the dialogs just start where the system says.
/// </summary>
/// <param name="storePath">The file it is kept in.</param>
public sealed class LastFolder(string storePath)
{
    private string? _folder;

    /// <summary>The one the desktop designer uses, under the user's local application data.</summary>
    public static LastFolder ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VirtualMarina", "Designer", "last-folder.txt"));

    /// <summary>The folder to start in, or null when there is none yet or it is no longer there.</summary>
    public string? Current
    {
        get
        {
            _folder ??= Load();
            return Directory.Exists(_folder) ? _folder : null;
        }
    }

    /// <summary>Remembers the folder of a file that was just read or written.</summary>
    /// <param name="filePath">The file's full path.</param>
    public void Remember(string filePath)
    {
        var folder = Path.GetDirectoryName(filePath);
        if (string.IsNullOrEmpty(folder) || folder == (_folder ??= Load())) return;

        _folder = folder;
        try
        {
            if (Path.GetDirectoryName(storePath) is { Length: > 0 } parent) Directory.CreateDirectory(parent);
            File.WriteAllText(storePath, folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            // Still remembered for as long as the app runs.
        }
    }

    private string? Load()
    {
        try
        {
            return File.Exists(storePath) ? File.ReadAllText(storePath).Trim() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }
}
