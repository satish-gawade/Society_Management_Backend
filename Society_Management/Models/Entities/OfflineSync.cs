using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Tracks offline sync sessions and their status
/// </summary>
[Table("OfflineSyncSessions")]
public class OfflineSyncSession
{
    [Key]
    public Guid SessionId { get; set; }

    [Required]
    public Guid DeviceId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Device type: Android, iOS, Web
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string DeviceType { get; set; } = "Android";

    /// <summary>
    /// App version for compatibility checks
    /// </summary>
    [MaxLength(20)]
    public string? AppVersion { get; set; }

    /// <summary>
    /// Session status: Pending, Processing, Completed, PartiallyCompleted, Failed
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Total operations in this batch
    /// </summary>
    public int TotalOperations { get; set; }

    /// <summary>
    /// Successfully processed operations
    /// </summary>
    public int SuccessfulOperations { get; set; }

    /// <summary>
    /// Failed operations count
    /// </summary>
    public int FailedOperations { get; set; }

    /// <summary>
    /// Skipped (duplicate) operations
    /// </summary>
    public int SkippedOperations { get; set; }

    /// <summary>
    /// Total data size in bytes
    /// </summary>
    public long DataSizeBytes { get; set; }

    /// <summary>
    /// Processing start time
    /// </summary>
    public DateTime? ProcessingStartedAt { get; set; }

    /// <summary>
    /// Processing end time
    /// </summary>
    public DateTime? ProcessingCompletedAt { get; set; }

    /// <summary>
    /// Processing duration in milliseconds
    /// </summary>
    public long? ProcessingDurationMs { get; set; }

    /// <summary>
    /// Last sync timestamp from device (for delta sync)
    /// </summary>
    public DateTime? LastSyncTimestamp { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Client IP address
    /// </summary>
    [MaxLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// User agent string
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    public virtual ICollection<OfflineSyncOperation> Operations { get; set; } = [];
}

/// <summary>
/// Individual sync operation within a session
/// </summary>
[Table("OfflineSyncOperations")]
public class OfflineSyncOperation
{
    [Key]
    public Guid OperationId { get; set; }

    [Required]
    public Guid SessionId { get; set; }

    /// <summary>
    /// Temporary ID from client device
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempId { get; set; } = string.Empty;

    /// <summary>
    /// Server-assigned ID after processing
    /// </summary>
    public Guid? ServerId { get; set; }

    /// <summary>
    /// Entity type: Visitor, Delivery, Complaint, VisitorPhoto, DeliveryPhoto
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
    /// Operation status: Pending, Success, Failed, Skipped, Conflict
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Sequence number for ordering
    /// </summary>
    public int SequenceNumber { get; set; }

    /// <summary>
    /// Timestamp when operation was performed on device
    /// </summary>
    public DateTime ClientTimestamp { get; set; }

    /// <summary>
    /// The operation payload as JSON
    /// </summary>
    public string? Payload { get; set; }

    /// <summary>
    /// Hash of payload for duplicate detection
    /// </summary>
    [MaxLength(64)]
    public string? PayloadHash { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Error code for client handling
    /// </summary>
    [MaxLength(50)]
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Whether this was a retry of a previous operation
    /// </summary>
    public bool IsRetry { get; set; } = false;

    /// <summary>
    /// Original operation ID if this is a retry
    /// </summary>
    public Guid? OriginalOperationId { get; set; }

    /// <summary>
    /// Processing duration in milliseconds
    /// </summary>
    public int? ProcessingDurationMs { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }

    // Navigation properties
    [ForeignKey("SessionId")]
    public virtual OfflineSyncSession? Session { get; set; }
}

/// <summary>
/// Tracks pending media uploads for offline sync
/// </summary>
[Table("OfflineSyncMedia")]
public class OfflineSyncMedia
{
    [Key]
    public Guid MediaId { get; set; }

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public Guid OperationId { get; set; }

    /// <summary>
    /// Temporary media ID from client
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempMediaId { get; set; } = string.Empty;

    /// <summary>
    /// Server-assigned media URL after upload
    /// </summary>
    [MaxLength(1000)]
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Media type: Photo, Document, Signature
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string MediaType { get; set; } = "Photo";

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
    /// File size in bytes
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Base64 encoded content (for small files)
    /// </summary>
    public string? Base64Content { get; set; }

    /// <summary>
    /// Upload status: Pending, Uploaded, Failed
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Error message if upload failed
    /// </summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UploadedAt { get; set; }

    // Navigation properties
    [ForeignKey("SessionId")]
    public virtual OfflineSyncSession? Session { get; set; }

    [ForeignKey("OperationId")]
    public virtual OfflineSyncOperation? Operation { get; set; }
}

/// <summary>
/// Device registration for sync
/// </summary>
[Table("SyncDevices")]
public class SyncDevice
{
    [Key]
    public Guid DeviceId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Unique device identifier from client
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string DeviceIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// Device type: Android, iOS, Web
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string DeviceType { get; set; } = "Android";

    /// <summary>
    /// Device name/model
    /// </summary>
    [MaxLength(100)]
    public string? DeviceName { get; set; }

    /// <summary>
    /// OS version
    /// </summary>
    [MaxLength(50)]
    public string? OsVersion { get; set; }

    /// <summary>
    /// App version
    /// </summary>
    [MaxLength(20)]
    public string? AppVersion { get; set; }

    /// <summary>
    /// Push notification token
    /// </summary>
    [MaxLength(500)]
    public string? PushToken { get; set; }

    /// <summary>
    /// Last sync timestamp
    /// </summary>
    public DateTime? LastSyncAt { get; set; }

    /// <summary>
    /// Last successful sync session ID
    /// </summary>
    public Guid? LastSyncSessionId { get; set; }

    /// <summary>
    /// Total successful syncs
    /// </summary>
    public int TotalSyncs { get; set; } = 0;

    /// <summary>
    /// Device is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}

/// <summary>
/// Conflict resolution log
/// </summary>
[Table("SyncConflicts")]
public class SyncConflict
{
    [Key]
    public Guid ConflictId { get; set; }

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public Guid OperationId { get; set; }

    /// <summary>
    /// Entity type involved in conflict
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Server entity ID
    /// </summary>
    public Guid? ServerEntityId { get; set; }

    /// <summary>
    /// Conflict type: VersionMismatch, AlreadyExists, DeletedOnServer, ModifiedOnServer
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ConflictType { get; set; } = string.Empty;

    /// <summary>
    /// Client data (JSON)
    /// </summary>
    public string? ClientData { get; set; }

    /// <summary>
    /// Server data (JSON)
    /// </summary>
    public string? ServerData { get; set; }

    /// <summary>
    /// Resolution strategy: ClientWins, ServerWins, Merged, Manual
    /// </summary>
    [MaxLength(30)]
    public string? Resolution { get; set; }

    /// <summary>
    /// Merged/resolved data (JSON)
    /// </summary>
    public string? ResolvedData { get; set; }

    /// <summary>
    /// User who resolved (if manual)
    /// </summary>
    public Guid? ResolvedBy { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    // Navigation properties
    [ForeignKey("SessionId")]
    public virtual OfflineSyncSession? Session { get; set; }

    [ForeignKey("OperationId")]
    public virtual OfflineSyncOperation? Operation { get; set; }
}

/// <summary>
/// Tracks chunked file uploads for large media files
/// </summary>
[Table("ChunkedUploads")]
public class ChunkedUpload
{
    [Key]
    public Guid UploadId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Device identifier for tracking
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
    public long TotalSizeBytes { get; set; }

    /// <summary>
    /// Chunk size in bytes
    /// </summary>
    [Required]
    public int ChunkSizeBytes { get; set; }

    /// <summary>
    /// Total number of chunks expected
    /// </summary>
    [Required]
    public int TotalChunks { get; set; }

    /// <summary>
    /// Number of chunks received
    /// </summary>
    public int ChunksReceived { get; set; }

    /// <summary>
    /// Bytes uploaded so far
    /// </summary>
    public long BytesUploaded { get; set; }

    /// <summary>
    /// Upload status: Initialized, InProgress, Completed, Failed, Expired, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Initialized";

    /// <summary>
    /// Final server URL after assembly
    /// </summary>
    [MaxLength(1000)]
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Blob container name
    /// </summary>
    [MaxLength(100)]
    public string? ContainerName { get; set; }

    /// <summary>
    /// Blob path for the final file
    /// </summary>
    [MaxLength(500)]
    public string? BlobPath { get; set; }

    /// <summary>
    /// Hash of the complete file (for integrity verification)
    /// </summary>
    [MaxLength(64)]
    public string? FileHash { get; set; }

    /// <summary>
    /// Client-provided hash for verification
    /// </summary>
    [MaxLength(64)]
    public string? ExpectedFileHash { get; set; }

    /// <summary>
    /// Entity type this media belongs to: Visitor, Delivery, Complaint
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

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Client IP address
    /// </summary>
    [MaxLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// Upload expiry time (for cleanup)
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Last activity timestamp
    /// </summary>
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    public virtual ICollection<ChunkedUploadPart> Parts { get; set; } = [];
}

/// <summary>
/// Individual chunk/part of a chunked upload
/// </summary>
[Table("ChunkedUploadParts")]
public class ChunkedUploadPart
{
    [Key]
    public Guid PartId { get; set; }

    [Required]
    public Guid UploadId { get; set; }

    /// <summary>
    /// Part/chunk number (1-based)
    /// </summary>
    [Required]
    public int PartNumber { get; set; }

    /// <summary>
    /// Size of this chunk in bytes
    /// </summary>
    [Required]
    public int SizeBytes { get; set; }

    /// <summary>
    /// Byte offset in the complete file
    /// </summary>
    [Required]
    public long Offset { get; set; }

    /// <summary>
    /// MD5 hash of this chunk (for verification)
    /// </summary>
    [MaxLength(32)]
    public string? ChunkHash { get; set; }

    /// <summary>
    /// Temporary storage path for the chunk
    /// </summary>
    [MaxLength(500)]
    public string? TempBlobPath { get; set; }

    /// <summary>
    /// Part status: Pending, Received, Verified, Failed
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Error message if verification failed
    /// </summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    public DateTime? ReceivedAt { get; set; }

    // Navigation properties
    [ForeignKey("UploadId")]
    public virtual ChunkedUpload? Upload { get; set; }
}

/// <summary>
/// Association record for linking uploaded media to entities
/// </summary>
[Table("MediaAssociations")]
public class MediaAssociation
{
    [Key]
    public Guid AssociationId { get; set; }

    /// <summary>
    /// The upload that created this media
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
    /// The entity ID this media is associated with
    /// </summary>
    [Required]
    public Guid EntityId { get; set; }

    /// <summary>
    /// Field name on the entity: PhotoUrl, PackagePhotoUrl, etc.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string FieldName { get; set; } = string.Empty;

    /// <summary>
    /// The server URL of the uploaded media
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string ServerUrl { get; set; } = string.Empty;

    /// <summary>
    /// Whether the association has been applied to the entity
    /// </summary>
    public bool IsApplied { get; set; }

    /// <summary>
    /// User who performed the association
    /// </summary>
    [Required]
    public Guid AssociatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AppliedAt { get; set; }

    // Navigation properties
    [ForeignKey("UploadId")]
    public virtual ChunkedUpload? Upload { get; set; }
}

/// <summary>
/// Tracks failed sync operations for retry processing
/// </summary>
[Table("SyncRetryQueue")]
public class SyncRetryItem
{
    [Key]
    public Guid RetryId { get; set; }

    [Required]
    public Guid OriginalOperationId { get; set; }

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Device identifier for tracking
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Entity type: Visitor, Delivery, Complaint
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
    /// Original temp ID from client
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempId { get; set; } = string.Empty;

    /// <summary>
    /// Server ID if known
    /// </summary>
    public Guid? ServerId { get; set; }

    /// <summary>
    /// The operation payload as JSON
    /// </summary>
    public string? Payload { get; set; }

    /// <summary>
    /// Hash of payload for duplicate detection
    /// </summary>
    [MaxLength(64)]
    public string? PayloadHash { get; set; }

    /// <summary>
    /// Error code from the failed operation
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ErrorCode { get; set; } = string.Empty;

    /// <summary>
    /// Error message details
    /// </summary>
    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Exception type if applicable
    /// </summary>
    [MaxLength(200)]
    public string? ExceptionType { get; set; }

    /// <summary>
    /// Stack trace for debugging
    /// </summary>
    public string? StackTrace { get; set; }

    /// <summary>
    /// Current retry count
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Maximum retry attempts allowed
    /// </summary>
    public int MaxRetries { get; set; } = 5;

    /// <summary>
    /// Status: Pending, Processing, Retried, Succeeded, Failed, DeadLettered
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Priority for retry processing (lower = higher priority)
    /// </summary>
    public int Priority { get; set; } = 5;

    /// <summary>
    /// When this item is next eligible for retry
    /// </summary>
    public DateTime NextRetryAt { get; set; }

    /// <summary>
    /// Last retry attempt timestamp
    /// </summary>
    public DateTime? LastRetryAt { get; set; }

    /// <summary>
    /// When the item was originally created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the item was last modified
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the item succeeded (if applicable)
    /// </summary>
    public DateTime? SucceededAt { get; set; }

    /// <summary>
    /// Resulting server ID after successful retry
    /// </summary>
    public Guid? ResultServerId { get; set; }

    /// <summary>
    /// History of retry attempts as JSON
    /// </summary>
    public string? RetryHistory { get; set; }

    // Navigation properties
    [ForeignKey("OriginalOperationId")]
    public virtual OfflineSyncOperation? OriginalOperation { get; set; }

    [ForeignKey("SessionId")]
    public virtual OfflineSyncSession? Session { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}

/// <summary>
/// Dead-letter queue for permanently failed sync operations
/// </summary>
[Table("SyncDeadLetterQueue")]
public class SyncDeadLetterItem
{
    [Key]
    public Guid DeadLetterId { get; set; }

    /// <summary>
    /// Reference to original retry item
    /// </summary>
    public Guid? RetryItemId { get; set; }

    [Required]
    public Guid OriginalOperationId { get; set; }

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Device identifier
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Entity type
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Operation type
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string OperationType { get; set; } = "Create";

    /// <summary>
    /// Original temp ID
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TempId { get; set; } = string.Empty;

    /// <summary>
    /// The operation payload as JSON
    /// </summary>
    public string? Payload { get; set; }

    /// <summary>
    /// Reason for dead-lettering
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Reason { get; set; } = "MaxRetriesExceeded";

    /// <summary>
    /// Last error code
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string LastErrorCode { get; set; } = string.Empty;

    /// <summary>
    /// Last error message
    /// </summary>
    [MaxLength(2000)]
    public string? LastErrorMessage { get; set; }

    /// <summary>
    /// Total retry attempts made
    /// </summary>
    public int TotalRetries { get; set; }

    /// <summary>
    /// Complete retry history as JSON
    /// </summary>
    public string? RetryHistory { get; set; }

    /// <summary>
    /// Status: Pending, Reviewed, Requeued, Discarded
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Whether this has been sent to Service Bus
    /// </summary>
    public bool SentToServiceBus { get; set; }

    /// <summary>
    /// Service Bus message ID
    /// </summary>
    [MaxLength(100)]
    public string? ServiceBusMessageId { get; set; }

    /// <summary>
    /// Notes from manual review
    /// </summary>
    [MaxLength(2000)]
    public string? ReviewNotes { get; set; }

    /// <summary>
    /// User who reviewed (if applicable)
    /// </summary>
    public Guid? ReviewedBy { get; set; }

    /// <summary>
    /// When the item was reviewed
    /// </summary>
    public DateTime? ReviewedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("OriginalOperationId")]
    public virtual OfflineSyncOperation? OriginalOperation { get; set; }

    [ForeignKey("SessionId")]
    public virtual OfflineSyncSession? Session { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("RetryItemId")]
    public virtual SyncRetryItem? RetryItem { get; set; }
}

/// <summary>
/// Aggregated statistics for sync error tracking
/// </summary>
[Table("SyncErrorStatistics")]
public class SyncErrorStatistic
{
    [Key]
    public Guid StatisticId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Date for the statistics
    /// </summary>
    [Required]
    public DateOnly StatDate { get; set; }

    /// <summary>
    /// Hour of day (0-23) for hourly stats, null for daily
    /// </summary>
    public int? Hour { get; set; }

    /// <summary>
    /// Error code
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ErrorCode { get; set; } = string.Empty;

    /// <summary>
    /// Entity type
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Total occurrences
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Successfully retried count
    /// </summary>
    public int RetriedSuccessCount { get; set; }

    /// <summary>
    /// Failed retry count
    /// </summary>
    public int RetriedFailedCount { get; set; }

    /// <summary>
    /// Dead-lettered count
    /// </summary>
    public int DeadLetteredCount { get; set; }

    /// <summary>
    /// Average retry attempts before success
    /// </summary>
    public decimal AvgRetriesBeforeSuccess { get; set; }

    /// <summary>
    /// Average time to success in seconds
    /// </summary>
    public decimal AvgTimeToSuccessSeconds { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}
