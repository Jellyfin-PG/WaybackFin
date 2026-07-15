using System;
using System.Threading.Tasks;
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
/// Processes curation commits – writing .strm files and persisting mappings to SQLite.
/// POST /WaybackFin/Commit/Process
/// </summary>
[ApiController]
[Route("WaybackFin/Commit")]
[Authorize(Policy = "RequiresElevation")]
public class CommitController : ControllerBase
{
    private readonly FileManagementService _fileService;
    private readonly LibraryRefreshService _libraryService;
    private readonly ILogger<CommitController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public CommitController(
        FileManagementService fileService,
        LibraryRefreshService libraryService,
        ILogger<CommitController> logger)
    {
        _fileService = fileService;
        _libraryService = libraryService;
        _logger = logger;
    }

    /// <summary>
    /// Commits administrator-curated selections to disk and the SQLite database.
    /// Creates the folder hierarchy, writes .strm files, and triggers a library scan.
    /// </summary>
    [HttpPost("Process")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Process([FromBody] CommitPayload payload)
    {
        if (string.IsNullOrWhiteSpace(payload.ArchiveIdentifier))
            return BadRequest(new { Message = "ArchiveIdentifier is required." });

        if (string.IsNullOrWhiteSpace(payload.TargetLibraryPath))
            return BadRequest(new { Message = "TargetLibraryPath is required." });

        if (payload.SelectedFiles is null || payload.SelectedFiles.Count == 0)
            return BadRequest(new { Message = "At least one file must be selected." });

        _logger.LogInformation("[WaybackFin] Committing {Count} files for '{Id}'",
            payload.SelectedFiles.Count, payload.ArchiveIdentifier);

        try
        {
            WaybackFinDatabase.UpsertCollection(
                payload.ArchiveIdentifier,
                payload.TargetLibraryPath,
                payload.CollectionFolderName,
                payload.ContentType);

            int created = 0;
            int skipped = 0;

            foreach (var file in payload.SelectedFiles)
            {
                if (string.IsNullOrWhiteSpace(file.CustomName) || string.IsNullOrWhiteSpace(file.RemoteUrl))
                {
                    skipped++;
                    continue;
                }

                string strmPath = payload.ContentType.Equals("Movie", StringComparison.OrdinalIgnoreCase)
                    ? _fileService.BuildMovieStrmPath(
                        payload.TargetLibraryPath,
                        string.IsNullOrWhiteSpace(file.FolderName) ? file.CustomName : file.FolderName,
                        file.CustomName)
                    : _fileService.BuildTvStrmPath(payload.TargetLibraryPath, payload.CollectionFolderName, file.SeasonNumber, file.CustomName);

                await _fileService.WriteStrmAsync(strmPath, file.RemoteUrl);

                WaybackFinDatabase.InsertFileMapping(
                    payload.ArchiveIdentifier,
                    file.SourceFileName,
                    strmPath,
                    file.RemoteUrl,
                    file.SeasonNumber);

                created++;
            }

            var refreshDir = payload.ContentType.Equals("Movie", StringComparison.OrdinalIgnoreCase)
                ? payload.TargetLibraryPath
                : System.IO.Path.Combine(payload.TargetLibraryPath, payload.CollectionFolderName);
            _libraryService.QueueRefresh(refreshDir);

            _logger.LogInformation("[WaybackFin] Commit complete: {Created} created, {Skipped} skipped.", created, skipped);

            return Ok(new
            {
                Success = true,
                FilesCreated = created,
                FilesSkipped = skipped
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WaybackFin] Commit failed for identifier: {Id}", payload.ArchiveIdentifier);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { Message = $"Commit failed: {ex.Message}" });
        }
    }
}
