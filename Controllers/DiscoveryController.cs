using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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
/// Handles Archive.org discovery requests.
/// GET /WaybackFin/Discovery/Analyze?archiveUrl={url}
/// </summary>
[ApiController]
[Route("WaybackFin/Discovery")]
[Authorize(Policy = "RequiresElevation")]
public class DiscoveryController : ControllerBase
{
    private readonly ArchiveService _archiveService;
    private readonly ILogger<DiscoveryController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public DiscoveryController(ArchiveService archiveService, ILogger<DiscoveryController> logger)
    {
        _archiveService = archiveService;
        _logger = logger;
    }

    /// <summary>
    /// Analyses an Archive.org URL and returns the list of discoverable video files.
    /// Files already mapped in the local database are flagged with AlreadyMapped = true.
    /// </summary>
    /// <param name="archiveUrl">Full Archive.org details URL.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("Analyze")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DiscoveryResult>> Analyze(
        [FromQuery] string archiveUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(archiveUrl))
        {
            return BadRequest(new { Message = "archiveUrl query parameter is required." });
        }

        var identifier = ArchiveService.ExtractIdentifier(archiveUrl);
        if (string.IsNullOrEmpty(identifier))
        {
            return BadRequest(new { Message = "Could not extract an Archive.org identifier from the provided URL. Ensure it follows the format: https://archive.org/details/{identifier}" });
        }

        _logger.LogInformation("[WaybackFin] Discovery requested for identifier: {Id}", identifier);

        try
        {
            var existingFiles = WaybackFinDatabase.GetFilesForCollection(identifier);
            var knownNames = new HashSet<string>(
                existingFiles.Select(f => f.SourceRemoteName),
                StringComparer.OrdinalIgnoreCase);

            var files = await _archiveService.FetchFilesAsync(identifier, knownNames, cancellationToken);

            WaybackFinDatabase.UpsertHistory(identifier, files.Count);

            var existingCollection = WaybackFinDatabase.GetCollection(identifier);

            return Ok(new DiscoveryResult
            {
                Identifier = identifier,
                Files = files,
                ExistingCollection = existingCollection,
                NewFileCount = files.Count(f => !f.AlreadyMapped)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WaybackFin] Discovery failed for identifier: {Id}", identifier);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { Message = $"Failed to fetch metadata from Archive.org: {ex.Message}" });
        }
    }
}

/// <summary>Response model for the Analyze endpoint.</summary>
public class DiscoveryResult
{
    /// <summary>The Archive.org item identifier extracted from the provided URL.</summary>
    public string Identifier { get; set; } = string.Empty;

    /// <summary>All discoverable video files found in the archive.</summary>
    public List<PendingFileDto> Files { get; set; } = new();

    /// <summary>Existing collection record if this identifier has been committed before, otherwise null.</summary>
    public ArchiveCollection? ExistingCollection { get; set; }

    /// <summary>Number of files not yet mapped in the local database.</summary>
    public int NewFileCount { get; set; }
}
