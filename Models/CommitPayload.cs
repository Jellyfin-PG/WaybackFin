using System.Collections.Generic;

namespace WaybackFin.Models;

/// <summary>
/// Payload sent from the admin UI when the administrator clicks "Commit Selections".
/// </summary>
public class CommitPayload
{
    /// <summary>Archive.org item identifier (e.g. "death-note-complete-2006").</summary>
    public string ArchiveIdentifier { get; set; } = string.Empty;

    /// <summary>Absolute path to the Jellyfin library root (e.g. "/data/media/Anime").</summary>
    public string TargetLibraryPath { get; set; } = string.Empty;

    /// <summary>Human-readable collection folder name (e.g. "Death Note (2006)").</summary>
    public string CollectionFolderName { get; set; } = string.Empty;

    /// <summary>"TV" or "Movie".</summary>
    public string ContentType { get; set; } = "TV";

    /// <summary>Files the admin has selected and optionally renamed.</summary>
    public List<SelectedFileMap> SelectedFiles { get; set; } = new();
}

/// <summary>
/// Represents an individual file the admin has chosen to commit, with optional custom naming.
/// </summary>
public class SelectedFileMap
{
    /// <summary>Original filename from Archive.org.</summary>
    public string SourceFileName { get; set; } = string.Empty;

    /// <summary>Administrator-defined display name (without extension).</summary>
    public string CustomName { get; set; } = string.Empty;

    /// <summary>
    /// Parent folder name for the movie (e.g. "The Matrix (1999)").
    /// For movies, the .strm file is placed at {libraryPath}/{FolderName}/{CustomName}.strm.
    /// When empty, defaults to CustomName.
    /// </summary>
    public string FolderName { get; set; } = string.Empty;

    /// <summary>Direct download URL to be written into the .strm file.</summary>
    public string RemoteUrl { get; set; } = string.Empty;

    /// <summary>Season number (TV only).</summary>
    public int SeasonNumber { get; set; } = 1;
}
