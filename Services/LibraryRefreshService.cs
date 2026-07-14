using System;
using System.IO;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace WaybackFin.Services;

/// <summary>
/// Triggers Jellyfin library scans after .strm files are created, removed, or purged.
/// </summary>
public class LibraryRefreshService
{
    private readonly ILibraryManager _libraryManager;
    private readonly ILogger<LibraryRefreshService> _logger;

    /// <summary>
    /// Initializes the LibraryRefreshService with the required library manager and logger.
    /// </summary>
    /// <param name="libraryManager">The Jellyfin library manager for triggering scans.</param>
    /// <param name="logger">The logger for recording library operations.</param>
    public LibraryRefreshService(ILibraryManager libraryManager, ILogger<LibraryRefreshService> logger)
    {
        _libraryManager = libraryManager;
        _logger = logger;
    }

    /// <summary>
    /// Queues a scan of the specified directory path.
    /// Non-blocking: fires and forgets through Jellyfin's own scan scheduler.
    /// </summary>
    /// <param name="directoryPath">Absolute path to the directory to refresh.</param>
    public void QueueRefresh(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            _logger.LogWarning("[WaybackFin] QueueRefresh called with empty path – skipping.");
            return;
        }

        _logger.LogInformation("[WaybackFin] Queuing library refresh for: {Path}", directoryPath);

        try
        {
            var virtualFolders = _libraryManager.GetVirtualFolders();
            foreach (var folder in virtualFolders)
            {
                foreach (var location in folder.Locations)
                {
                    if (directoryPath.StartsWith(location, StringComparison.OrdinalIgnoreCase))
                    {
                        _libraryManager.QueueLibraryScan();
                        _logger.LogInformation("[WaybackFin] Library scan queued via virtual folder '{Folder}'.", folder.Name);
                        return;
                    }
                }
            }

            _libraryManager.QueueLibraryScan();
            _logger.LogInformation("[WaybackFin] Library scan queued (global fallback).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WaybackFin] Failed to queue library refresh for path: {Path}", directoryPath);
        }
    }
}
