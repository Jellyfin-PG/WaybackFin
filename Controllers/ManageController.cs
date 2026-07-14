using System;
using System.Collections.Generic;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using WaybackFin.Data;
using WaybackFin.Models;
using WaybackFin.Services;

namespace WaybackFin.Controllers;

/// <summary>
/// Lifecycle management operations: list collections, remove individual files, and purge collections.
/// </summary>
[ApiController]
[Route("WaybackFin/Manage")]
[Authorize(Policy = "RequiresElevation")]
public class ManageController : ControllerBase
{
    private readonly LibraryRefreshService _libraryService;
    private readonly ILogger<ManageController> _logger;

    /// <summary>
    /// Initializes the controller with the necessary services.
    /// </summary>
    /// <param name="libraryService">The service responsible for refreshing Jellyfin libraries.</param>
    /// <param name="logger">The logger instance.</param>
    public ManageController(LibraryRefreshService libraryService, ILogger<ManageController> logger)
    {
        _libraryService = libraryService;
        _logger = logger;
    }

    /// <summary>
    /// Returns all collections tracked in the database.
    /// GET /WaybackFin/Manage/Collections
    /// </summary>
    [HttpGet("Collections")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<List<ArchiveCollection>> GetCollections()
    {
        return Ok(WaybackFinDatabase.GetAllCollections());
    }

    /// <summary>
    /// Returns all mapped files for a specific collection.
    /// GET /WaybackFin/Manage/Files?identifier={identifier}
    /// </summary>
    [HttpGet("Files")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<List<MappedFile>> GetFiles([FromQuery] string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return BadRequest(new { Message = "identifier is required." });

        return Ok(WaybackFinDatabase.GetFilesForCollection(identifier));
    }

    /// <summary>
    /// Removes a single mapped file from disk and the database, then triggers a library refresh.
    /// DELETE /WaybackFin/Manage/File?destinationPath={path}
    /// </summary>
    [HttpDelete("File")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult RemoveFile([FromQuery] string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            return BadRequest(new { Message = "destinationPath is required." });

        try
        {
            WaybackFinDatabase.DeleteFileMapping(destinationPath);
            _libraryService.QueueRefresh(System.IO.Path.GetDirectoryName(destinationPath) ?? destinationPath);
            _logger.LogInformation("[WaybackFin] Removed file mapping: {Path}", destinationPath);
            return Ok(new { Success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WaybackFin] Failed to remove file: {Path}", destinationPath);
            return StatusCode(StatusCodes.Status500InternalServerError, new { Message = ex.Message });
        }
    }

    /// <summary>
    /// Purges an entire collection: deletes all .strm files, removes directories,
    /// clears all database records, and triggers a library refresh.
    /// DELETE /WaybackFin/Manage/Collection?identifier={identifier}
    /// </summary>
    [HttpDelete("Collection")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult PurgeCollection([FromQuery] string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return BadRequest(new { Message = "identifier is required." });

        try
        {
            var collection = WaybackFinDatabase.GetCollection(identifier);
            var libraryPath = collection?.TargetLibraryPath ?? string.Empty;

            WaybackFinDatabase.PurgeCollection(identifier);

            if (!string.IsNullOrEmpty(libraryPath))
            {
                _libraryService.QueueRefresh(libraryPath);
            }

            _logger.LogInformation("[WaybackFin] Purged collection: {Id}", identifier);
            return Ok(new { Success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WaybackFin] Failed to purge collection: {Id}", identifier);
            return StatusCode(StatusCodes.Status500InternalServerError, new { Message = ex.Message });
        }
    }
}
