using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Sync;
using Society_Management.Models.Entities;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Society_Management.Services;

public interface IOfflineSyncService
{
    // Sync Operations
    Task<SyncBatchResponse> ProcessSyncBatchAsync(SyncBatchRequest request, Guid userId, string? ipAddress, string? userAgent);
    Task<SyncServerChanges> GetServerChangesAsync(Guid societyId, DateTime sinceTimestamp, List<string>? entityTypes, int maxResults = 100);

    // Device Registration
    Task<RegisterDeviceResponse> RegisterDeviceAsync(RegisterDeviceRequest request, Guid userId);
    Task<SyncStatusResponse> GetSyncStatusAsync(string deviceIdentifier, Guid userId);
    Task<bool> UpdateDevicePushTokenAsync(Guid deviceId, string pushToken);

    // Conflict Resolution
    Task<ResolveConflictResponse> ResolveConflictAsync(ResolveConflictRequest request, Guid userId);
    Task<List<SyncConflictInfo>> GetUnresolvedConflictsAsync(Guid userId);
    Task<List<ExtendedConflictInfo>> GetUnresolvedConflictsExtendedAsync(Guid userId);
    Task<ResolveConflictResponse> ResolveConflictWithStrategyAsync(ResolveConflictWithStrategyRequest request, Guid userId);
    Task<BatchResolveConflictsResponse> BatchResolveConflictsAsync(BatchResolveConflictsRequest request, Guid userId);

    // Duplicate & Sequence Validation
    Task<DuplicateCheckResponse> CheckDuplicateAsync(DuplicateCheckRequest request);
    Task<SequenceValidationResponse> ValidateSequenceAsync(SequenceValidationRequest request);

    // Conflict Analysis
    Task<ConflictAnalysisResponse> GetConflictAnalysisAsync(ConflictAnalysisRequest request);
    Task<MergePreviewResponse> GetMergePreviewAsync(MergePreviewRequest request);

    // Idempotency
    Task<IdempotencyCheckResponse> CheckIdempotencyAsync(IdempotencyCheckRequest request);

    // Sync History
    Task<SyncSessionListResponse> GetSyncSessionsAsync(SyncSessionQuery query);
    Task<SyncSessionSummary?> GetSyncSessionByIdAsync(Guid sessionId);
}

public class OfflineSyncService : IOfflineSyncService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<OfflineSyncService> _logger;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IVisitorService _visitorService;
    private readonly IDeliveryService _deliveryService;
    private readonly IComplaintService _complaintService;
    private readonly ITicketIdGeneratorService _ticketIdService;
    private readonly IConflictResolutionService _conflictResolutionService;

    private const string SyncMediaContainer = "sync-media";

    public OfflineSyncService(
        SocietyManagementDbContext context,
        ILogger<OfflineSyncService> logger,
        IBlobStorageService blobStorageService,
        IVisitorService visitorService,
        IDeliveryService deliveryService,
        IComplaintService complaintService,
        ITicketIdGeneratorService ticketIdService,
        IConflictResolutionService conflictResolutionService)
    {
        _context = context;
        _logger = logger;
        _blobStorageService = blobStorageService;
        _visitorService = visitorService;
        _deliveryService = deliveryService;
        _complaintService = complaintService;
        _ticketIdService = ticketIdService;
        _conflictResolutionService = conflictResolutionService;
    }

    #region Sync Operations

    public async Task<SyncBatchResponse> ProcessSyncBatchAsync(
        SyncBatchRequest request,
        Guid userId,
        string? ipAddress,
        string? userAgent)
    {
        var stopwatch = Stopwatch.StartNew();

        // Get or create device
        var device = await GetOrCreateDeviceAsync(request.DeviceId, request.DeviceType, userId, request.SocietyId);

        // Create sync session
        var session = new OfflineSyncSession
        {
            SessionId = Guid.NewGuid(),
            DeviceId = device.DeviceId,
            UserId = userId,
            SocietyId = request.SocietyId ?? device.SocietyId,
            DeviceType = request.DeviceType,
            AppVersion = request.AppVersion,
            Status = "Processing",
            TotalOperations = request.Operations.Count,
            LastSyncTimestamp = request.LastSyncTimestamp,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            ProcessingStartedAt = DateTime.UtcNow
        };

        _context.OfflineSyncSessions.Add(session);
        await _context.SaveChangesAsync();

        var response = new SyncBatchResponse
        {
            SessionId = session.SessionId,
            ServerTimestamp = DateTime.UtcNow,
            TotalOperations = request.Operations.Count
        };

        try
        {
            // Process media uploads first (we need URLs before processing operations)
            var mediaUrlMap = new Dictionary<string, string>();
            if (request.MediaUploads?.Any() == true)
            {
                mediaUrlMap = await ProcessMediaUploadsAsync(session, request.MediaUploads);
                
                foreach (var media in mediaUrlMap)
                {
                    response.MediaMappings[media.Key] = new SyncMediaMapping
                    {
                        TempMediaId = media.Key,
                        ServerUrl = media.Value,
                        Status = "Success"
                    };
                }
            }

            // Process operations in order
            var orderedOps = request.Operations.OrderBy(o => o.SequenceNumber).ToList();
            
            foreach (var operation in orderedOps)
            {
                var opResult = await ProcessSingleOperationAsync(session, operation, mediaUrlMap, userId);
                response.OperationResults.Add(opResult);

                if (opResult.Status == "Success")
                {
                    response.SuccessCount++;
                    if (opResult.ServerId.HasValue)
                    {
                        response.IdMappings[operation.TempId] = new SyncIdMapping
                        {
                            TempId = operation.TempId,
                            ServerId = opResult.ServerId.Value,
                            EntityType = operation.EntityType,
                            Status = "Success"
                        };
                    }
                }
                else if (opResult.Status == "Skipped")
                {
                    response.SkippedCount++;
                }
                else if (opResult.Status == "Conflict")
                {
                    response.ConflictCount++;
                }
                else
                {
                    response.FailedCount++;
                }
            }

            // Get server changes if requested
            if (request.RequestServerChanges && session.SocietyId.HasValue)
            {
                response.ServerChanges = await GetServerChangesAsync(
                    session.SocietyId.Value,
                    request.LastSyncTimestamp ?? DateTime.UtcNow.AddDays(-7),
                    request.RequestedEntityTypes);
            }

            // Update session status
            session.Status = response.FailedCount == 0 ? "Completed" : "PartiallyCompleted";
            session.SuccessfulOperations = response.SuccessCount;
            session.FailedOperations = response.FailedCount;
            session.SkippedOperations = response.SkippedCount;
            session.ProcessingCompletedAt = DateTime.UtcNow;
            session.ProcessingDurationMs = stopwatch.ElapsedMilliseconds;

            // Update device last sync
            device.LastSyncAt = DateTime.UtcNow;
            device.LastSyncSessionId = session.SessionId;
            device.TotalSyncs++;

            await _context.SaveChangesAsync();

            response.Status = session.Status;
            response.ProcessingDurationMs = stopwatch.ElapsedMilliseconds;

            _logger.LogInformation(
                "Sync completed for device {DeviceId}. Session: {SessionId}. " +
                "Success: {Success}, Failed: {Failed}, Skipped: {Skipped}, Duration: {Duration}ms",
                device.DeviceId, session.SessionId,
                response.SuccessCount, response.FailedCount, response.SkippedCount,
                stopwatch.ElapsedMilliseconds);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sync batch processing failed for session {SessionId}", session.SessionId);

            session.Status = "Failed";
            session.ErrorMessage = ex.Message;
            session.ProcessingCompletedAt = DateTime.UtcNow;
            session.ProcessingDurationMs = stopwatch.ElapsedMilliseconds;
            await _context.SaveChangesAsync();

            response.Status = "Failed";
            response.ErrorMessage = ex.Message;
            response.ProcessingDurationMs = stopwatch.ElapsedMilliseconds;

            return response;
        }
    }

    private async Task<Dictionary<string, string>> ProcessMediaUploadsAsync(
        OfflineSyncSession session,
        List<SyncMediaUpload> mediaUploads)
    {
        var urlMap = new Dictionary<string, string>();

        foreach (var media in mediaUploads)
        {
            try
            {
                var bytes = Convert.FromBase64String(media.Base64Content);
                var fileName = $"{session.SessionId}/{media.TempMediaId}_{Guid.NewGuid()}{GetExtension(media.ContentType)}";

                using var stream = new MemoryStream(bytes);
                var uploadResult = await _blobStorageService.UploadFileAsync(
                    SyncMediaContainer,
                    fileName,
                    stream,
                    media.ContentType ?? "image/jpeg");

                if (uploadResult.Success && uploadResult.FileUrl != null)
                {
                    urlMap[media.TempMediaId] = uploadResult.FileUrl;

                    // Record media upload
                    var syncMedia = new OfflineSyncMedia
                    {
                        MediaId = Guid.NewGuid(),
                        SessionId = session.SessionId,
                        OperationId = Guid.Empty, // Will be updated when operation is processed
                        TempMediaId = media.TempMediaId,
                        ServerUrl = uploadResult.FileUrl,
                        MediaType = media.MediaType,
                        FileName = media.FileName,
                        ContentType = media.ContentType,
                        FileSizeBytes = bytes.Length,
                        Status = "Uploaded",
                        UploadedAt = DateTime.UtcNow
                    };

                    _context.OfflineSyncMedia.Add(syncMedia);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload media {TempMediaId}", media.TempMediaId);
            }
        }

        await _context.SaveChangesAsync();
        return urlMap;
    }

    private async Task<SyncOperationResult> ProcessSingleOperationAsync(
        OfflineSyncSession session,
        SyncOperation operation,
        Dictionary<string, string> mediaUrlMap,
        Guid userId)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new SyncOperationResult
        {
            TempId = operation.TempId,
            EntityType = operation.EntityType,
            OperationType = operation.OperationType
        };

        // Create operation record
        var syncOp = new OfflineSyncOperation
        {
            OperationId = Guid.NewGuid(),
            SessionId = session.SessionId,
            TempId = operation.TempId,
            EntityType = operation.EntityType,
            OperationType = operation.OperationType,
            SequenceNumber = operation.SequenceNumber,
            ClientTimestamp = operation.ClientTimestamp,
            Payload = JsonSerializer.Serialize(operation.Data),
            PayloadHash = ComputeHash(JsonSerializer.Serialize(operation.Data)),
            Status = "Processing"
        };

        _context.OfflineSyncOperations.Add(syncOp);

        try
        {
            // Enhanced duplicate detection using ConflictResolutionService
            var duplicateCheck = await _conflictResolutionService.CheckForDuplicateAsync(operation, session.SessionId);

            if (duplicateCheck.IsDuplicate)
            {
                syncOp.Status = "Skipped";
                syncOp.ErrorCode = duplicateCheck.DuplicateType == "TempIdRetry" ? "RETRY_DETECTED" : "DUPLICATE";
                syncOp.ErrorMessage = $"Operation already processed (confidence: {duplicateCheck.Confidence:P0})";
                syncOp.ProcessedAt = DateTime.UtcNow;
                syncOp.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

                // Return existing server ID if available (idempotent behavior)
                if (duplicateCheck.OriginalServerId.HasValue)
                {
                    result.ServerId = duplicateCheck.OriginalServerId;
                }

                result.Status = "Skipped";
                result.ErrorCode = syncOp.ErrorCode;
                result.ErrorMessage = syncOp.ErrorMessage;
                result.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

                _logger.LogInformation(
                    "Duplicate operation detected: TempId={TempId}, Type={DuplicateType}, OriginalServerId={ServerId}",
                    operation.TempId, duplicateCheck.DuplicateType, duplicateCheck.OriginalServerId);

                return result;
            }

            // Check for conflicts on update operations
            if (operation.OperationType == "Update" && operation.ServerId.HasValue)
            {
                var conflictCheck = await _conflictResolutionService.DetectConflictAsync(operation, operation.ServerId);

                if (conflictCheck.HasConflict)
                {
                    // Create conflict record
                    var conflict = new SyncConflict
                    {
                        ConflictId = Guid.NewGuid(),
                        SessionId = session.SessionId,
                        OperationId = syncOp.OperationId,
                        EntityType = operation.EntityType,
                        ServerEntityId = conflictCheck.ServerEntityId,
                        ConflictType = conflictCheck.ConflictType ?? "Unknown",
                        ClientData = JsonSerializer.Serialize(operation.Data),
                        ServerData = conflictCheck.ServerData != null ? JsonSerializer.Serialize(conflictCheck.ServerData) : null,
                        OccurredAt = DateTime.UtcNow
                    };

                    _context.SyncConflicts.Add(conflict);

                    // Try auto-resolution based on strategy
                    if (conflictCheck.SuggestedStrategy != ConflictResolutionStrategy.ManualReview)
                    {
                        var mergeResult = await _conflictResolutionService.MergeDataAsync(
                            operation.EntityType,
                            operation.Data,
                            conflictCheck.ServerData!,
                            conflictCheck.SuggestedStrategy);

                        if (!mergeResult.RequiresManualReview)
                        {
                            // Auto-resolve the conflict
                            conflict.Resolution = conflictCheck.SuggestedStrategy.ToString();
                            conflict.ResolvedData = JsonSerializer.Serialize(mergeResult.MergedData);
                            conflict.ResolvedAt = DateTime.UtcNow;

                            _logger.LogInformation(
                                "Conflict auto-resolved: TempId={TempId}, Strategy={Strategy}",
                                operation.TempId, conflictCheck.SuggestedStrategy);
                        }
                        else
                        {
                            syncOp.Status = "Conflict";
                            syncOp.ErrorCode = "CONFLICT_MANUAL_REVIEW";
                            syncOp.ErrorMessage = conflictCheck.Description;
                            syncOp.ProcessedAt = DateTime.UtcNow;
                            syncOp.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

                            result.Status = "Conflict";
                            result.ErrorCode = "CONFLICT_MANUAL_REVIEW";
                            result.ErrorMessage = conflictCheck.Description;
                            result.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

                            return result;
                        }
                    }
                    else
                    {
                        syncOp.Status = "Conflict";
                        syncOp.ErrorCode = "CONFLICT_REQUIRES_RESOLUTION";
                        syncOp.ErrorMessage = conflictCheck.Description;
                        syncOp.ProcessedAt = DateTime.UtcNow;
                        syncOp.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

                        result.Status = "Conflict";
                        result.ErrorCode = "CONFLICT_REQUIRES_RESOLUTION";
                        result.ErrorMessage = conflictCheck.Description;
                        result.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

                        return result;
                    }
                }
            }

            // Process based on entity type
            Guid? serverId = null;

            switch (operation.EntityType)
            {
                case "Visitor":
                    serverId = await ProcessVisitorOperationAsync(operation, mediaUrlMap, userId, session.SocietyId!.Value);
                    break;

                case "VisitorCheckout":
                    await ProcessVisitorCheckoutAsync(operation, userId);
                    serverId = operation.ServerId;
                    break;

                case "Delivery":
                    serverId = await ProcessDeliveryOperationAsync(operation, mediaUrlMap, userId, session.SocietyId!.Value);
                    break;

                case "DeliveryStatus":
                    await ProcessDeliveryStatusUpdateAsync(operation, mediaUrlMap, userId);
                    serverId = operation.ServerId;
                    break;

                case "Complaint":
                    serverId = await ProcessComplaintOperationAsync(operation, mediaUrlMap, userId, session.SocietyId!.Value);
                    break;

                default:
                    throw new NotSupportedException($"Entity type '{operation.EntityType}' is not supported for offline sync");
            }

            syncOp.ServerId = serverId;
            syncOp.Status = "Success";
            syncOp.ProcessedAt = DateTime.UtcNow;
            syncOp.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

            result.ServerId = serverId;
            result.Status = "Success";
            result.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process operation {TempId} of type {EntityType}",
                operation.TempId, operation.EntityType);

            syncOp.Status = "Failed";
            syncOp.ErrorCode = "PROCESSING_ERROR";
            syncOp.ErrorMessage = ex.Message;
            syncOp.ProcessedAt = DateTime.UtcNow;
            syncOp.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;

            result.Status = "Failed";
            result.ErrorCode = "PROCESSING_ERROR";
            result.ErrorMessage = ex.Message;
            result.ProcessingDurationMs = (int)stopwatch.ElapsedMilliseconds;
        }

        return result;
    }

    private async Task<Guid> ProcessVisitorOperationAsync(
        SyncOperation operation,
        Dictionary<string, string> mediaUrlMap,
        Guid userId,
        Guid societyId)
    {
        var data = JsonSerializer.Deserialize<SyncVisitorEntry>(
            JsonSerializer.Serialize(operation.Data),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // Generate pass number
        var passNumber = await GenerateVisitorPassNumberAsync(societyId);

        var visitor = new Visitor
        {
            VisitorId = Guid.NewGuid(),
            SocietyId = societyId,
            UnitId = data.UnitId ?? throw new InvalidOperationException("UnitId is required"),
            PassNumber = passNumber,
            Name = data.Name,
            Mobile = data.Mobile,
            Purpose = data.Purpose,
            PurposeDetails = data.PurposeDetails,
            CompanyName = data.CompanyName,
            NumberOfVisitors = data.NumberOfVisitors,
            HasVehicle = data.HasVehicle,
            VehicleType = data.VehicleType,
            VehicleNumber = data.VehicleNumber,
            CarryingItems = data.CarryingItems,
            ItemsDescription = data.ItemsDescription,
            IdProofType = data.IdProofType,
            IdProofNumber = data.IdProofNumber,
            EntryTime = data.EntryTime,
            EntryGate = data.EntryGate,
            Status = "CheckedIn",
            Notes = data.Notes,
            SecurityRemarks = data.SecurityRemarks,
            CheckedInBy = userId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        // Set photo URL if uploaded
        if (!string.IsNullOrEmpty(data.PhotoTempId) && mediaUrlMap.TryGetValue(data.PhotoTempId, out var photoUrl))
        {
            visitor.PhotoUrl = photoUrl;
        }

        _context.Visitors.Add(visitor);
        await _context.SaveChangesAsync();

        return visitor.VisitorId;
    }

    private async Task ProcessVisitorCheckoutAsync(SyncOperation operation, Guid userId)
    {
        var data = JsonSerializer.Deserialize<SyncVisitorCheckout>(
            JsonSerializer.Serialize(operation.Data),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        var visitor = await _context.Visitors.FindAsync(data.VisitorId)
            ?? throw new KeyNotFoundException($"Visitor {data.VisitorId} not found");

        if (visitor.Status == "CheckedOut")
            return; // Already checked out

        visitor.ExitTime = data.ExitTime;
        visitor.ExitGate = data.ExitGate;
        visitor.Status = "CheckedOut";
        visitor.CheckedOutBy = userId;
        visitor.UpdatedAt = DateTime.UtcNow;
        visitor.UpdatedBy = userId;

        if (!string.IsNullOrEmpty(data.SecurityRemarks))
        {
            visitor.SecurityRemarks = string.IsNullOrEmpty(visitor.SecurityRemarks)
                ? data.SecurityRemarks
                : $"{visitor.SecurityRemarks}; Exit: {data.SecurityRemarks}";
        }

        await _context.SaveChangesAsync();
    }

    private async Task<Guid> ProcessDeliveryOperationAsync(
        SyncOperation operation,
        Dictionary<string, string> mediaUrlMap,
        Guid userId,
        Guid societyId)
    {
        var data = JsonSerializer.Deserialize<SyncDeliveryEntry>(
            JsonSerializer.Serialize(operation.Data),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // Generate tracking number
        var trackingNumber = await GenerateDeliveryTrackingNumberAsync(societyId);

        var delivery = new Delivery
        {
            DeliveryId = Guid.NewGuid(),
            SocietyId = societyId,
            UnitId = data.UnitId,
            TrackingNumber = trackingNumber,
            CourierCompany = data.CourierCompany,
            CourierPersonName = data.CourierPersonName,
            CourierMobile = data.CourierMobile,
            AwbNumber = data.AwbNumber,
            DeliveryType = data.DeliveryType,
            PackageDescription = data.PackageDescription,
            PackageCount = data.PackageCount,
            PackageSize = data.PackageSize,
            IsCod = data.IsCod,
            CodAmount = data.CodAmount,
            VehicleType = data.VehicleType,
            VehicleNumber = data.VehicleNumber,
            EntryTime = data.EntryTime,
            EntryGate = data.EntryGate,
            Status = "AtGate",
            Notes = data.Notes,
            LoggedBy = userId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        // Set photo URLs if uploaded
        if (!string.IsNullOrEmpty(data.PackagePhotoTempId) && mediaUrlMap.TryGetValue(data.PackagePhotoTempId, out var packagePhotoUrl))
        {
            delivery.PackagePhotoUrl = packagePhotoUrl;
        }

        if (!string.IsNullOrEmpty(data.CourierPhotoTempId) && mediaUrlMap.TryGetValue(data.CourierPhotoTempId, out var courierPhotoUrl))
        {
            delivery.CourierPhotoUrl = courierPhotoUrl;
        }

        _context.Deliveries.Add(delivery);
        await _context.SaveChangesAsync();

        return delivery.DeliveryId;
    }

    private async Task ProcessDeliveryStatusUpdateAsync(
        SyncOperation operation,
        Dictionary<string, string> mediaUrlMap,
        Guid userId)
    {
        var data = JsonSerializer.Deserialize<SyncDeliveryStatusUpdate>(
            JsonSerializer.Serialize(operation.Data),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        var delivery = await _context.Deliveries.FindAsync(data.DeliveryId)
            ?? throw new KeyNotFoundException($"Delivery {data.DeliveryId} not found");

        var oldStatus = delivery.Status;
        delivery.Status = data.NewStatus;
        delivery.UpdatedAt = DateTime.UtcNow;
        delivery.UpdatedBy = userId;

        if (data.ExitTime.HasValue)
        {
            delivery.ExitTime = data.ExitTime;
            delivery.ExitGate = data.ExitGate;
            delivery.ExitLoggedBy = userId;
        }

        if (!string.IsNullOrEmpty(data.CollectedBy))
        {
            delivery.CollectedBy = data.CollectedBy;
            delivery.CollectorName = data.CollectorName;
            delivery.CollectorMobile = data.CollectorMobile;
            delivery.CollectedAt = DateTime.UtcNow;
        }

        if (!string.IsNullOrEmpty(data.CollectionProofTempId) && mediaUrlMap.TryGetValue(data.CollectionProofTempId, out var proofUrl))
        {
            delivery.CollectionProofUrl = proofUrl;
        }

        if (!string.IsNullOrEmpty(data.SecurityRemarks))
        {
            delivery.SecurityRemarks = string.IsNullOrEmpty(delivery.SecurityRemarks)
                ? data.SecurityRemarks
                : $"{delivery.SecurityRemarks}; {data.SecurityRemarks}";
        }

        // Add status history
        var history = new DeliveryStatusHistory
        {
            HistoryId = Guid.NewGuid(),
            DeliveryId = delivery.DeliveryId,
            FromStatus = oldStatus,
            ToStatus = data.NewStatus,
            ChangedBy = userId,
            ChangedAt = DateTime.UtcNow
        };

        _context.DeliveryStatusHistories.Add(history);
        await _context.SaveChangesAsync();
    }

    private async Task<Guid> ProcessComplaintOperationAsync(
        SyncOperation operation,
        Dictionary<string, string> mediaUrlMap,
        Guid userId,
        Guid societyId)
    {
        var data = JsonSerializer.Deserialize<SyncComplaintEntry>(
            JsonSerializer.Serialize(operation.Data),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // Generate complaint number
        var ticketResult = await _ticketIdService.GenerateAsync("CMP", societyId);
        var complaintNumber = ticketResult.TicketId;

        var complaint = new Complaint
        {
            ComplaintId = Guid.NewGuid(),
            SocietyId = societyId,
            ComplaintNumber = complaintNumber,
            CategoryId = data.CategoryId ?? Guid.Empty,
            BuildingId = data.BuildingId,
            Location = data.Location,
            Subject = data.Subject,
            Description = data.Description,
            Urgency = data.Urgency,
            Status = "Open",
            RaisedBy = userId,
            RaisedAt = DateTime.UtcNow,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Complaints.Add(complaint);

        // Add attachments
        if (data.PhotoTempIds?.Any() == true)
        {
            int order = 1;
            foreach (var photoTempId in data.PhotoTempIds)
            {
                if (mediaUrlMap.TryGetValue(photoTempId, out var photoUrl))
                {
                    var attachment = new ComplaintAttachment
                    {
                        AttachmentId = Guid.NewGuid(),
                        ComplaintId = complaint.ComplaintId,
                        FileName = $"photo_{order}.jpg",
                        OriginalFileName = $"photo_{order}.jpg",
                        ContentType = "image/jpeg",
                        FileType = "Image",
                        BlobUrl = photoUrl,
                        ContainerName = SyncMediaContainer,
                        DisplayOrder = order++,
                        IsInitialAttachment = true,
                        UploadedBy = userId,
                        UploadedAt = DateTime.UtcNow
                    };

                    _context.ComplaintAttachments.Add(attachment);
                }
            }
        }

        await _context.SaveChangesAsync();
        return complaint.ComplaintId;
    }

    public async Task<SyncServerChanges> GetServerChangesAsync(
        Guid societyId,
        DateTime sinceTimestamp,
        List<string>? entityTypes,
        int maxResults = 100)
    {
        var changes = new SyncServerChanges
        {
            SinceTimestamp = sinceTimestamp,
            UntilTimestamp = DateTime.UtcNow
        };

        var entityChanges = new List<SyncEntityChange>();

        // Get visitor changes
        if (entityTypes == null || entityTypes.Contains("Visitor"))
        {
            var visitors = await _context.Visitors
                .Where(v => v.SocietyId == societyId)
                .Where(v => v.UpdatedAt > sinceTimestamp || v.CreatedAt > sinceTimestamp)
                .OrderByDescending(v => v.UpdatedAt ?? v.CreatedAt)
                .Take(maxResults)
                .Select(v => new SyncEntityChange
                {
                    EntityId = v.VisitorId,
                    EntityType = "Visitor",
                    ChangeType = v.CreatedAt > sinceTimestamp ? "Created" : "Updated",
                    ChangedAt = v.UpdatedAt ?? v.CreatedAt,
                    Data = new
                    {
                        v.VisitorId,
                        v.UnitId,
                        v.PassNumber,
                        v.Name,
                        v.Mobile,
                        v.Purpose,
                        v.Status,
                        v.EntryTime,
                        v.ExitTime,
                        v.PhotoUrl
                    }
                })
                .ToListAsync();

            entityChanges.AddRange(visitors);
        }

        // Get delivery changes
        if (entityTypes == null || entityTypes.Contains("Delivery"))
        {
            var deliveries = await _context.Deliveries
                .Where(d => d.SocietyId == societyId)
                .Where(d => d.UpdatedAt > sinceTimestamp || d.CreatedAt > sinceTimestamp)
                .OrderByDescending(d => d.UpdatedAt ?? d.CreatedAt)
                .Take(maxResults)
                .Select(d => new SyncEntityChange
                {
                    EntityId = d.DeliveryId,
                    EntityType = "Delivery",
                    ChangeType = d.CreatedAt > sinceTimestamp ? "Created" : "Updated",
                    ChangedAt = d.UpdatedAt ?? d.CreatedAt,
                    Data = new
                    {
                        d.DeliveryId,
                        d.UnitId,
                        d.TrackingNumber,
                        d.CourierCompany,
                        d.DeliveryType,
                        d.Status,
                        d.EntryTime,
                        d.PackagePhotoUrl
                    }
                })
                .ToListAsync();

            entityChanges.AddRange(deliveries);
        }

        changes.Changes = entityChanges.OrderByDescending(c => c.ChangedAt).Take(maxResults).ToList();
        changes.TotalChanges = entityChanges.Count;
        changes.HasMore = entityChanges.Count > maxResults;

        return changes;
    }

    #endregion

    #region Device Registration

    public async Task<RegisterDeviceResponse> RegisterDeviceAsync(RegisterDeviceRequest request, Guid userId)
    {
        var existing = await _context.SyncDevices
            .FirstOrDefaultAsync(d => d.DeviceIdentifier == request.DeviceIdentifier && d.UserId == userId);

        if (existing != null)
        {
            // Update existing device
            existing.DeviceName = request.DeviceName;
            existing.OsVersion = request.OsVersion;
            existing.AppVersion = request.AppVersion;
            existing.PushToken = request.PushToken;
            existing.SocietyId = request.SocietyId ?? existing.SocietyId;
            existing.IsActive = true;
            existing.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new RegisterDeviceResponse
            {
                DeviceId = existing.DeviceId,
                DeviceIdentifier = existing.DeviceIdentifier,
                IsNewDevice = false,
                LastSyncAt = existing.LastSyncAt,
                Message = "Device updated successfully"
            };
        }

        var device = new SyncDevice
        {
            DeviceId = Guid.NewGuid(),
            UserId = userId,
            SocietyId = request.SocietyId,
            DeviceIdentifier = request.DeviceIdentifier,
            DeviceType = request.DeviceType,
            DeviceName = request.DeviceName,
            OsVersion = request.OsVersion,
            AppVersion = request.AppVersion,
            PushToken = request.PushToken,
            IsActive = true,
            RegisteredAt = DateTime.UtcNow
        };

        _context.SyncDevices.Add(device);
        await _context.SaveChangesAsync();

        _logger.LogInformation("New device registered: {DeviceId} for user {UserId}", device.DeviceId, userId);

        return new RegisterDeviceResponse
        {
            DeviceId = device.DeviceId,
            DeviceIdentifier = device.DeviceIdentifier,
            IsNewDevice = true,
            Message = "Device registered successfully"
        };
    }

    public async Task<SyncStatusResponse> GetSyncStatusAsync(string deviceIdentifier, Guid userId)
    {
        var device = await _context.SyncDevices
            .FirstOrDefaultAsync(d => d.DeviceIdentifier == deviceIdentifier && d.UserId == userId);

        if (device == null)
        {
            return new SyncStatusResponse
            {
                RequiresFullSync = true,
                RequiresFullSyncReason = "Device not registered",
                ServerTime = DateTime.UtcNow,
                SupportedEntityTypes = ["Visitor", "Delivery", "Complaint", "VisitorCheckout", "DeliveryStatus"]
            };
        }

        var pendingChanges = 0;
        if (device.LastSyncAt.HasValue && device.SocietyId.HasValue)
        {
            pendingChanges = await _context.Visitors
                .Where(v => v.SocietyId == device.SocietyId)
                .Where(v => v.UpdatedAt > device.LastSyncAt || v.CreatedAt > device.LastSyncAt)
                .CountAsync();

            pendingChanges += await _context.Deliveries
                .Where(d => d.SocietyId == device.SocietyId)
                .Where(d => d.UpdatedAt > device.LastSyncAt || d.CreatedAt > device.LastSyncAt)
                .CountAsync();
        }

        return new SyncStatusResponse
        {
            DeviceId = device.DeviceId,
            LastSyncAt = device.LastSyncAt,
            PendingServerChanges = pendingChanges,
            RequiresFullSync = device.LastSyncAt == null || device.LastSyncAt < DateTime.UtcNow.AddDays(-7),
            RequiresFullSyncReason = device.LastSyncAt == null ? "First sync" :
                device.LastSyncAt < DateTime.UtcNow.AddDays(-7) ? "Last sync too old" : null,
            ServerTime = DateTime.UtcNow,
            SupportedEntityTypes = ["Visitor", "Delivery", "Complaint", "VisitorCheckout", "DeliveryStatus"],
            MinAppVersion = "1.0.0"
        };
    }

    public async Task<bool> UpdateDevicePushTokenAsync(Guid deviceId, string pushToken)
    {
        var device = await _context.SyncDevices.FindAsync(deviceId);
        if (device == null) return false;

        device.PushToken = pushToken;
        device.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return true;
    }

    #endregion

    #region Conflict Resolution

    public async Task<ResolveConflictResponse> ResolveConflictAsync(ResolveConflictRequest request, Guid userId)
    {
        var conflict = await _context.SyncConflicts.FindAsync(request.ConflictId);
        if (conflict == null)
        {
            return new ResolveConflictResponse
            {
                ConflictId = request.ConflictId,
                Status = "NotFound",
                ErrorMessage = "Conflict not found"
            };
        }

        if (conflict.ResolvedAt.HasValue)
        {
            return new ResolveConflictResponse
            {
                ConflictId = request.ConflictId,
                Status = "AlreadyResolved",
                EntityId = conflict.ServerEntityId
            };
        }

        conflict.Resolution = request.Resolution;
        conflict.ResolvedData = request.MergedData != null ? JsonSerializer.Serialize(request.MergedData) : null;
        conflict.ResolvedBy = userId;
        conflict.ResolvedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new ResolveConflictResponse
        {
            ConflictId = request.ConflictId,
            Status = "Resolved",
            EntityId = conflict.ServerEntityId
        };
    }

    public async Task<List<SyncConflictInfo>> GetUnresolvedConflictsAsync(Guid userId)
    {
        return await _context.SyncConflicts
            .Include(c => c.Session)
            .Where(c => c.Session!.UserId == userId && c.ResolvedAt == null)
            .Select(c => new SyncConflictInfo
            {
                ConflictId = c.ConflictId,
                TempId = c.Operation!.TempId,
                ServerId = c.ServerEntityId,
                EntityType = c.EntityType,
                ConflictType = c.ConflictType,
                Description = GetConflictDescription(c.ConflictType),
                SuggestedResolutions = new List<string> { "ClientWins", "ServerWins", "Merged" }
            })
            .ToListAsync();
    }

    private static string GetConflictDescription(string conflictType) => conflictType switch
    {
        "VersionMismatch" => "The record was modified on the server since your last sync",
        "AlreadyExists" => "A record with the same identifier already exists",
        "DeletedOnServer" => "The record was deleted on the server",
        "ModifiedOnServer" => "The record was modified by another user",
        _ => "A conflict occurred during synchronization"
    };

    public async Task<List<ExtendedConflictInfo>> GetUnresolvedConflictsExtendedAsync(Guid userId)
    {
        return await _context.SyncConflicts
            .Include(c => c.Session)
            .Include(c => c.Operation)
            .Where(c => c.Session!.UserId == userId && c.ResolvedAt == null)
            .Select(c => new ExtendedConflictInfo
            {
                ConflictId = c.ConflictId,
                TempId = c.Operation!.TempId,
                ServerId = c.ServerEntityId,
                EntityType = c.EntityType,
                ConflictType = c.ConflictType,
                Description = GetConflictDescription(c.ConflictType),
                ClientData = c.ClientData != null ? JsonSerializer.Deserialize<object>(c.ClientData) : null,
                ServerData = c.ServerData != null ? JsonSerializer.Deserialize<object>(c.ServerData) : null,
                SuggestedResolutions = new List<string> { "ClientWins", "ServerWins", "FieldLevelMerge", "Manual" },
                OccurredAt = c.OccurredAt,
                RecommendedStrategy = DetermineRecommendedStrategy(c.ConflictType),
                Session = new ConflictSessionInfo
                {
                    SessionId = c.SessionId,
                    DeviceType = c.Session!.DeviceType,
                    AppVersion = c.Session.AppVersion,
                    SyncedAt = c.Session.CreatedAt
                }
            })
            .ToListAsync();
    }

    private static string DetermineRecommendedStrategy(string conflictType) => conflictType switch
    {
        "DeletedOnServer" => "ClientWins",
        "AlreadyExists" => "ServerWins",
        "ModifiedOnServer" => "FieldLevelMerge",
        "VersionMismatch" => "FieldLevelMerge",
        _ => "Manual"
    };

    public async Task<ResolveConflictResponse> ResolveConflictWithStrategyAsync(ResolveConflictWithStrategyRequest request, Guid userId)
    {
        if (!Enum.TryParse<ConflictResolutionStrategy>(request.Strategy, out var strategy))
        {
            return new ResolveConflictResponse
            {
                ConflictId = request.ConflictId,
                Status = "InvalidStrategy",
                ErrorMessage = $"Unknown strategy: {request.Strategy}"
            };
        }

        // Handle per-field resolutions
        if (request.FieldResolutions?.Any() == true)
        {
            var conflict = await _context.SyncConflicts.FindAsync(request.ConflictId);
            if (conflict == null)
            {
                return new ResolveConflictResponse
                {
                    ConflictId = request.ConflictId,
                    Status = "NotFound",
                    ErrorMessage = "Conflict not found"
                };
            }

            // Build merged data from field resolutions
            var clientData = conflict.ClientData != null
                ? JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(conflict.ClientData)
                : new Dictionary<string, JsonElement>();
            var serverData = conflict.ServerData != null
                ? JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(conflict.ServerData)
                : new Dictionary<string, JsonElement>();

            var mergedData = new Dictionary<string, object?>();

            // Start with server data as base
            if (serverData != null)
            {
                foreach (var kvp in serverData)
                {
                    mergedData[kvp.Key] = ConvertJsonElement(kvp.Value);
                }
            }

            // Apply field resolutions
            foreach (var fieldRes in request.FieldResolutions)
            {
                switch (fieldRes.Choice)
                {
                    case "UseClient" when clientData?.ContainsKey(fieldRes.FieldName) == true:
                        mergedData[fieldRes.FieldName] = ConvertJsonElement(clientData[fieldRes.FieldName]);
                        break;
                    case "CustomValue":
                        mergedData[fieldRes.FieldName] = fieldRes.CustomValue;
                        break;
                    // UseServer: already in merged from server data base
                }
            }

            request.MergedData = mergedData;
            strategy = ConflictResolutionStrategy.ManualReview;
        }

        return await _conflictResolutionService.ResolveConflictWithStrategyAsync(
            request.ConflictId, strategy, userId, request.MergedData);
    }

    private static object? ConvertJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.GetRawText()
        };
    }

    public async Task<BatchResolveConflictsResponse> BatchResolveConflictsAsync(BatchResolveConflictsRequest request, Guid userId)
    {
        var response = new BatchResolveConflictsResponse
        {
            TotalRequested = request.Resolutions.Count,
            ProcessedAt = DateTime.UtcNow
        };

        foreach (var item in request.Resolutions)
        {
            var strategy = request.ApplyUniformStrategy && !string.IsNullOrEmpty(request.UniformStrategy)
                ? request.UniformStrategy
                : item.Strategy;

            var result = await ResolveConflictWithStrategyAsync(
                new ResolveConflictWithStrategyRequest
                {
                    ConflictId = item.ConflictId,
                    Strategy = strategy,
                    MergedData = item.MergedData
                },
                userId);

            response.Results.Add(result);

            if (result.Status == "Resolved")
                response.SuccessCount++;
            else
                response.FailedCount++;
        }

        return response;
    }

    public async Task<DuplicateCheckResponse> CheckDuplicateAsync(DuplicateCheckRequest request)
    {
        var since = request.Since ?? DateTime.UtcNow.AddHours(-24);

        // Create a pseudo-operation for duplicate checking
        var operation = new SyncOperation
        {
            TempId = Guid.NewGuid().ToString(),
            EntityType = request.EntityType,
            Data = request.Data,
            ClientTimestamp = DateTime.UtcNow
        };

        var duplicateCheck = await _conflictResolutionService.CheckForDuplicateAsync(operation, Guid.Empty);

        var response = new DuplicateCheckResponse
        {
            IsDuplicate = duplicateCheck.IsDuplicate,
            IsPotentialDuplicate = duplicateCheck.IsPotentialDuplicate,
            DuplicateType = duplicateCheck.DuplicateType,
            Confidence = duplicateCheck.Confidence,
            ExistingEntityId = duplicateCheck.OriginalServerId,
            ExistingEntityTimestamp = duplicateCheck.OriginalTimestamp,
            MatchedFields = duplicateCheck.MatchedFields ?? [],
            RecommendedAction = duplicateCheck.RecommendedAction ?? "Proceed"
        };

        // Get potential matches if not an exact duplicate
        if (!duplicateCheck.IsDuplicate)
        {
            var potentialMatches = await _conflictResolutionService.FindPotentialDuplicatesAsync(
                request.EntityType, request.Data, since, 5);

            response.PotentialMatches = potentialMatches.Select(m => new PotentialDuplicateInfo
            {
                EntityId = m.EntityId,
                EntityType = m.EntityType,
                Confidence = m.Confidence,
                MatchedFields = m.MatchedFields,
                Summary = m.Summary,
                CreatedAt = m.Timestamp
            }).ToList();
        }

        return response;
    }

    public async Task<SequenceValidationResponse> ValidateSequenceAsync(SequenceValidationRequest request)
    {
        var sequenceCheck = await _conflictResolutionService.DetectSequenceConflictsAsync(request.Operations);

        return new SequenceValidationResponse
        {
            IsValid = !sequenceCheck.HasSequenceConflicts,
            HasSequenceConflicts = sequenceCheck.HasSequenceConflicts,
            CanAutoReorder = sequenceCheck.CanAutoResolve,
            Issues = sequenceCheck.Conflicts.Select(c => new SequenceIssue
            {
                IssueType = "SequenceConflict",
                Description = c.Recommendation,
                AffectedTempIds = c.Operations.Select(o => o.TempId).ToList(),
                Recommendation = c.Recommendation,
                CanAutoResolve = c.CanAutoReorder
            }).ToList(),
            ReorderedOperations = sequenceCheck.ReorderedOperations,
            Message = sequenceCheck.HasSequenceConflicts
                ? (sequenceCheck.CanAutoResolve ? "Sequence conflicts detected but can be auto-resolved" : "Sequence conflicts require manual ordering")
                : "Sequence is valid"
        };
    }

    public async Task<ConflictAnalysisResponse> GetConflictAnalysisAsync(ConflictAnalysisRequest request)
    {
        var startDate = request.StartDate ?? DateTime.UtcNow.AddDays(-30);
        var endDate = request.EndDate ?? DateTime.UtcNow;

        var analysis = await _conflictResolutionService.AnalyzeConflictsAsync(request.SocietyId, startDate, endDate);

        var response = new ConflictAnalysisResponse
        {
            StartDate = startDate,
            EndDate = endDate,
            TotalConflicts = analysis.TotalConflicts,
            ResolvedConflicts = analysis.ResolvedConflicts,
            PendingConflicts = analysis.PendingConflicts,
            ResolutionRate = analysis.TotalConflicts > 0
                ? Math.Round(analysis.ResolvedConflicts * 100m / analysis.TotalConflicts, 1)
                : 100m,
            AverageResolutionTimeHours = Math.Round(analysis.AverageResolutionTimeHours, 1),
            ByConflictType = analysis.ByType,
            ByEntityType = analysis.ByEntityType,
            ByResolutionStrategy = analysis.ByResolution
        };

        if (request.IncludeTrends)
        {
            response.DailyTrend = analysis.DailyTrend.Select(d => new ConflictTrendItem
            {
                Date = d.Date,
                TotalConflicts = d.Count,
                Resolved = 0, // Would need additional query
                Pending = 0
            }).ToList();
        }

        if (request.IncludePatterns)
        {
            var patterns = await _conflictResolutionService.GetConflictPatternsAsync(request.SocietyId, 30);
            response.Patterns = patterns.Select(p => new ConflictPattern
            {
                PatternType = p.PatternType,
                Description = p.Description,
                Occurrences = p.Count,
                Severity = p.Count > 20 ? "High" : p.Count > 5 ? "Medium" : "Low",
                Recommendation = p.Recommendation
            }).ToList();

            // Generate recommendations based on patterns
            response.Recommendations = GenerateRecommendations(patterns, analysis);
        }

        return response;
    }

    private static List<string> GenerateRecommendations(List<ConflictPatternInfo> patterns, ConflictAnalysisReport analysis)
    {
        var recommendations = new List<string>();

        if (analysis.PendingConflicts > 10)
        {
            recommendations.Add("Consider batch-resolving pending conflicts to reduce backlog");
        }

        if (analysis.AverageResolutionTimeHours > 24)
        {
            recommendations.Add("Conflict resolution time is high. Consider enabling auto-resolution for common conflict types");
        }

        foreach (var pattern in patterns.Take(3))
        {
            recommendations.Add(pattern.Recommendation);
        }

        if (analysis.ByType.TryGetValue("VersionMismatch", out var versionMismatchCount) && versionMismatchCount > analysis.TotalConflicts * 0.5)
        {
            recommendations.Add("High rate of version mismatches suggests sync frequency should be increased");
        }

        return recommendations;
    }

    public async Task<MergePreviewResponse> GetMergePreviewAsync(MergePreviewRequest request)
    {
        if (!Enum.TryParse<ConflictResolutionStrategy>(request.Strategy, out var strategy))
        {
            strategy = ConflictResolutionStrategy.FieldLevelMerge;
        }

        var mergeResult = await _conflictResolutionService.MergeDataAsync(
            request.EntityType, request.ClientData, request.ServerData, strategy);

        return new MergePreviewResponse
        {
            Strategy = strategy.ToString(),
            MergedData = mergeResult.MergedData,
            FieldsFromClient = mergeResult.ChangesApplied,
            FieldsFromServer = GetServerFields(request.ServerData, mergeResult.ChangesApplied),
            ConflictingFields = mergeResult.ConflictingFields?.Select(f => new ConflictFieldInfo
            {
                FieldName = f.FieldName,
                ClientValue = f.ClientValue,
                ServerValue = f.ServerValue,
                SuggestedResolution = f.Resolution ?? "ClientWins"
            }).ToList() ?? [],
            RequiresManualReview = mergeResult.RequiresManualReview
        };
    }

    private static List<string> GetServerFields(object serverData, List<string> clientFields)
    {
        var allFields = GetAllFieldNames(serverData);
        return allFields.Except(clientFields).ToList();
    }

    private static List<string> GetAllFieldNames(object data)
    {
        var json = JsonSerializer.Serialize(data);
        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
        return dict?.Keys.ToList() ?? [];
    }

    public async Task<IdempotencyCheckResponse> CheckIdempotencyAsync(IdempotencyCheckRequest request)
    {
        var result = await _conflictResolutionService.CheckIdempotencyAsync(request.IdempotencyKey, request.EntityType);

        return new IdempotencyCheckResponse
        {
            AlreadyProcessed = result.IsIdempotent,
            ExistingEntityId = result.ExistingEntityId,
            ProcessedAt = result.ProcessedAt,
            Message = result.Message
        };
    }

    #endregion

    #region Sync History

    public async Task<SyncSessionListResponse> GetSyncSessionsAsync(SyncSessionQuery query)
    {
        var queryable = _context.OfflineSyncSessions
            .Include(s => s.User)
            .AsQueryable();

        if (query.DeviceId.HasValue)
            queryable = queryable.Where(s => s.DeviceId == query.DeviceId);

        if (query.UserId.HasValue)
            queryable = queryable.Where(s => s.UserId == query.UserId);

        if (query.SocietyId.HasValue)
            queryable = queryable.Where(s => s.SocietyId == query.SocietyId);

        if (!string.IsNullOrEmpty(query.Status))
            queryable = queryable.Where(s => s.Status == query.Status);

        if (query.StartDate.HasValue)
            queryable = queryable.Where(s => s.CreatedAt >= query.StartDate);

        if (query.EndDate.HasValue)
            queryable = queryable.Where(s => s.CreatedAt <= query.EndDate);

        var totalCount = await queryable.CountAsync();

        var sessions = await queryable
            .OrderByDescending(s => s.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(s => new SyncSessionSummary
            {
                SessionId = s.SessionId,
                DeviceId = s.DeviceId,
                DeviceType = s.DeviceType,
                AppVersion = s.AppVersion,
                UserId = s.UserId,
                UserName = s.User != null ? s.User.FullName : null,
                Status = s.Status,
                TotalOperations = s.TotalOperations,
                SuccessfulOperations = s.SuccessfulOperations,
                FailedOperations = s.FailedOperations,
                DataSizeBytes = s.DataSizeBytes,
                DataSizeFormatted = FormatBytes(s.DataSizeBytes),
                ProcessingDurationMs = s.ProcessingDurationMs,
                CreatedAt = s.CreatedAt,
                ProcessingCompletedAt = s.ProcessingCompletedAt
            })
            .ToListAsync();

        var stats = new SyncStatistics
        {
            TotalSessions = totalCount,
            TotalOperations = await queryable.SumAsync(s => s.TotalOperations),
            SuccessfulOperations = await queryable.SumAsync(s => s.SuccessfulOperations),
            FailedOperations = await queryable.SumAsync(s => s.FailedOperations),
            TotalDataBytes = await queryable.SumAsync(s => s.DataSizeBytes),
            ActiveDevices = await _context.SyncDevices.Where(d => d.IsActive).CountAsync(),
            UnresolvedConflicts = await _context.SyncConflicts.Where(c => c.ResolvedAt == null).CountAsync()
        };

        stats.SuccessRate = stats.TotalOperations > 0
            ? Math.Round(stats.SuccessfulOperations * 100m / stats.TotalOperations, 1)
            : 0;

        return new SyncSessionListResponse
        {
            Sessions = sessions,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize),
            Statistics = stats
        };
    }

    public async Task<SyncSessionSummary?> GetSyncSessionByIdAsync(Guid sessionId)
    {
        return await _context.OfflineSyncSessions
            .Include(s => s.User)
            .Where(s => s.SessionId == sessionId)
            .Select(s => new SyncSessionSummary
            {
                SessionId = s.SessionId,
                DeviceId = s.DeviceId,
                DeviceType = s.DeviceType,
                AppVersion = s.AppVersion,
                UserId = s.UserId,
                UserName = s.User != null ? s.User.FullName : null,
                Status = s.Status,
                TotalOperations = s.TotalOperations,
                SuccessfulOperations = s.SuccessfulOperations,
                FailedOperations = s.FailedOperations,
                DataSizeBytes = s.DataSizeBytes,
                DataSizeFormatted = FormatBytes(s.DataSizeBytes),
                ProcessingDurationMs = s.ProcessingDurationMs,
                CreatedAt = s.CreatedAt,
                ProcessingCompletedAt = s.ProcessingCompletedAt
            })
            .FirstOrDefaultAsync();
    }

    #endregion

    #region Helper Methods

    private async Task<SyncDevice> GetOrCreateDeviceAsync(string deviceIdentifier, string deviceType, Guid userId, Guid? societyId)
    {
        var device = await _context.SyncDevices
            .FirstOrDefaultAsync(d => d.DeviceIdentifier == deviceIdentifier && d.UserId == userId);

        if (device != null)
        {
            device.UpdatedAt = DateTime.UtcNow;
            if (societyId.HasValue) device.SocietyId = societyId;
            return device;
        }

        device = new SyncDevice
        {
            DeviceId = Guid.NewGuid(),
            UserId = userId,
            SocietyId = societyId,
            DeviceIdentifier = deviceIdentifier,
            DeviceType = deviceType,
            IsActive = true,
            RegisteredAt = DateTime.UtcNow
        };

        _context.SyncDevices.Add(device);
        await _context.SaveChangesAsync();

        return device;
    }

    private async Task<bool> IsDuplicateOperationAsync(string? payloadHash, string entityType)
    {
        if (string.IsNullOrEmpty(payloadHash)) return false;

        return await _context.OfflineSyncOperations
            .Where(o => o.PayloadHash == payloadHash && o.EntityType == entityType && o.Status == "Success")
            .Where(o => o.CreatedAt > DateTime.UtcNow.AddHours(-24))
            .AnyAsync();
    }

    private async Task<string> GenerateVisitorPassNumberAsync(Guid societyId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sequence = await _context.VisitorPassSequences
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.SequenceDate == today);

        if (sequence == null)
        {
            sequence = new VisitorPassSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceDate = today,
                LastSequence = 0,
                Prefix = "V"
            };
            _context.VisitorPassSequences.Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        return $"V{today:yyyyMMdd}{sequence.LastSequence:D4}";
    }

    private async Task<string> GenerateDeliveryTrackingNumberAsync(Guid societyId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sequence = await _context.DeliveryPassSequences
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.SequenceDate == today);

        if (sequence == null)
        {
            sequence = new DeliveryPassSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceDate = today,
                LastSequence = 0,
                Prefix = "D"
            };
            _context.DeliveryPassSequences.Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        return $"D{today:yyyyMMdd}{sequence.LastSequence:D4}";
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string GetExtension(string? contentType) => contentType?.ToLower() switch
    {
        "image/jpeg" or "image/jpg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        "application/pdf" => ".pdf",
        _ => ".jpg"
    };

    private static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    #endregion
}
