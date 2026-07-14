namespace WaybackFin.Models;

/// <summary>
/// DTO returned by DiscoveryController representing one discoverable video file
/// on Archive.org before any commit is made.
/// </summary>
public class PendingFileDto
{
    /// <summary>Original filename as it appears on Archive.org.</summary>
    public string SourceFileName { get; set; } = string.Empty;

    /// <summary>Auto-cleaned suggested display name (underscores/dashes replaced with spaces).</summary>
    public string SuggestedName { get; set; } = string.Empty;

    /// <summary>File size in bytes.</summary>
    public long Size { get; set; }

    /// <summary>Archive.org format descriptor (e.g. "MPEG4", "Matroska").</summary>
    public string Format { get; set; } = string.Empty;

    /// <summary>Direct download URL for this file.</summary>
    public string RemoteUrl { get; set; } = string.Empty;

    /// <summary>
    /// True when this file already has a committed mapping in the local database.
    /// Used by the UI to distinguish "new" vs "existing" assets.
    /// </summary>
    public bool AlreadyMapped { get; set; }
}
