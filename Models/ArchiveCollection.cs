namespace WaybackFin.Models;

/// <summary>Represents a curated Archive.org collection tracked in the database.</summary>
public class ArchiveCollection
{
    /// <summary>Primary key for the collection record.</summary>
    public string CollectionId { get; set; } = string.Empty;

    /// <summary>The Archive.org item identifier (slug from the URL).</summary>
    public string ArchiveIdentifier { get; set; } = string.Empty;

    /// <summary>Absolute path to the Jellyfin library root that owns this collection.</summary>
    public string TargetLibraryPath { get; set; } = string.Empty;

    /// <summary>Name of the subfolder created inside the target library path.</summary>
    public string CollectionFolderName { get; set; } = string.Empty;

    /// <summary>"TV" or "Movie"</summary>
    public string ContentType { get; set; } = "TV";

    /// <summary>ISO 8601 timestamp of when the collection was first committed.</summary>
    public string CreatedAt { get; set; } = string.Empty;
}
