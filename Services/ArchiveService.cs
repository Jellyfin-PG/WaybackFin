using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WaybackFin.Models;

namespace WaybackFin.Services;

/// <summary>
/// Handles all communication with the Archive.org Metadata API.
/// </summary>
public class ArchiveService
{
    private static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".avi", ".m4v", ".mov", ".ogv", ".webm" };

    private readonly IHttpClientFactory _httpClientFactory;

    /// <summary>
    /// Initializes the ArchiveService with the required HttpClientFactory.
    /// </summary>
    /// <param name="httpClientFactory">The factory used to create HTTP clients for API calls.</param>
    public ArchiveService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Fetches the Archive.org metadata for the given identifier and returns
    /// a list of discoverable video files.
    /// </summary>
    /// <param name="archiveIdentifier">The Archive.org item identifier.</param>
    /// <param name="knownSourceNames">Source file names already tracked in the DB (used to set AlreadyMapped).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<List<PendingFileDto>> FetchFilesAsync(
        string archiveIdentifier,
        HashSet<string> knownSourceNames,
        CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient("WaybackFin");
        var metadataUrl = $"https://archive.org/metadata/{Uri.EscapeDataString(archiveIdentifier)}";

        var json = await client.GetStringAsync(metadataUrl, cancellationToken);
        using var doc = JsonDocument.Parse(json);

        var results = new List<PendingFileDto>();

        if (!doc.RootElement.TryGetProperty("files", out var filesElement))
        {
            return results;
        }

        foreach (var file in filesElement.EnumerateArray())
        {
            var name = file.TryGetProperty("name", out var n) ? n.GetString() : null;
            if (string.IsNullOrWhiteSpace(name) || !IsVideoFile(name))
            {
                continue;
            }

            var sizeStr = file.TryGetProperty("size", out var s) ? s.GetString() : "0";
            var format = file.TryGetProperty("format", out var f) ? f.GetString() ?? "Unknown" : "Unknown";

            results.Add(new PendingFileDto
            {
                SourceFileName = name,
                SuggestedName = BuildSuggestedName(name),
                Size = long.TryParse(sizeStr, out var sz) ? sz : 0,
                Format = format,
                RemoteUrl = $"https://archive.org/download/{archiveIdentifier}/{Uri.EscapeDataString(name)}",
                AlreadyMapped = knownSourceNames.Contains(name)
            });
        }

        return results;
    }

    /// <summary>
    /// Extracts the Archive.org item identifier from a full details URL.
    /// Supports formats:
    ///   https://archive.org/details/{identifier}
    ///   https://archive.org/details/{identifier}/...
    /// Returns empty string for unrecognised URLs.
    /// </summary>
    public static string ExtractIdentifier(string archiveUrl)
    {
        if (!Uri.TryCreate(archiveUrl?.Trim(), UriKind.Absolute, out var uri))
        {
            return string.Empty;
        }

        var segments = uri.Segments;
        for (int i = 0; i < segments.Length - 1; i++)
        {
            if (segments[i].Trim('/').Equals("details", StringComparison.OrdinalIgnoreCase))
            {
                return segments[i + 1].Trim('/');
            }
        }

        return string.Empty;
    }

    private static bool IsVideoFile(string name)
    {
        var ext = System.IO.Path.GetExtension(name);
        if (string.IsNullOrEmpty(ext)) return false;
        foreach (var ve in VideoExtensions)
        {
            if (ext.Equals(ve, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static string BuildSuggestedName(string rawName)
    {
        var withoutExt = System.IO.Path.GetFileNameWithoutExtension(rawName);
        return withoutExt
            .Replace('_', ' ')
            .Replace('-', ' ')
            .Replace('.', ' ')
            .Trim();
    }
}
