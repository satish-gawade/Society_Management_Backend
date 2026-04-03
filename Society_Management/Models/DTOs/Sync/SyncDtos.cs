using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Sync;

#region Sync Request DTOs

/// <summary>
/// Main sync request containing batched operations
/// </summary>
public class SyncBatchRequest
{
    /// <summary>
    /// Unique device identifier
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Device type: Android, iOS, Web
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string DeviceType { get; set; } = "Android";

    /// <summary>
    /// App version for compatibility
    /// </summary>
    [MaxLength(20)]
    public string? AppVersion { get; set; }

    /// <summary>
    /// Last successful sync timestamp (for delta sync)
    /// </summary>
    public DateTime? LastSyncTimestamp { get; set; }

    /// <summary>
    /// Society context (required for security personnel)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Batched operations to process
    /// </summary>
    [Required]
    public List<SyncOperation> Operations { get; set; } = [];

    /// <summary>
    /// Media files to upload (base64 encoded)
    /// </summary>
    public List<SyncMediaUpload>? MediaUploads { get; set; }

    /// <summary>
    /// Request changes from server since last sync
    /// </summary>
    public bool RequestServerChanges { get; set; } = false;

    /// <summary>
    /// Entity types to receive changes for
    /// </summary>
    public List<string>? RequestedEntityTypes { get; set; }
}

/// <summary>
/// Individual sync operation
/// </summary>
public class SyncOperation
{
    /// <summary>
    /// Temporary ID assigned by client
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempId { get; set; } = string.Empty;

    /// <summary>
    /// Entity type: Visitor, Delivery, Complaint, VisitorCheckout, DeliveryStatus
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Operation type: Create, Update, Delete
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string OperationType { get; set; } = "Create";

    /// <summary>
    /// Sequence number for ordering (client-side)
    /// </summary>
    public int SequenceNumber { get; set; }

    /// <summary>
    /// Timestamp when operation was performed offline
    /// </summary>
    [Required]
    public DateTime ClientTimestamp { get; set; }

    /// <summary>
    /// Server ID (for Update/Delete operations)
    /// </summary>
    public Guid? ServerId { get; set; }

    /// <summary>
    /// The entity data
    /// </summary>
    [Required]
    public object Data { get; set; } = new();

    /// <summary>
    /// Related media temp IDs
    /// </summary>
    public List<string>? MediaTempIds { get; set; }
}

/// <summary>
/// Media upload in sync batch
/// </summary>
public class SyncMediaUpload
{
    /// <summary>
    /// Temporary media ID
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempMediaId { get; set; } = string.Empty;

    /// <summary>
    /// Associated operation temp ID
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string OperationTempId { get; set; } = string.Empty;

    /// <summary>
    /// Media type: Photo, Document, Signature
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string MediaType { get; set; } = "Photo";

    /// <summary>
    /// Field name this media belongs to (e.g., PhotoUrl, SignatureUrl)
    /// </summary>
    [MaxLength(50)]
    public string? FieldName { get; set; }

    /// <summary>
    /// Original filename
    /// </summary>
    [MaxLength(255)]
    public string? FileName { get; set; }

    /// <summary>
    /// Content type (MIME)
    /// </summary>
    [MaxLength(100)]
    public string? ContentType { get; set; }

    /// <summary>
    /// Base64 encoded file content
    /// </summary>
    [Required]
    public string Base64Content { get; set; } = string.Empty;
}

#endregion

#region Sync Response DTOs

/// <summary>
/// Sync batch response with ID mappings
/// </summary>
public class SyncBatchResponse
{
    /// <summary>
    /// Sync session ID for tracking
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// Overall sync status
    /// </summary>
    public string Status { get; set; } = "Completed";

    /// <summary>
    /// Server timestamp for next delta sync
    /// </summary>
    public DateTime ServerTimestamp { get; set; }

    /// <summary>
    /// Total operations processed
    /// </summary>
    public int TotalOperations { get; set; }

    /// <summary>
    /// Successful operations
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// Failed operations
    /// </summary>
    public int FailedCount { get; set; }

    /// <summary>
    /// Skipped (duplicate) operations
    /// </summary>
    public int SkippedCount { get; set; }

    /// <summary>
    /// Conflict count
    /// </summary>
    public int ConflictCount { get; set; }

    /// <summary>
    /// Processing duration in milliseconds
    /// </summary>
    public long ProcessingDurationMs { get; set; }

    /// <summary>
    /// ID mapping: TempId -> ServerId
    /// </summary>
    public Dictionary<string, SyncIdMapping> IdMappings { get; set; } = [];

    /// <summary>
    /// Media URL mappings: TempMediaId -> ServerUrl
    /// </summary>
    public Dictionary<string, SyncMediaMapping> MediaMappings { get; set; } = [];

    /// <summary>
    /// Individual operation results
    /// </summary>
    public List<SyncOperationResult> OperationResults { get; set; } = [];

    /// <summary>
    /// Conflicts that need resolution
    /// </summary>
    public List<SyncConflictInfo>? Conflicts { get; set; }

    /// <summary>
    /// Server changes since last sync (if requested)
    /// </summary>
    public SyncServerChanges? ServerChanges { get; set; }

    /// <summary>
    /// Error message if sync failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// ID mapping result
/// </summary>
public class SyncIdMapping
{
    public string TempId { get; set; } = string.Empty;
    public Guid ServerId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string Status { get; set; } = "Success";
}

/// <summary>
/// Media mapping result
/// </summary>
public class SyncMediaMapping
{
    public string TempMediaId { get; set; } = string.Empty;
    public string? ServerUrl { get; set; }
    public string Status { get; set; } = "Success";
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Individual operation result
/// </summary>
public class SyncOperationResult
{
    public string TempId { get; set; } = string.Empty;
    public Guid? ServerId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string Status { get; set; } = "Success";
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int ProcessingDurationMs { get; set; }
}

/// <summary>
/// Conflict information for client resolution
/// </summary>
public class SyncConflictInfo
{
    public Guid ConflictId { get; set; }
    public string TempId { get; set; } = string.Empty;
    public Guid? ServerId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string ConflictType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public object? ClientData { get; set; }
    public object? ServerData { get; set; }
    public List<string> SuggestedResolutions { get; set; } = [];
}

/// <summary>
/// Server changes for delta sync
/// </summary>
public class SyncServerChanges
{
    public DateTime SinceTimestamp { get; set; }
    public DateTime UntilTimestamp { get; set; }
    public int TotalChanges { get; set; }
    public List<SyncEntityChange> Changes { get; set; } = [];
    public bool HasMore { get; set; } = false;
    public string? ContinuationToken { get; set; }
}

/// <summary>
/// Individual server entity change
/// </summary>
public class SyncEntityChange
{
    public Guid EntityId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty; // Created, Updated, Deleted
    public DateTime ChangedAt { get; set; }
    public object? Data { get; set; }
}

#endregion

#region Entity-Specific Sync DTOs

/// <summary>
/// Visitor entry for offline sync
/// </summary>
public class SyncVisitorEntry
{
    public Guid? UnitId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Mobile { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Purpose { get; set; } = "Guest";

    [MaxLength(500)]
    public string? PurposeDetails { get; set; }

    [MaxLength(200)]
    public string? CompanyName { get; set; }

    public int NumberOfVisitors { get; set; } = 1;

    public bool HasVehicle { get; set; } = false;

    [MaxLength(30)]
    public string? VehicleType { get; set; }

    [MaxLength(30)]
    public string? VehicleNumber { get; set; }

    public bool CarryingItems { get; set; } = false;

    [MaxLength(500)]
    public string? ItemsDescription { get; set; }

    [MaxLength(30)]
    public string? IdProofType { get; set; }

    [MaxLength(50)]
    public string? IdProofNumber { get; set; }

    public DateTime EntryTime { get; set; }

    [MaxLength(50)]
    public string? EntryGate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Temp ID for visitor photo
    /// </summary>
    public string? PhotoTempId { get; set; }
}

/// <summary>
/// Visitor checkout for offline sync
/// </summary>
public class SyncVisitorCheckout
{
    [Required]
    public Guid VisitorId { get; set; }

    [Required]
    public DateTime ExitTime { get; set; }

    [MaxLength(50)]
    public string? ExitGate { get; set; }

    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }
}

/// <summary>
/// Delivery entry for offline sync
/// </summary>
public class SyncDeliveryEntry
{
    [Required]
    public Guid UnitId { get; set; }

    [Required]
    [MaxLength(200)]
    public string CourierCompany { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? CourierPersonName { get; set; }

    [MaxLength(30)]
    public string? CourierMobile { get; set; }

    [MaxLength(100)]
    public string? AwbNumber { get; set; }

    [MaxLength(50)]
    public string DeliveryType { get; set; } = "Parcel";

    [MaxLength(500)]
    public string? PackageDescription { get; set; }

    public int PackageCount { get; set; } = 1;

    [MaxLength(30)]
    public string? PackageSize { get; set; }

    public bool IsCod { get; set; } = false;

    public decimal? CodAmount { get; set; }

    [MaxLength(30)]
    public string? VehicleType { get; set; }

    [MaxLength(30)]
    public string? VehicleNumber { get; set; }

    public DateTime EntryTime { get; set; }

    [MaxLength(50)]
    public string? EntryGate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Temp ID for package photo
    /// </summary>
    public string? PackagePhotoTempId { get; set; }

    /// <summary>
    /// Temp ID for courier photo
    /// </summary>
    public string? CourierPhotoTempId { get; set; }
}

/// <summary>
/// Delivery status update for offline sync
/// </summary>
public class SyncDeliveryStatusUpdate
{
    [Required]
    public Guid DeliveryId { get; set; }

    [Required]
    [MaxLength(30)]
    public string NewStatus { get; set; } = string.Empty;

    public DateTime? ExitTime { get; set; }

    [MaxLength(50)]
    public string? ExitGate { get; set; }

    [MaxLength(50)]
    public string? CollectedBy { get; set; }

    [MaxLength(150)]
    public string? CollectorName { get; set; }

    [MaxLength(30)]
    public string? CollectorMobile { get; set; }

    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Temp ID for collection proof
    /// </summary>
    public string? CollectionProofTempId { get; set; }
}

/// <summary>
/// Complaint entry for offline sync (security can raise facility issues)
/// </summary>
public class SyncComplaintEntry
{
    public Guid? CategoryId { get; set; }

    public Guid? BuildingId { get; set; }

    [MaxLength(500)]
    public string? Location { get; set; }

    [Required]
    [MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Urgency { get; set; } = "Medium";

    /// <summary>
    /// Temp IDs for complaint photos
    /// </summary>
    public List<string>? PhotoTempIds { get; set; }
}

#endregion

#region Device Registration DTOs

/// <summary>
/// Device registration request
/// </summary>
public class RegisterDeviceRequest
{
    [Required]
    [MaxLength(200)]
    public string DeviceIdentifier { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string DeviceType { get; set; } = "Android";

    [MaxLength(100)]
    public string? DeviceName { get; set; }

    [MaxLength(50)]
    public string? OsVersion { get; set; }

    [MaxLength(20)]
    public string? AppVersion { get; set; }

    [MaxLength(500)]
    public string? PushToken { get; set; }

    public Guid? SocietyId { get; set; }
}

/// <summary>
/// Device registration response
/// </summary>
public class RegisterDeviceResponse
{
    public Guid DeviceId { get; set; }
    public string DeviceIdentifier { get; set; } = string.Empty;
    public bool IsNewDevice { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Sync status check response
/// </summary>
public class SyncStatusResponse
{
    public Guid DeviceId { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public int PendingServerChanges { get; set; }
    public bool RequiresFullSync { get; set; }
    public string? RequiresFullSyncReason { get; set; }
    public DateTime ServerTime { get; set; }
    public List<string> SupportedEntityTypes { get; set; } = [];
    public string MinAppVersion { get; set; } = string.Empty;
    public bool AppUpdateRequired { get; set; } = false;
}

#endregion

#region Conflict Resolution DTOs

/// <summary>
/// Conflict resolution request
/// </summary>
public class ResolveConflictRequest
{
    [Required]
    public Guid ConflictId { get; set; }

    /// <summary>
    /// Resolution: ClientWins, ServerWins, Merged
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Resolution { get; set; } = "ServerWins";

    /// <summary>
    /// Merged data (if resolution is Merged)
    /// </summary>
    public object? MergedData { get; set; }
}

/// <summary>
/// Conflict resolution response
/// </summary>
public class ResolveConflictResponse
{
    public Guid ConflictId { get; set; }
    public string Status { get; set; } = "Resolved";
    public Guid? EntityId { get; set; }
    public string? ErrorMessage { get; set; }
}

#endregion

#region Sync History DTOs

/// <summary>
/// Sync session query
/// </summary>
public class SyncSessionQuery
{
    public Guid? DeviceId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Sync session summary
/// </summary>
public class SyncSessionSummary
{
    public Guid SessionId { get; set; }
    public Guid DeviceId { get; set; }
    public string DeviceType { get; set; } = string.Empty;
    public string? AppVersion { get; set; }
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalOperations { get; set; }
    public int SuccessfulOperations { get; set; }
    public int FailedOperations { get; set; }
    public long DataSizeBytes { get; set; }
    public string DataSizeFormatted { get; set; } = string.Empty;
    public long? ProcessingDurationMs { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessingCompletedAt { get; set; }
}

/// <summary>
/// Sync sessions list response
/// </summary>
public class SyncSessionListResponse
{
    public List<SyncSessionSummary> Sessions { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public SyncStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Overall sync statistics
/// </summary>
public class SyncStatistics
{
    public int TotalSessions { get; set; }
    public int TotalOperations { get; set; }
    public int SuccessfulOperations { get; set; }
    public int FailedOperations { get; set; }
    public decimal SuccessRate { get; set; }
    public long TotalDataBytes { get; set; }
    public int ActiveDevices { get; set; }
    public int UnresolvedConflicts { get; set; }
}

#endregion

#region Enhanced Conflict Resolution DTOs

/// <summary>
/// Extended conflict information with detailed analysis
/// </summary>
public class ExtendedConflictInfo : SyncConflictInfo
{
    /// <summary>
    /// Fields that are in conflict
    /// </summary>
    public List<ConflictFieldInfo> ConflictingFields { get; set; } = [];

    /// <summary>
    /// Recommended resolution strategy
    /// </summary>
    public string RecommendedStrategy { get; set; } = "FieldLevelMerge";

    /// <summary>
    /// Preview of merged result using recommended strategy
    /// </summary>
    public object? MergePreview { get; set; }

    /// <summary>
    /// When the conflict occurred
    /// </summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>
    /// Session info where conflict occurred
    /// </summary>
    public ConflictSessionInfo? Session { get; set; }
}

/// <summary>
/// Individual field conflict information
/// </summary>
public class ConflictFieldInfo
{
    public string FieldName { get; set; } = string.Empty;
    public string? ClientValue { get; set; }
    public string? ServerValue { get; set; }
    public string FieldType { get; set; } = "string";
    public string Authority { get; set; } = "None"; // Server, Client, None
    public string SuggestedResolution { get; set; } = "ClientWins";
}

/// <summary>
/// Session info for conflict context
/// </summary>
public class ConflictSessionInfo
{
    public Guid SessionId { get; set; }
    public string DeviceType { get; set; } = string.Empty;
    public string? AppVersion { get; set; }
    public DateTime SyncedAt { get; set; }
}

/// <summary>
/// Request to resolve conflict with specific strategy
/// </summary>
public class ResolveConflictWithStrategyRequest
{
    [Required]
    public Guid ConflictId { get; set; }

    /// <summary>
    /// Resolution strategy: LastWriteWins, ClientWins, ServerWins, FieldLevelMerge, ManualReview
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Strategy { get; set; } = "FieldLevelMerge";

    /// <summary>
    /// Manually merged data (required if Strategy is ManualReview)
    /// </summary>
    public object? MergedData { get; set; }

    /// <summary>
    /// Per-field resolutions (for granular control)
    /// </summary>
    public List<FieldResolutionChoice>? FieldResolutions { get; set; }
}

/// <summary>
/// Individual field resolution choice
/// </summary>
public class FieldResolutionChoice
{
    public string FieldName { get; set; } = string.Empty;
    /// <summary>
    /// UseClient, UseServer, CustomValue
    /// </summary>
    public string Choice { get; set; } = "UseClient";
    public object? CustomValue { get; set; }
}

/// <summary>
/// Batch conflict resolution request
/// </summary>
public class BatchResolveConflictsRequest
{
    [Required]
    public List<ConflictResolutionItem> Resolutions { get; set; } = [];

    /// <summary>
    /// Apply same strategy to all conflicts
    /// </summary>
    public bool ApplyUniformStrategy { get; set; }

    /// <summary>
    /// Strategy to apply if ApplyUniformStrategy is true
    /// </summary>
    public string? UniformStrategy { get; set; }
}

/// <summary>
/// Individual conflict resolution item
/// </summary>
public class ConflictResolutionItem
{
    public Guid ConflictId { get; set; }
    public string Strategy { get; set; } = "FieldLevelMerge";
    public object? MergedData { get; set; }
}

/// <summary>
/// Batch resolution response
/// </summary>
public class BatchResolveConflictsResponse
{
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<ResolveConflictResponse> Results { get; set; } = [];
    public DateTime ProcessedAt { get; set; }
}

/// <summary>
/// Request to check for duplicates
/// </summary>
public class DuplicateCheckRequest
{
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    [Required]
    public object Data { get; set; } = new();

    /// <summary>
    /// Check duplicates since this time (default: 24 hours ago)
    /// </summary>
    public DateTime? Since { get; set; }
}

/// <summary>
/// Duplicate check response
/// </summary>
public class DuplicateCheckResponse
{
    public bool IsDuplicate { get; set; }
    public bool IsPotentialDuplicate { get; set; }
    public string? DuplicateType { get; set; }
    public decimal Confidence { get; set; }
    public Guid? ExistingEntityId { get; set; }
    public DateTime? ExistingEntityTimestamp { get; set; }
    public List<string> MatchedFields { get; set; } = [];
    public string RecommendedAction { get; set; } = "Proceed";
    public List<PotentialDuplicateInfo>? PotentialMatches { get; set; }
}

/// <summary>
/// Potential duplicate entity information
/// </summary>
public class PotentialDuplicateInfo
{
    public Guid EntityId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
    public List<string> MatchedFields { get; set; } = [];
    public string Summary { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Sequence validation request
/// </summary>
public class SequenceValidationRequest
{
    [Required]
    public List<SyncOperation> Operations { get; set; } = [];
}

/// <summary>
/// Sequence validation response
/// </summary>
public class SequenceValidationResponse
{
    public bool IsValid { get; set; }
    public bool HasSequenceConflicts { get; set; }
    public bool CanAutoReorder { get; set; }
    public List<SequenceIssue> Issues { get; set; } = [];
    public List<SyncOperation>? ReorderedOperations { get; set; }
    public string? Message { get; set; }
}

/// <summary>
/// Sequence issue information
/// </summary>
public class SequenceIssue
{
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> AffectedTempIds { get; set; } = [];
    public string Recommendation { get; set; } = string.Empty;
    public bool CanAutoResolve { get; set; }
}

/// <summary>
/// Conflict analysis request
/// </summary>
public class ConflictAnalysisRequest
{
    public Guid? SocietyId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IncludePatterns { get; set; } = true;
    public bool IncludeTrends { get; set; } = true;
}

/// <summary>
/// Conflict analysis response
/// </summary>
public class ConflictAnalysisResponse
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalConflicts { get; set; }
    public int ResolvedConflicts { get; set; }
    public int PendingConflicts { get; set; }
    public decimal ResolutionRate { get; set; }
    public double AverageResolutionTimeHours { get; set; }
    public Dictionary<string, int> ByConflictType { get; set; } = [];
    public Dictionary<string, int> ByEntityType { get; set; } = [];
    public Dictionary<string, int> ByResolutionStrategy { get; set; } = [];
    public List<ConflictTrendItem>? DailyTrend { get; set; }
    public List<ConflictPattern>? Patterns { get; set; }
    public List<string> Recommendations { get; set; } = [];
}

/// <summary>
/// Daily conflict trend
/// </summary>
public class ConflictTrendItem
{
    public DateTime Date { get; set; }
    public int TotalConflicts { get; set; }
    public int Resolved { get; set; }
    public int Pending { get; set; }
}

/// <summary>
/// Conflict pattern information
/// </summary>
public class ConflictPattern
{
    public string PatternType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Occurrences { get; set; }
    public string Severity { get; set; } = "Low"; // Low, Medium, High
    public string Recommendation { get; set; } = string.Empty;
}

/// <summary>
/// Idempotency check request
/// </summary>
public class IdempotencyCheckRequest
{
    [Required]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;
}

/// <summary>
/// Idempotency check response
/// </summary>
public class IdempotencyCheckResponse
{
    public bool AlreadyProcessed { get; set; }
    public Guid? ExistingEntityId { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? Message { get; set; }
}

/// <summary>
/// Merge preview request
/// </summary>
public class MergePreviewRequest
{
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    [Required]
    public object ClientData { get; set; } = new();

    [Required]
    public object ServerData { get; set; } = new();

    /// <summary>
    /// Strategy to preview: LastWriteWins, ClientWins, ServerWins, FieldLevelMerge
    /// </summary>
    public string Strategy { get; set; } = "FieldLevelMerge";
}

/// <summary>
/// Merge preview response
/// </summary>
public class MergePreviewResponse
{
    public string Strategy { get; set; } = string.Empty;
    public object? MergedData { get; set; }
    public List<string> FieldsFromClient { get; set; } = [];
    public List<string> FieldsFromServer { get; set; } = [];
    public List<ConflictFieldInfo> ConflictingFields { get; set; } = [];
    public bool RequiresManualReview { get; set; }
}

#endregion

#region Chunked Upload DTOs

/// <summary>
/// Request to initiate a chunked upload
/// </summary>
public class InitiateChunkedUploadRequest
{
    /// <summary>
    /// Unique device identifier
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Client-provided temporary media ID
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempMediaId { get; set; } = string.Empty;

    /// <summary>
    /// Original file name
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// MIME content type
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Media type: Photo, Video, Document, Signature
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string MediaType { get; set; } = "Photo";

    /// <summary>
    /// Total file size in bytes
    /// </summary>
    [Required]
    [Range(1, 524288000)] // Max 500MB
    public long TotalSizeBytes { get; set; }

    /// <summary>
    /// Chunk size in bytes (default: 1MB, max: 5MB)
    /// </summary>
    [Range(65536, 5242880)] // Min 64KB, Max 5MB
    public int ChunkSizeBytes { get; set; } = 1048576; // 1MB default

    /// <summary>
    /// SHA256 hash of the complete file (for integrity verification)
    /// </summary>
    [MaxLength(64)]
    public string? ExpectedFileHash { get; set; }

    /// <summary>
    /// Society context
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Entity type this media will belong to: Visitor, Delivery, Complaint
    /// </summary>
    [MaxLength(50)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Entity ID if associating with existing record
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Field name: PhotoUrl, PackagePhotoUrl, CourierPhotoUrl, SignatureUrl
    /// </summary>
    [MaxLength(50)]
    public string? FieldName { get; set; }
}

/// <summary>
/// Response after initiating a chunked upload
/// </summary>
public class InitiateChunkedUploadResponse
{
    /// <summary>
    /// Server-assigned upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Client temporary media ID
    /// </summary>
    public string TempMediaId { get; set; } = string.Empty;

    /// <summary>
    /// Total number of chunks expected
    /// </summary>
    public int TotalChunks { get; set; }

    /// <summary>
    /// Chunk size to use
    /// </summary>
    public int ChunkSizeBytes { get; set; }

    /// <summary>
    /// Upload expiry time
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Status of the upload
    /// </summary>
    public string Status { get; set; } = "Initialized";

    /// <summary>
    /// Message
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Request to upload a chunk
/// </summary>
public class UploadChunkRequest
{
    /// <summary>
    /// The upload ID from InitiateChunkedUpload
    /// </summary>
    [Required]
    public Guid UploadId { get; set; }

    /// <summary>
    /// Chunk number (1-based)
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int ChunkNumber { get; set; }

    /// <summary>
    /// MD5 hash of this chunk (for verification)
    /// </summary>
    [MaxLength(32)]
    public string? ChunkHash { get; set; }

    /// <summary>
    /// Base64-encoded chunk data
    /// </summary>
    [Required]
    public string ChunkData { get; set; } = string.Empty;

    /// <summary>
    /// Whether this is a retry
    /// </summary>
    public bool IsRetry { get; set; }
}

/// <summary>
/// Response after uploading a chunk
/// </summary>
public class UploadChunkResponse
{
    /// <summary>
    /// Upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Chunk number that was processed
    /// </summary>
    public int ChunkNumber { get; set; }

    /// <summary>
    /// Status: Received, Verified, Failed
    /// </summary>
    public string Status { get; set; } = "Received";

    /// <summary>
    /// Total chunks received so far
    /// </summary>
    public int ChunksReceived { get; set; }

    /// <summary>
    /// Total chunks expected
    /// </summary>
    public int TotalChunks { get; set; }

    /// <summary>
    /// Bytes uploaded so far
    /// </summary>
    public long BytesUploaded { get; set; }

    /// <summary>
    /// Total bytes expected
    /// </summary>
    public long TotalBytes { get; set; }

    /// <summary>
    /// Upload progress percentage
    /// </summary>
    public decimal ProgressPercent { get; set; }

    /// <summary>
    /// Whether all chunks are received
    /// </summary>
    public bool IsComplete { get; set; }

    /// <summary>
    /// Chunks that are still missing (if any)
    /// </summary>
    public List<int>? MissingChunks { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Request to complete/assemble a chunked upload
/// </summary>
public class CompleteChunkedUploadRequest
{
    /// <summary>
    /// The upload ID
    /// </summary>
    [Required]
    public Guid UploadId { get; set; }

    /// <summary>
    /// Final SHA256 hash for verification (optional, uses ExpectedFileHash if not provided)
    /// </summary>
    [MaxLength(64)]
    public string? FinalFileHash { get; set; }

    /// <summary>
    /// Whether to auto-associate with entity after completion
    /// </summary>
    public bool AutoAssociate { get; set; } = true;
}

/// <summary>
/// Response after completing a chunked upload
/// </summary>
public class CompleteChunkedUploadResponse
{
    /// <summary>
    /// Upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Client temporary media ID
    /// </summary>
    public string TempMediaId { get; set; } = string.Empty;

    /// <summary>
    /// Final server URL of the uploaded file
    /// </summary>
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Status: Completed, Failed, HashMismatch
    /// </summary>
    public string Status { get; set; } = "Completed";

    /// <summary>
    /// Computed file hash
    /// </summary>
    public string? FileHash { get; set; }

    /// <summary>
    /// Whether hash verification passed
    /// </summary>
    public bool HashVerified { get; set; }

    /// <summary>
    /// Total file size
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Whether the media was associated with an entity
    /// </summary>
    public bool IsAssociated { get; set; }

    /// <summary>
    /// Associated entity ID
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingDurationMs { get; set; }
}

/// <summary>
/// Request to get upload status
/// </summary>
public class GetUploadStatusRequest
{
    /// <summary>
    /// The upload ID
    /// </summary>
    [Required]
    public Guid UploadId { get; set; }
}

/// <summary>
/// Upload status response
/// </summary>
public class UploadStatusResponse
{
    /// <summary>
    /// Upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Client temporary media ID
    /// </summary>
    public string TempMediaId { get; set; } = string.Empty;

    /// <summary>
    /// Original file name
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Status: Initialized, InProgress, Completed, Failed, Expired, Cancelled
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Total file size
    /// </summary>
    public long TotalSizeBytes { get; set; }

    /// <summary>
    /// Bytes uploaded
    /// </summary>
    public long BytesUploaded { get; set; }

    /// <summary>
    /// Total chunks expected
    /// </summary>
    public int TotalChunks { get; set; }

    /// <summary>
    /// Chunks received
    /// </summary>
    public int ChunksReceived { get; set; }

    /// <summary>
    /// Upload progress percentage
    /// </summary>
    public decimal ProgressPercent { get; set; }

    /// <summary>
    /// Received chunk numbers
    /// </summary>
    public List<int> ReceivedChunks { get; set; } = [];

    /// <summary>
    /// Missing chunk numbers
    /// </summary>
    public List<int> MissingChunks { get; set; } = [];

    /// <summary>
    /// Final server URL (if completed)
    /// </summary>
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Upload expiry time
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Last activity timestamp
    /// </summary>
    public DateTime LastActivityAt { get; set; }

    /// <summary>
    /// When upload was initiated
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When upload was completed (if applicable)
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Request to cancel an upload
/// </summary>
public class CancelUploadRequest
{
    /// <summary>
    /// The upload ID
    /// </summary>
    [Required]
    public Guid UploadId { get; set; }

    /// <summary>
    /// Reason for cancellation
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }
}

/// <summary>
/// Cancel upload response
/// </summary>
public class CancelUploadResponse
{
    /// <summary>
    /// Upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Status: Cancelled, AlreadyCompleted, NotFound
    /// </summary>
    public string Status { get; set; } = "Cancelled";

    /// <summary>
    /// Message
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Request to associate uploaded media with an entity
/// </summary>
public class AssociateMediaRequest
{
    /// <summary>
    /// The upload ID
    /// </summary>
    [Required]
    public Guid UploadId { get; set; }

    /// <summary>
    /// Entity type: Visitor, Delivery, Complaint
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Entity ID to associate with
    /// </summary>
    [Required]
    public Guid EntityId { get; set; }

    /// <summary>
    /// Field name: PhotoUrl, PackagePhotoUrl, CourierPhotoUrl, SignatureUrl
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string FieldName { get; set; } = string.Empty;
}

/// <summary>
/// Associate media response
/// </summary>
public class AssociateMediaResponse
{
    /// <summary>
    /// Upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Association ID
    /// </summary>
    public Guid? AssociationId { get; set; }

    /// <summary>
    /// Status: Associated, UploadNotComplete, EntityNotFound, Failed
    /// </summary>
    public string Status { get; set; } = "Associated";

    /// <summary>
    /// Server URL of the media
    /// </summary>
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Entity type
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Entity ID
    /// </summary>
    public Guid EntityId { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Request to resume an incomplete upload
/// </summary>
public class ResumeUploadRequest
{
    /// <summary>
    /// The upload ID to resume
    /// </summary>
    [Required]
    public Guid UploadId { get; set; }
}

/// <summary>
/// Resume upload response
/// </summary>
public class ResumeUploadResponse
{
    /// <summary>
    /// Upload ID
    /// </summary>
    public Guid UploadId { get; set; }

    /// <summary>
    /// Status: Resumable, Completed, Expired, Failed
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Chunk size to use
    /// </summary>
    public int ChunkSizeBytes { get; set; }

    /// <summary>
    /// Total chunks
    /// </summary>
    public int TotalChunks { get; set; }

    /// <summary>
    /// Chunks that need to be uploaded
    /// </summary>
    public List<int> MissingChunks { get; set; } = [];

    /// <summary>
    /// Chunks already received
    /// </summary>
    public List<int> ReceivedChunks { get; set; } = [];

    /// <summary>
    /// New expiry time (extended)
    /// </summary>
    public DateTime NewExpiresAt { get; set; }

    /// <summary>
    /// Message
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Query active/recent uploads
/// </summary>
public class UploadListQuery
{
    /// <summary>
    /// Filter by device ID
    /// </summary>
    [MaxLength(200)]
    public string? DeviceId { get; set; }

    /// <summary>
    /// Filter by status
    /// </summary>
    [MaxLength(20)]
    public string? Status { get; set; }

    /// <summary>
    /// Filter by media type
    /// </summary>
    [MaxLength(30)]
    public string? MediaType { get; set; }

    /// <summary>
    /// Include only uploads since this time
    /// </summary>
    public DateTime? Since { get; set; }

    /// <summary>
    /// Page number
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size
    /// </summary>
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Upload list response
/// </summary>
public class UploadListResponse
{
    /// <summary>
    /// Uploads
    /// </summary>
    public List<UploadSummary> Uploads { get; set; } = [];

    /// <summary>
    /// Total count
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Page
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Page size
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Total pages
    /// </summary>
    public int TotalPages { get; set; }
}

/// <summary>
/// Upload summary for list
/// </summary>
public class UploadSummary
{
    public Guid UploadId { get; set; }
    public string TempMediaId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string MediaType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public long TotalSizeBytes { get; set; }
    public long BytesUploaded { get; set; }
    public decimal ProgressPercent { get; set; }
    public string? ServerUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

#endregion

#region Sync Retry & Error Handling DTOs

/// <summary>
/// Settings for sync retry policy
/// </summary>
public class SyncRetrySettings
{
    public int MaxRetryAttempts { get; set; } = 5;
    public int InitialRetryDelaySeconds { get; set; } = 30;
    public int MaxRetryDelaySeconds { get; set; } = 3600;
    public double RetryBackoffMultiplier { get; set; } = 2.0;
    public int RetryJitterPercent { get; set; } = 20;
    public bool DeadLetterAfterMaxRetries { get; set; } = true;
    public bool EnableServiceBusDeadLetter { get; set; } = false;
    public string ServiceBusConnectionString { get; set; } = string.Empty;
    public string DeadLetterQueueName { get; set; } = "sync-dead-letter";
    public string RetryQueueName { get; set; } = "sync-retry";
    public int ProcessingBatchSize { get; set; } = 50;
    public int RetryProcessingIntervalSeconds { get; set; } = 60;
    public int CleanupRetainDays { get; set; } = 30;
    public List<string> RetryableErrorCodes { get; set; } = [];
    public List<string> NonRetryableErrorCodes { get; set; } = [];
}

/// <summary>
/// Query for retry items
/// </summary>
public class RetryItemQuery
{
    public Guid? SocietyId { get; set; }
    public Guid? UserId { get; set; }
    public string? DeviceId { get; set; }
    public string? EntityType { get; set; }
    public string? ErrorCode { get; set; }
    public string? Status { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Retry item summary
/// </summary>
public class RetryItemSummary
{
    public Guid RetryId { get; set; }
    public Guid OriginalOperationId { get; set; }
    public string TempId { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime NextRetryAt { get; set; }
    public DateTime? LastRetryAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Retry item detail with history
/// </summary>
public class RetryItemDetail : RetryItemSummary
{
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public Guid? SocietyId { get; set; }
    public Guid? ServerId { get; set; }
    public object? Payload { get; set; }
    public string? ExceptionType { get; set; }
    public string? StackTrace { get; set; }
    public int Priority { get; set; }
    public Guid? ResultServerId { get; set; }
    public DateTime? SucceededAt { get; set; }
    public List<RetryAttemptInfo> RetryHistory { get; set; } = [];
}

/// <summary>
/// Information about a single retry attempt
/// </summary>
public class RetryAttemptInfo
{
    public int AttemptNumber { get; set; }
    public DateTime AttemptedAt { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public long DurationMs { get; set; }
}

/// <summary>
/// Response for retry item list
/// </summary>
public class RetryItemListResponse
{
    public List<RetryItemSummary> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public RetryQueueStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Retry queue statistics
/// </summary>
public class RetryQueueStatistics
{
    public int PendingCount { get; set; }
    public int ProcessingCount { get; set; }
    public int SucceededCount { get; set; }
    public int FailedCount { get; set; }
    public int DeadLetteredCount { get; set; }
    public DateTime? OldestPendingAt { get; set; }
    public DateTime? NextScheduledRetry { get; set; }
    public Dictionary<string, int> ByErrorCode { get; set; } = [];
    public Dictionary<string, int> ByEntityType { get; set; } = [];
}

/// <summary>
/// Request to manually retry failed items
/// </summary>
public class ManualRetryRequest
{
    /// <summary>
    /// Specific retry IDs to process
    /// </summary>
    public List<Guid>? RetryIds { get; set; }

    /// <summary>
    /// Retry all items matching filter
    /// </summary>
    public RetryItemFilter? Filter { get; set; }

    /// <summary>
    /// Reset retry count to zero
    /// </summary>
    public bool ResetRetryCount { get; set; }

    /// <summary>
    /// Process immediately (bypass scheduled time)
    /// </summary>
    public bool ProcessImmediately { get; set; } = true;
}

/// <summary>
/// Filter for bulk retry operations
/// </summary>
public class RetryItemFilter
{
    public Guid? SocietyId { get; set; }
    public string? DeviceId { get; set; }
    public string? EntityType { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
}

/// <summary>
/// Response for manual retry
/// </summary>
public class ManualRetryResponse
{
    public int TotalQueued { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<RetryResultItem> Results { get; set; } = [];
    public DateTime ProcessedAt { get; set; }
    public long ProcessingDurationMs { get; set; }
}

/// <summary>
/// Individual retry result
/// </summary>
public class RetryResultItem
{
    public Guid RetryId { get; set; }
    public string TempId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public Guid? ResultServerId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Query for dead-letter items
/// </summary>
public class DeadLetterQuery
{
    public Guid? SocietyId { get; set; }
    public string? EntityType { get; set; }
    public string? Reason { get; set; }
    public string? Status { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Dead-letter item summary
/// </summary>
public class DeadLetterItemSummary
{
    public Guid DeadLetterId { get; set; }
    public Guid OriginalOperationId { get; set; }
    public string TempId { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string LastErrorCode { get; set; } = string.Empty;
    public string? LastErrorMessage { get; set; }
    public int TotalRetries { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Dead-letter item detail
/// </summary>
public class DeadLetterItemDetail : DeadLetterItemSummary
{
    public Guid? RetryItemId { get; set; }
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public Guid? SocietyId { get; set; }
    public object? Payload { get; set; }
    public bool SentToServiceBus { get; set; }
    public string? ServiceBusMessageId { get; set; }
    public string? ReviewNotes { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public List<RetryAttemptInfo> RetryHistory { get; set; } = [];
}

/// <summary>
/// Dead-letter list response
/// </summary>
public class DeadLetterListResponse
{
    public List<DeadLetterItemSummary> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public DeadLetterStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Dead-letter statistics
/// </summary>
public class DeadLetterStatistics
{
    public int TotalCount { get; set; }
    public int PendingReviewCount { get; set; }
    public int RequeuedCount { get; set; }
    public int DiscardedCount { get; set; }
    public Dictionary<string, int> ByReason { get; set; } = [];
    public Dictionary<string, int> ByEntityType { get; set; } = [];
    public Dictionary<string, int> ByErrorCode { get; set; } = [];
}

/// <summary>
/// Request to requeue dead-letter items
/// </summary>
public class RequeueDeadLetterRequest
{
    /// <summary>
    /// Specific dead-letter IDs to requeue
    /// </summary>
    public List<Guid>? DeadLetterIds { get; set; }

    /// <summary>
    /// Reset retry count for requeued items
    /// </summary>
    public bool ResetRetryCount { get; set; } = true;

    /// <summary>
    /// New maximum retries (default uses config)
    /// </summary>
    public int? NewMaxRetries { get; set; }

    /// <summary>
    /// Process immediately after requeue
    /// </summary>
    public bool ProcessImmediately { get; set; }
}

/// <summary>
/// Response for requeue operation
/// </summary>
public class RequeueDeadLetterResponse
{
    public int TotalRequested { get; set; }
    public int RequeuedCount { get; set; }
    public int FailedCount { get; set; }
    public List<RequeueResultItem> Results { get; set; } = [];
    public DateTime ProcessedAt { get; set; }
}

/// <summary>
/// Individual requeue result
/// </summary>
public class RequeueResultItem
{
    public Guid DeadLetterId { get; set; }
    public Guid? NewRetryId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Request to discard dead-letter items
/// </summary>
public class DiscardDeadLetterRequest
{
    /// <summary>
    /// Dead-letter IDs to discard
    /// </summary>
    [Required]
    public List<Guid> DeadLetterIds { get; set; } = [];

    /// <summary>
    /// Reason for discarding
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Response for discard operation
/// </summary>
public class DiscardDeadLetterResponse
{
    public int TotalRequested { get; set; }
    public int DiscardedCount { get; set; }
    public int FailedCount { get; set; }
    public DateTime ProcessedAt { get; set; }
}

/// <summary>
/// Error statistics query
/// </summary>
public class ErrorStatisticsQuery
{
    public Guid? SocietyId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? EntityType { get; set; }
    public string? ErrorCode { get; set; }
    public bool IncludeHourly { get; set; }
}

/// <summary>
/// Error statistics response
/// </summary>
public class ErrorStatisticsResponse
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public Guid? SocietyId { get; set; }
    public int TotalErrors { get; set; }
    public int TotalRetried { get; set; }
    public int TotalSucceeded { get; set; }
    public int TotalDeadLettered { get; set; }
    public decimal SuccessRate { get; set; }
    public decimal AvgRetriesBeforeSuccess { get; set; }
    public Dictionary<string, ErrorCodeStats> ByErrorCode { get; set; } = [];
    public Dictionary<string, int> ByEntityType { get; set; } = [];
    public List<DailyErrorStats>? DailyTrend { get; set; }
    public List<HourlyErrorStats>? HourlyTrend { get; set; }
}

/// <summary>
/// Statistics for specific error code
/// </summary>
public class ErrorCodeStats
{
    public string ErrorCode { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int SucceededCount { get; set; }
    public int DeadLetteredCount { get; set; }
    public decimal SuccessRate { get; set; }
    public decimal AvgRetries { get; set; }
    public bool IsRetryable { get; set; }
}

/// <summary>
/// Daily error statistics
/// </summary>
public class DailyErrorStats
{
    public DateTime Date { get; set; }
    public int TotalErrors { get; set; }
    public int Retried { get; set; }
    public int Succeeded { get; set; }
    public int DeadLettered { get; set; }
}

/// <summary>
/// Hourly error statistics
/// </summary>
public class HourlyErrorStats
{
    public DateTime Hour { get; set; }
    public int TotalErrors { get; set; }
    public int Retried { get; set; }
    public int Succeeded { get; set; }
}

/// <summary>
/// Sync health check response
/// </summary>
public class SyncHealthResponse
{
    public bool IsHealthy { get; set; }
    public DateTime CheckedAt { get; set; }
    public RetryQueueHealth RetryQueue { get; set; } = new();
    public DeadLetterQueueHealth DeadLetterQueue { get; set; } = new();
    public ServiceBusHealth? ServiceBus { get; set; }
    public List<string> Warnings { get; set; } = [];
    public List<string> Errors { get; set; } = [];
}

/// <summary>
/// Retry queue health status
/// </summary>
public class RetryQueueHealth
{
    public bool IsHealthy { get; set; }
    public int PendingCount { get; set; }
    public int StuckCount { get; set; }
    public DateTime? OldestPending { get; set; }
    public double AvgProcessingTimeMs { get; set; }
    public double SuccessRateLast24h { get; set; }
}

/// <summary>
/// Dead-letter queue health status
/// </summary>
public class DeadLetterQueueHealth
{
    public bool IsHealthy { get; set; }
    public int TotalCount { get; set; }
    public int UnreviewedCount { get; set; }
    public DateTime? OldestUnreviewed { get; set; }
}

/// <summary>
/// Service Bus health status
/// </summary>
public class ServiceBusHealth
{
    public bool IsConnected { get; set; }
    public bool QueueExists { get; set; }
    public int PendingMessages { get; set; }
    public string? Error { get; set; }
}

#endregion
