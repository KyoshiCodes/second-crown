using GameCore;

namespace SecondCrownBuildings;

/// <summary>
/// guild.json for the in-process guild stub (<see cref="LocalGuildService"/>). Reads the whole file; writes through a
/// temporary file and a rename, so a crash mid-write never leaves half a guild. Errors are thrown as IOException /
/// UnauthorizedAccessException for the service to handle (it keeps the change and retries).
/// A real server replaces the stub and this file together: the server owns its own storage.
/// </summary>
public sealed class GuildFileStore : IGuildStore
{
    public string Path { get; }

    /// <param name="path">An absolute file path (ProjectSettings.GlobalizePath of user://guild.json).</param>
    public GuildFileStore(string path) => Path = path;

    public string Read() => System.IO.File.Exists(Path) ? System.IO.File.ReadAllText(Path) : null;

    public void Write(string text)
    {
        string tmp = $"{Path}.{System.Guid.NewGuid():N}.tmp";
        try
        {
            string dir = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(tmp, text);
            System.IO.File.Move(tmp, Path, overwrite: true);
        }
        finally
        {
            if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp);
        }
    }
}
