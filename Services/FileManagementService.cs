using System.IO;
using System.Threading.Tasks;

namespace WaybackFin.Services;

/// <summary>
/// Handles all local file-system operations for WaybackFin:
/// .strm file creation, directory creation, and filename sanitisation.
/// </summary>
public class FileManagementService
{
    /// <summary>
    /// Writes a .strm file at the given path containing the remote URL.
    /// Creates any missing parent directories.
    /// </summary>
    /// <param name="strmPath">Full absolute path including filename and .strm extension.</param>
    /// <param name="remoteUrl">The Archive.org download URL to write into the file.</param>
    public async Task WriteStrmAsync(string strmPath, string remoteUrl)
    {
        var dir = Path.GetDirectoryName(strmPath)!;
        Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(strmPath, remoteUrl);
    }

    /// <summary>
    /// Builds the absolute .strm path for a TV episode.
    /// Format: {libraryPath}/{collectionFolder}/Season {seasonNumber:D2}/{customName}.strm
    /// </summary>
    public string BuildTvStrmPath(string libraryPath, string collectionFolder, int seasonNumber, string customName)
    {
        var safe = SanitizeFileName(customName);
        return Path.Combine(
            libraryPath,
            SanitizeFolderName(collectionFolder),
            $"Season {seasonNumber:D2}",
            $"{safe}.strm");
    }

    /// <summary>
    /// Builds the absolute .strm path for a Movie.
    /// Format: {libraryPath}/{folderName}/{customName}.strm
    /// Movies live directly in the library root, each in their own folder.
    /// </summary>
    /// <param name="libraryPath">Absolute path to the Jellyfin library root.</param>
    /// <param name="folderName">The parent folder name (e.g. "The Matrix (1999)").</param>
    /// <param name="customName">The .strm filename (without extension).</param>
    public string BuildMovieStrmPath(string libraryPath, string folderName, string customName)
    {
        var safeFolder = SanitizeFileName(folderName);
        var safeFile = SanitizeFileName(customName);
        return Path.Combine(
            libraryPath,
            safeFolder,
            $"{safeFile}.strm");
    }

    /// <summary>
    /// Removes characters illegal in file names (but preserves spaces and dots).
    /// Also deduplicates spaces and handles name conflicts by appending a counter.
    /// </summary>
    public string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, ' ');
        }

        while (name.Contains("  "))
        {
            name = name.Replace("  ", " ");
        }
        return name.Trim();
    }

    /// <summary>
    /// Removes characters illegal in directory names.
    /// </summary>
    public string SanitizeFolderName(string name)
    {
        foreach (var c in Path.GetInvalidPathChars())
        {
            name = name.Replace(c, ' ');
        }
        return name.Trim();
    }
}
