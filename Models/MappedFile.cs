namespace WaybackFin.Models;

/// <summary>Represents a single .strm file mapping tracked in the database.</summary>
public class MappedFile
{
    /// <summary>Primary key for the file mapping record.</summary>
    public string FileId { get; set; } = string.Empty;

    /// <summary>Foreign key referencing the parent ArchiveCollection record.</summary>
    public string CollectionId { get; set; } = string.Empty;

    /// <summary>Original filename as reported by the Archive.org metadata API.</summary>
    public string SourceRemoteName { get; set; } = string.Empty;

    /// <summary>Absolute path on disk where the .strm file was written.</summary>
    public string DestinationPath { get; set; } = string.Empty;

    /// <summary>Direct streaming URL written into the .strm file.</summary>
    public string RemoteUrl { get; set; } = string.Empty;

    /// <summary>Season number assigned during curation (TV content only).</summary>
    public int SeasonNumber { get; set; } = 1;

    /// <summary>ISO 8601 timestamp of when the mapping was created.</summary>
    public string CreatedAt { get; set; } = string.Empty;
}
