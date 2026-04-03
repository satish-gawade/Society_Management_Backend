using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Sync;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Offline sync API for security app batch operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SyncController : ControllerBase
{
    private readonly IOfflineSyncService _syncService;
    private readonly IChunkedUploadService _chunkedUploadService;
    private readonly ISyncRetryService _retryService;
    private readonly ILogger<SyncController> _logger;

    public SyncController(
        IOfflineSyncService syncService,
        IChunkedUploadService chunkedUploadService,
        ISyncRetryService retryService,
        ILogger<SyncController> logger)
    {
        _syncService = syncService;
        _chunkedUploadService = chunkedUploadService;
        _retryService = retryService;
        _logger = logger;
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    /// <summary>
    /// Process batch sync operations from offline security app
    /// </summary>
    /// <remarks>
    /// Accepts batched operations (visitor logs, deliveries, complaints, media) 
    /// and returns ID mappings from temp IDs to server IDs.
    /// 
    /// Supported entity types:
    /// - Visitor: Create visitor entry
    /// - VisitorCheckout: Update visitor checkout
    /// - Delivery: Create delivery entry  
    /// - DeliveryStatus: Update delivery status
    /// - Complaint: Create complaint (facility issues)
    /// 
    /// Media can be uploaded as base64 in the same request and will be 
    /// processed before the operations that reference them.
    /// </remarks>
    [HttpPost]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(SyncBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [RequestSizeLimit(52428800)] // 50MB limit for batch with media
    public async Task<ActionResult<SyncBatchResponse>> ProcessSyncBatch([FromBody] SyncBatchRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.Operations.Count == 0)
            return BadRequest(new { message = "No operations to process" });

        if (request.Operations.Count > 100)
            return BadRequest(new { message = "Maximum 100 operations per batch" });

        try
        {
            var userId = GetUserId();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers.UserAgent.ToString();

            _logger.LogInformation(
                "Processing sync batch from device {DeviceId}. Operations: {Count}, Media: {MediaCount}",
                request.DeviceId, request.Operations.Count, request.MediaUploads?.Count ?? 0);

            var response = await _syncService.ProcessSyncBatchAsync(request, userId, ipAddress, userAgent);

            if (response.Status == "Failed")
            {
                _logger.LogWarning("Sync batch failed for device {DeviceId}: {Error}",
                    request.DeviceId, response.ErrorMessage);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing sync batch from device {DeviceId}", request.DeviceId);
            return StatusCode(500, new SyncBatchResponse
            {
                Status = "Failed",
                ErrorMessage = "An error occurred while processing the sync batch",
                ServerTimestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Register device for offline sync
    /// </summary>
    [HttpPost("device/register")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(RegisterDeviceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RegisterDeviceResponse>> RegisterDevice([FromBody] RegisterDeviceRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _syncService.RegisterDeviceAsync(request, userId);

        _logger.LogInformation("Device registered: {DeviceId} for user {UserId}", response.DeviceId, userId);

        return Ok(response);
    }

    /// <summary>
    /// Get sync status for device
    /// </summary>
    [HttpGet("status")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(SyncStatusResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SyncStatusResponse>> GetSyncStatus([FromQuery] string deviceIdentifier)
    {
        if (string.IsNullOrEmpty(deviceIdentifier))
            return BadRequest(new { message = "Device identifier is required" });

        var userId = GetUserId();
        var status = await _syncService.GetSyncStatusAsync(deviceIdentifier, userId);

        return Ok(status);
    }

    /// <summary>
    /// Get server changes since last sync (delta sync)
    /// </summary>
    [HttpGet("changes")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(SyncServerChanges), StatusCodes.Status200OK)]
    public async Task<ActionResult<SyncServerChanges>> GetServerChanges(
        [FromQuery] Guid societyId,
        [FromQuery] DateTime sinceTimestamp,
        [FromQuery] List<string>? entityTypes = null,
        [FromQuery] int maxResults = 100)
    {
        if (maxResults > 500)
            maxResults = 500;

        var changes = await _syncService.GetServerChangesAsync(societyId, sinceTimestamp, entityTypes, maxResults);

        return Ok(changes);
    }

    /// <summary>
    /// Update device push notification token
    /// </summary>
    [HttpPatch("device/{deviceId}/push-token")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePushToken(Guid deviceId, [FromBody] string pushToken)
    {
        var result = await _syncService.UpdateDevicePushTokenAsync(deviceId, pushToken);

        if (!result)
            return NotFound(new { message = "Device not found" });

        return Ok(new { message = "Push token updated" });
    }

    /// <summary>
    /// Get unresolved sync conflicts for current user
    /// </summary>
    [HttpGet("conflicts")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(List<SyncConflictInfo>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SyncConflictInfo>>> GetUnresolvedConflicts()
    {
        var userId = GetUserId();
        var conflicts = await _syncService.GetUnresolvedConflictsAsync(userId);

        return Ok(conflicts);
    }

    /// <summary>
    /// Get unresolved sync conflicts with extended details
    /// </summary>
    [HttpGet("conflicts/extended")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(List<ExtendedConflictInfo>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExtendedConflictInfo>>> GetUnresolvedConflictsExtended()
    {
        var userId = GetUserId();
        var conflicts = await _syncService.GetUnresolvedConflictsExtendedAsync(userId);

        return Ok(conflicts);
    }

    /// <summary>
    /// Resolve a sync conflict
    /// </summary>
    [HttpPost("conflicts/resolve")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(ResolveConflictResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResolveConflictResponse>> ResolveConflict([FromBody] ResolveConflictRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _syncService.ResolveConflictAsync(request, userId);

        return Ok(response);
    }

    /// <summary>
    /// Resolve a sync conflict with specific strategy
    /// </summary>
    /// <remarks>
    /// Supported strategies:
    /// - LastWriteWins: Uses timestamp to determine winner
    /// - ClientWins: Client data takes precedence
    /// - ServerWins: Server data takes precedence  
    /// - FieldLevelMerge: Merges fields based on authority rules
    /// - ManualReview: Requires explicit merged data
    /// 
    /// For granular control, use FieldResolutions to specify per-field choices.
    /// </remarks>
    [HttpPost("conflicts/resolve-with-strategy")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(ResolveConflictResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResolveConflictResponse>> ResolveConflictWithStrategy([FromBody] ResolveConflictWithStrategyRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _syncService.ResolveConflictWithStrategyAsync(request, userId);

        return Ok(response);
    }

    /// <summary>
    /// Batch resolve multiple sync conflicts
    /// </summary>
    /// <remarks>
    /// Efficiently resolve multiple conflicts at once. 
    /// Use ApplyUniformStrategy to apply the same strategy to all conflicts.
    /// </remarks>
    [HttpPost("conflicts/batch-resolve")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(BatchResolveConflictsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BatchResolveConflictsResponse>> BatchResolveConflicts([FromBody] BatchResolveConflictsRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.Resolutions.Count > 50)
            return BadRequest(new { message = "Maximum 50 conflicts per batch" });

        var userId = GetUserId();
        var response = await _syncService.BatchResolveConflictsAsync(request, userId);

        _logger.LogInformation(
            "Batch conflict resolution: {Success}/{Total} resolved by user {UserId}",
            response.SuccessCount, response.TotalRequested, userId);

        return Ok(response);
    }

    /// <summary>
    /// Check for duplicate entries before syncing
    /// </summary>
    /// <remarks>
    /// Proactively check if an operation would create a duplicate.
    /// Returns confidence level and matched fields for potential duplicates.
    /// </remarks>
    [HttpPost("duplicate-check")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(DuplicateCheckResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DuplicateCheckResponse>> CheckDuplicate([FromBody] DuplicateCheckRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var response = await _syncService.CheckDuplicateAsync(request);

        return Ok(response);
    }

    /// <summary>
    /// Validate operation sequence before processing
    /// </summary>
    /// <remarks>
    /// Validates that operations are in correct order (e.g., check-in before checkout).
    /// Can provide reordered sequence if conflicts can be auto-resolved.
    /// </remarks>
    [HttpPost("sequence-validate")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(SequenceValidationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SequenceValidationResponse>> ValidateSequence([FromBody] SequenceValidationRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.Operations.Count > 100)
            return BadRequest(new { message = "Maximum 100 operations for sequence validation" });

        var response = await _syncService.ValidateSequenceAsync(request);

        return Ok(response);
    }

    /// <summary>
    /// Get conflict analysis report
    /// </summary>
    /// <remarks>
    /// Provides insights into conflict patterns, resolution rates, and recommendations.
    /// </remarks>
    [HttpGet("conflicts/analysis")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(ConflictAnalysisResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ConflictAnalysisResponse>> GetConflictAnalysis([FromQuery] ConflictAnalysisRequest request)
    {
        var analysis = await _syncService.GetConflictAnalysisAsync(request);

        return Ok(analysis);
    }

    /// <summary>
    /// Preview merge result for conflict resolution
    /// </summary>
    /// <remarks>
    /// Preview what the merged data would look like before committing the resolution.
    /// </remarks>
    [HttpPost("conflicts/merge-preview")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(MergePreviewResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MergePreviewResponse>> GetMergePreview([FromBody] MergePreviewRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var preview = await _syncService.GetMergePreviewAsync(request);

        return Ok(preview);
    }

    /// <summary>
    /// Check idempotency for an operation
    /// </summary>
    /// <remarks>
    /// Check if an operation with the given idempotency key was already processed.
    /// Use this to ensure idempotent retries.
    /// </remarks>
    [HttpPost("idempotency-check")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(IdempotencyCheckResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<IdempotencyCheckResponse>> CheckIdempotency([FromBody] IdempotencyCheckRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var response = await _syncService.CheckIdempotencyAsync(request);

        return Ok(response);
    }

    /// <summary>
    /// Get sync session history (admin only)
    /// </summary>
    [HttpGet("sessions")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(SyncSessionListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SyncSessionListResponse>> GetSyncSessions([FromQuery] SyncSessionQuery query)
    {
        var sessions = await _syncService.GetSyncSessionsAsync(query);
        return Ok(sessions);
    }

    /// <summary>
    /// Get sync session details (admin only)
    /// </summary>
    [HttpGet("sessions/{sessionId}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(SyncSessionSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SyncSessionSummary>> GetSyncSession(Guid sessionId)
    {
        var session = await _syncService.GetSyncSessionByIdAsync(sessionId);

        if (session == null)
            return NotFound(new { message = "Session not found" });

        return Ok(session);
    }

    #region Chunked Upload Endpoints

    /// <summary>
    /// Initiate a chunked upload for large media files
    /// </summary>
    /// <remarks>
    /// Use this for files larger than 5MB or when reliable resumable uploads are needed.
    /// Returns an upload ID and chunk details. Upload expires after 24 hours.
    /// 
    /// Supported media types: Photo, Video, Document, Signature
    /// Max file size: 500MB
    /// Chunk size: 64KB - 5MB (default: 1MB)
    /// </remarks>
    [HttpPost("media/chunked/initiate")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(InitiateChunkedUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InitiateChunkedUploadResponse>> InitiateChunkedUpload(
        [FromBody] InitiateChunkedUploadRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var response = await _chunkedUploadService.InitiateUploadAsync(request, userId, ipAddress);

        if (response.Status == "Failed")
            return BadRequest(response);

        _logger.LogInformation(
            "Chunked upload initiated: UploadId={UploadId}, File={File}, Size={Size}",
            response.UploadId, request.FileName, request.TotalSizeBytes);

        return Ok(response);
    }

    /// <summary>
    /// Upload a chunk of data
    /// </summary>
    /// <remarks>
    /// Upload individual chunks in any order. Each chunk is verified upon receipt.
    /// Include ChunkHash (MD5) for integrity verification.
    /// Set IsRetry=true if retrying a previously failed chunk.
    /// </remarks>
    [HttpPost("media/chunked/upload")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(UploadChunkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [RequestSizeLimit(10485760)] // 10MB limit per chunk request
    public async Task<ActionResult<UploadChunkResponse>> UploadChunk([FromBody] UploadChunkRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _chunkedUploadService.UploadChunkAsync(request, userId);

        if (response.Status is "NotFound" or "Expired" or "InvalidChunk")
            return BadRequest(response);

        return Ok(response);
    }

    /// <summary>
    /// Complete a chunked upload and assemble the file
    /// </summary>
    /// <remarks>
    /// Call this after all chunks are uploaded.
    /// The server will assemble chunks, verify integrity, and store the final file.
    /// If AutoAssociate=true and entity info was provided, the media will be linked to the entity.
    /// </remarks>
    [HttpPost("media/chunked/complete")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(CompleteChunkedUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CompleteChunkedUploadResponse>> CompleteChunkedUpload(
        [FromBody] CompleteChunkedUploadRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _chunkedUploadService.CompleteUploadAsync(request, userId);

        if (response.Status is "NotFound" or "MissingChunks")
            return BadRequest(response);

        if (response.Status == "Completed")
        {
            _logger.LogInformation(
                "Chunked upload completed: UploadId={UploadId}, Size={Size}bytes, Duration={Duration}ms",
                response.UploadId, response.FileSizeBytes, response.ProcessingDurationMs);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get upload status and progress
    /// </summary>
    [HttpGet("media/chunked/{uploadId}/status")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(UploadStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UploadStatusResponse>> GetUploadStatus(Guid uploadId)
    {
        var userId = GetUserId();
        var status = await _chunkedUploadService.GetUploadStatusAsync(uploadId, userId);

        if (status.Status == "NotFound")
            return NotFound(new { message = "Upload not found" });

        return Ok(status);
    }

    /// <summary>
    /// Resume an incomplete upload
    /// </summary>
    /// <remarks>
    /// Get list of missing chunks and extend the upload expiry.
    /// Use this to continue an interrupted upload.
    /// </remarks>
    [HttpPost("media/chunked/{uploadId}/resume")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(ResumeUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResumeUploadResponse>> ResumeUpload(Guid uploadId)
    {
        var userId = GetUserId();
        var response = await _chunkedUploadService.ResumeUploadAsync(
            new ResumeUploadRequest { UploadId = uploadId }, userId);

        if (response.Status is "NotFound" or "Failed")
            return BadRequest(response);

        return Ok(response);
    }

    /// <summary>
    /// Cancel an upload and cleanup temporary chunks
    /// </summary>
    [HttpPost("media/chunked/{uploadId}/cancel")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(CancelUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CancelUploadResponse>> CancelUpload(
        Guid uploadId,
        [FromBody] CancelUploadRequest? request = null)
    {
        var userId = GetUserId();
        var cancelRequest = request ?? new CancelUploadRequest { UploadId = uploadId };
        cancelRequest.UploadId = uploadId;

        var response = await _chunkedUploadService.CancelUploadAsync(cancelRequest, userId);

        if (response.Status == "NotFound")
            return NotFound(response);

        return Ok(response);
    }

    /// <summary>
    /// Associate uploaded media with an entity
    /// </summary>
    /// <remarks>
    /// Link a completed upload to a Visitor, Delivery, or Complaint entity.
    /// The media URL will be set on the specified field.
    /// </remarks>
    [HttpPost("media/chunked/associate")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(AssociateMediaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AssociateMediaResponse>> AssociateMedia([FromBody] AssociateMediaRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _chunkedUploadService.AssociateMediaAsync(request, userId);

        if (response.Status is "NotFound" or "UploadNotComplete" or "EntityNotFound")
            return BadRequest(response);

        return Ok(response);
    }

    /// <summary>
    /// List user's uploads with filtering
    /// </summary>
    [HttpGet("media/chunked")]
    [Authorize(Policy = "SecurityPersonnel")]
    [ProducesResponseType(typeof(UploadListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UploadListResponse>> ListUploads([FromQuery] UploadListQuery query)
    {
        var userId = GetUserId();
        var response = await _chunkedUploadService.GetUploadsAsync(query, userId);

        return Ok(response);
    }

    #endregion

    #region Retry Queue Management

    /// <summary>
    /// Get retry queue items with filtering
    /// </summary>
    [HttpGet("retries")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(RetryItemListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RetryItemListResponse>> GetRetryItems([FromQuery] RetryItemQuery query)
    {
        var response = await _retryService.GetRetryItemsAsync(query);
        return Ok(response);
    }

    /// <summary>
    /// Get retry item details by ID
    /// </summary>
    [HttpGet("retries/{retryId:guid}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(RetryItemDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RetryItemDetail>> GetRetryItemById(Guid retryId)
    {
        var item = await _retryService.GetRetryItemByIdAsync(retryId);
        if (item == null)
            return NotFound(new { message = "Retry item not found" });

        return Ok(item);
    }

    /// <summary>
    /// Manually retry failed operations
    /// </summary>
    [HttpPost("retries/manual")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(ManualRetryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ManualRetryResponse>> ManualRetry([FromBody] ManualRetryRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.RetryIds == null && request.Filter == null)
            return BadRequest(new { message = "Either RetryIds or Filter must be specified" });

        var userId = GetUserId();
        var response = await _retryService.ManualRetryAsync(request, userId);
        return Ok(response);
    }

    /// <summary>
    /// Get retry queue statistics
    /// </summary>
    [HttpGet("retries/statistics")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(RetryQueueStatistics), StatusCodes.Status200OK)]
    public async Task<ActionResult<RetryQueueStatistics>> GetRetryStatistics([FromQuery] Guid? societyId = null)
    {
        var stats = await _retryService.GetRetryQueueStatisticsAsync(societyId);
        return Ok(stats);
    }

    #endregion

    #region Dead-Letter Queue Management

    /// <summary>
    /// Get dead-letter queue items with filtering
    /// </summary>
    [HttpGet("dead-letter")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DeadLetterListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DeadLetterListResponse>> GetDeadLetterItems([FromQuery] DeadLetterQuery query)
    {
        var response = await _retryService.GetDeadLetterItemsAsync(query);
        return Ok(response);
    }

    /// <summary>
    /// Get dead-letter item details by ID
    /// </summary>
    [HttpGet("dead-letter/{deadLetterId:guid}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DeadLetterItemDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeadLetterItemDetail>> GetDeadLetterItemById(Guid deadLetterId)
    {
        var item = await _retryService.GetDeadLetterItemByIdAsync(deadLetterId);
        if (item == null)
            return NotFound(new { message = "Dead-letter item not found" });

        return Ok(item);
    }

    /// <summary>
    /// Requeue dead-letter items for retry
    /// </summary>
    [HttpPost("dead-letter/requeue")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(RequeueDeadLetterResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RequeueDeadLetterResponse>> RequeueDeadLetterItems([FromBody] RequeueDeadLetterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.DeadLetterIds == null || request.DeadLetterIds.Count == 0)
            return BadRequest(new { message = "DeadLetterIds is required" });

        var userId = GetUserId();
        var response = await _retryService.RequeueDeadLetterItemsAsync(request, userId);
        return Ok(response);
    }

    /// <summary>
    /// Discard dead-letter items (mark as reviewed and dismissed)
    /// </summary>
    [HttpPost("dead-letter/discard")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(DiscardDeadLetterResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiscardDeadLetterResponse>> DiscardDeadLetterItems([FromBody] DiscardDeadLetterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var response = await _retryService.DiscardDeadLetterItemsAsync(request, userId);
        return Ok(response);
    }

    #endregion

    #region Error Statistics & Health

    /// <summary>
    /// Get error statistics for sync operations
    /// </summary>
    [HttpGet("errors/statistics")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(ErrorStatisticsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ErrorStatisticsResponse>> GetErrorStatistics([FromQuery] ErrorStatisticsQuery query)
    {
        var response = await _retryService.GetErrorStatisticsAsync(query);
        return Ok(response);
    }

    /// <summary>
    /// Get sync service health status including retry queues
    /// </summary>
    [HttpGet("errors/health")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(typeof(SyncHealthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SyncHealthResponse>> GetSyncHealth()
    {
        var response = await _retryService.GetSyncHealthAsync();
        return Ok(response);
    }

    /// <summary>
    /// Check if an error code is retryable
    /// </summary>
    [HttpGet("errors/retryable/{errorCode}")]
    [Authorize(Policy = "AdminRoles")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> CheckRetryableError(string errorCode)
    {
        var isRetryable = _retryService.IsRetryableError(errorCode);
        return Ok(new
        {
            errorCode,
            isRetryable,
            message = isRetryable
                ? "This error type will be automatically retried"
                : "This error type will be sent directly to dead-letter queue"
        });
    }

    #endregion

    /// <summary>
    /// Health check for sync service
    /// </summary>
    [HttpGet("health")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult HealthCheck()
    {
        return Ok(new
        {
            status = "healthy",
            serverTime = DateTime.UtcNow,
            supportedEntityTypes = new[] { "Visitor", "VisitorCheckout", "Delivery", "DeliveryStatus", "Complaint" },
            maxBatchSize = 100,
            maxMediaSizeMB = 50,
            maxChunkedUploadMB = 500,
            chunkedUploadSupported = true,
            apiVersion = "1.1"
        });
    }
}
