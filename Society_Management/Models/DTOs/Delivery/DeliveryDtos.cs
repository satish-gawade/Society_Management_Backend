using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Delivery;

#region Delivery Entry DTOs

/// <summary>
/// Request DTO for logging a delivery at the gate
/// </summary>
public class DeliveryEntryDto
{
    /// <summary>
    /// Unit receiving the delivery
    /// </summary>
    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Courier/Delivery company name
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string CourierCompany { get; set; } = string.Empty;

    /// <summary>
    /// Courier person name
    /// </summary>
    [MaxLength(150)]
    public string? CourierPersonName { get; set; }

    /// <summary>
    /// Courier person mobile
    /// </summary>
    [MaxLength(30)]
    public string? CourierMobile { get; set; }

    /// <summary>
    /// AWB/Consignment number from courier
    /// </summary>
    [MaxLength(100)]
    public string? AwbNumber { get; set; }

    /// <summary>
    /// Delivery type: Parcel, Document, Food, Grocery, Medicine, Flower, Other
    /// </summary>
    [MaxLength(50)]
    public string DeliveryType { get; set; } = "Parcel";

    /// <summary>
    /// Package description
    /// </summary>
    [MaxLength(500)]
    public string? PackageDescription { get; set; }

    /// <summary>
    /// Number of packages/items
    /// </summary>
    [Range(1, 100)]
    public int PackageCount { get; set; } = 1;

    /// <summary>
    /// Package size: Small, Medium, Large, ExtraLarge
    /// </summary>
    [MaxLength(30)]
    public string? PackageSize { get; set; }

    /// <summary>
    /// Is COD (Cash on Delivery)
    /// </summary>
    public bool IsCod { get; set; } = false;

    /// <summary>
    /// COD amount (if applicable)
    /// </summary>
    [Range(0, 1000000)]
    public decimal? CodAmount { get; set; }

    /// <summary>
    /// Photo of package (base64 encoded)
    /// </summary>
    public string? PackagePhotoBase64 { get; set; }

    /// <summary>
    /// Photo of courier person (base64 encoded)
    /// </summary>
    public string? CourierPhotoBase64 { get; set; }

    /// <summary>
    /// Courier vehicle type
    /// </summary>
    [MaxLength(30)]
    public string? VehicleType { get; set; }

    /// <summary>
    /// Courier vehicle number
    /// </summary>
    [MaxLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// Entry gate
    /// </summary>
    [MaxLength(50)]
    public string? EntryGate { get; set; }

    /// <summary>
    /// Sender name (if known)
    /// </summary>
    [MaxLength(150)]
    public string? SenderName { get; set; }

    /// <summary>
    /// Security remarks
    /// </summary>
    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Notify resident immediately
    /// </summary>
    public bool NotifyResident { get; set; } = true;

    /// <summary>
    /// Pre-approval ID (if pre-approved)
    /// </summary>
    public Guid? PreApprovalId { get; set; }
}

/// <summary>
/// Response DTO after delivery entry
/// </summary>
public class DeliveryEntryResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? DeliveryId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? Status { get; set; }
    public DateTime? EntryTime { get; set; }
    public string? UnitNumber { get; set; }
    public string? BuildingName { get; set; }
    public string? ResidentName { get; set; }
    public bool ResidentNotified { get; set; }
    public bool IsPreApproved { get; set; }
    public bool AutoAccepted { get; set; }
    public string? Instructions { get; set; }
}

#endregion

#region Delivery Exit DTOs

/// <summary>
/// Request DTO for logging delivery exit
/// </summary>
public class DeliveryExitDto
{
    /// <summary>
    /// Exit gate
    /// </summary>
    [MaxLength(50)]
    public string? ExitGate { get; set; }

    /// <summary>
    /// Custom exit time (defaults to current time)
    /// </summary>
    public DateTime? ExitTime { get; set; }

    /// <summary>
    /// Security remarks
    /// </summary>
    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Delivery status: Delivered, Returned, Rejected
    /// </summary>
    [MaxLength(30)]
    public string? FinalStatus { get; set; }

    /// <summary>
    /// Reason for return/rejection
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }
}

/// <summary>
/// Response DTO after delivery exit
/// </summary>
public class DeliveryExitResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid DeliveryId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? CourierCompany { get; set; }
    public string? UnitNumber { get; set; }
    public DateTime? EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string? Duration { get; set; }
    public int? DurationMinutes { get; set; }
    public string? Status { get; set; }
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public bool WasDelivered { get; set; }
    public string? CollectedBy { get; set; }
}

#endregion

#region Collection DTOs

/// <summary>
/// Request DTO for marking delivery as collected
/// </summary>
public class DeliveryCollectionDto
{
    /// <summary>
    /// Who collected: Resident, FamilyMember, DomesticHelp, Security
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string CollectedBy { get; set; } = "Resident";

    /// <summary>
    /// Name of person who collected
    /// </summary>
    [MaxLength(150)]
    public string? CollectorName { get; set; }

    /// <summary>
    /// Collector's relation to resident
    /// </summary>
    [MaxLength(50)]
    public string? CollectorRelation { get; set; }

    /// <summary>
    /// Collector's mobile
    /// </summary>
    [MaxLength(30)]
    public string? CollectorMobile { get; set; }

    /// <summary>
    /// Signature/Photo proof (base64)
    /// </summary>
    public string? CollectionProofBase64 { get; set; }

    /// <summary>
    /// OTP for verification (if OTP sent)
    /// </summary>
    [MaxLength(10)]
    public string? Otp { get; set; }

    /// <summary>
    /// Additional notes
    /// </summary>
    [MaxLength(500)]
    public string? Notes { get; set; }
}

/// <summary>
/// Response DTO after collection
/// </summary>
public class DeliveryCollectionResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid DeliveryId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? Status { get; set; }
    public DateTime? CollectedAt { get; set; }
    public string? CollectedBy { get; set; }
    public string? CollectorName { get; set; }
}

#endregion

#region Storage DTOs

/// <summary>
/// Request DTO for storing delivery at security
/// </summary>
public class DeliveryStorageDto
{
    /// <summary>
    /// Storage location at security
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string StorageLocation { get; set; } = string.Empty;

    /// <summary>
    /// Additional notes
    /// </summary>
    [MaxLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Send OTP to resident for collection
    /// </summary>
    public bool SendCollectionOtp { get; set; } = false;
}

/// <summary>
/// Response DTO after storage
/// </summary>
public class DeliveryStorageResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid DeliveryId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? StorageLocation { get; set; }
    public DateTime? StoredAt { get; set; }
    public bool OtpSent { get; set; }
}

#endregion

#region View DTOs

/// <summary>
/// Detailed delivery DTO
/// </summary>
public class DeliveryDto
{
    public Guid DeliveryId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? ResidentName { get; set; }
    public string CourierCompany { get; set; } = string.Empty;
    public string? CourierPersonName { get; set; }
    public string? CourierMobile { get; set; }
    public string? AwbNumber { get; set; }
    public string DeliveryType { get; set; } = string.Empty;
    public string? PackageDescription { get; set; }
    public int PackageCount { get; set; }
    public string? PackageSize { get; set; }
    public bool IsCod { get; set; }
    public decimal? CodAmount { get; set; }
    public string? PackagePhotoUrl { get; set; }
    public string? CourierPhotoUrl { get; set; }
    public string? VehicleType { get; set; }
    public string? VehicleNumber { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public string? LoggedByName { get; set; }
    public bool ResidentNotified { get; set; }
    public string? ResidentResponse { get; set; }
    public string? CollectedBy { get; set; }
    public string? CollectorName { get; set; }
    public DateTime? CollectedAt { get; set; }
    public bool StoredAtSecurity { get; set; }
    public string? StorageLocation { get; set; }
    public string? SecurityRemarks { get; set; }
    public string? Notes { get; set; }
    public string? SenderName { get; set; }
    public bool IsPreApproved { get; set; }
    public bool IsReturn { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Summary DTO for delivery lists
/// </summary>
public class DeliverySummaryDto
{
    public Guid DeliveryId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string CourierCompany { get; set; } = string.Empty;
    public string DeliveryType { get; set; } = string.Empty;
    public int PackageCount { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool StoredAtSecurity { get; set; }
    public string? StorageLocation { get; set; }
    public bool IsCod { get; set; }
    public decimal? CodAmount { get; set; }
}

#endregion

#region Search DTOs

/// <summary>
/// Search criteria for deliveries
/// </summary>
public class DeliverySearchDto
{
    public Guid? SocietyId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? BuildingId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? AwbNumber { get; set; }
    public string? CourierCompany { get; set; }
    public string? DeliveryType { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool? StoredAtSecurity { get; set; }
    public bool? IsCod { get; set; }
    public string? SearchText { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string SortBy { get; set; } = "EntryTime";
    public bool SortDescending { get; set; } = true;
}

/// <summary>
/// Search results for deliveries
/// </summary>
public class DeliverySearchResultDto
{
    public List<DeliverySummaryDto> Deliveries { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

#endregion

#region Pre-Approval DTOs

/// <summary>
/// Request DTO for creating delivery pre-approval
/// </summary>
public class CreateDeliveryPreApprovalDto
{
    /// <summary>
    /// Courier company (if known)
    /// </summary>
    [MaxLength(200)]
    public string? CourierCompany { get; set; }

    /// <summary>
    /// AWB number (if known)
    /// </summary>
    [MaxLength(100)]
    public string? AwbNumber { get; set; }

    /// <summary>
    /// Delivery type
    /// </summary>
    [MaxLength(50)]
    public string DeliveryType { get; set; } = "Parcel";

    /// <summary>
    /// Package description
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Expected delivery date
    /// </summary>
    [Required]
    public DateTime ExpectedDate { get; set; }

    /// <summary>
    /// Expected time window start (HH:mm)
    /// </summary>
    public string? ExpectedTimeFrom { get; set; }

    /// <summary>
    /// Expected time window end (HH:mm)
    /// </summary>
    public string? ExpectedTimeTo { get; set; }

    /// <summary>
    /// Sender name
    /// </summary>
    [MaxLength(150)]
    public string? SenderName { get; set; }

    /// <summary>
    /// Instructions for security
    /// </summary>
    [MaxLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Auto-accept at gate
    /// </summary>
    public bool AutoAccept { get; set; } = false;

    /// <summary>
    /// Allow security to collect and store
    /// </summary>
    public bool AllowSecurityCollection { get; set; } = true;
}

/// <summary>
/// Pre-approval DTO
/// </summary>
public class DeliveryPreApprovalDto
{
    public Guid PreApprovalId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? CourierCompany { get; set; }
    public string? AwbNumber { get; set; }
    public string DeliveryType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ExpectedDate { get; set; }
    public string? ExpectedTimeFrom { get; set; }
    public string? ExpectedTimeTo { get; set; }
    public string? SenderName { get; set; }
    public string? Instructions { get; set; }
    public bool AutoAccept { get; set; }
    public bool AllowSecurityCollection { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

#endregion

#region Statistics DTOs

/// <summary>
/// Delivery statistics
/// </summary>
public class DeliveryStatisticsDto
{
    public Guid SocietyId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int TotalDeliveries { get; set; }
    public int TodayDeliveries { get; set; }
    public int PendingAtGate { get; set; }
    public int StoredAtSecurity { get; set; }
    public int Delivered { get; set; }
    public int Returned { get; set; }
    public int Rejected { get; set; }
    public Dictionary<string, int> ByDeliveryType { get; set; } = [];
    public Dictionary<string, int> ByCourier { get; set; } = [];
    public Dictionary<string, int> ByStatus { get; set; } = [];
    public int CodDeliveries { get; set; }
    public decimal TotalCodAmount { get; set; }
    public double AverageDeliveryTimeMinutes { get; set; }
    public List<HourlyDeliveryCount> HourlyDistribution { get; set; } = [];
    public List<UnitDeliveryCount> TopUnits { get; set; } = [];
}

/// <summary>
/// Hourly delivery count
/// </summary>
public class HourlyDeliveryCount
{
    public int Hour { get; set; }
    public string TimeRange { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>
/// Unit delivery count
/// </summary>
public class UnitDeliveryCount
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public int DeliveryCount { get; set; }
}

#endregion

#region Notification DTOs

/// <summary>
/// Request DTO for sending delivery notification to resident
/// </summary>
public class SendDeliveryNotificationDto
{
    /// <summary>
    /// Send via SMS
    /// </summary>
    public bool SendSms { get; set; } = true;

    /// <summary>
    /// Send via Push notification
    /// </summary>
    public bool SendPush { get; set; } = true;

    /// <summary>
    /// Send via WhatsApp
    /// </summary>
    public bool SendWhatsApp { get; set; } = false;

    /// <summary>
    /// Custom message
    /// </summary>
    [MaxLength(500)]
    public string? CustomMessage { get; set; }
}

/// <summary>
/// Response DTO after notification
/// </summary>
public class SendDeliveryNotificationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool SmsSent { get; set; }
    public bool PushSent { get; set; }
    public bool WhatsAppSent { get; set; }
    public DateTime? NotifiedAt { get; set; }
}

#endregion

#region Resident Response DTOs

/// <summary>
/// Request DTO for resident response to delivery
/// </summary>
public class ResidentDeliveryResponseDto
{
    /// <summary>
    /// Accept or reject: Accepted, Rejected
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Response { get; set; } = "Accepted";

    /// <summary>
    /// Instructions for security
    /// </summary>
    [MaxLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Rejection reason (if rejected)
    /// </summary>
    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    /// <summary>
    /// Allow security to collect and store
    /// </summary>
    public bool AllowSecurityCollection { get; set; } = true;
}

/// <summary>
/// Response DTO after resident response
/// </summary>
public class ResidentDeliveryResponseResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid DeliveryId { get; set; }
    public string? Status { get; set; }
    public string? ResidentResponse { get; set; }
}

#endregion

#region Status History DTOs

/// <summary>
/// Delivery status history entry
/// </summary>
public class DeliveryStatusHistoryDto
{
    public Guid HistoryId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? ChangedByName { get; set; }
    public DateTime ChangedAt { get; set; }
}

#endregion

#region Pickup Tracking DTOs

/// <summary>
/// Request DTO for updating delivery status (Pickup Tracking)
/// </summary>
public class UpdateDeliveryStatusDto
{
    /// <summary>
    /// New status: Pending, AtGate, InTransit, Received, PickedUp, Delivered, StoredAtSecurity, Returned, Rejected
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Reason for status change
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Additional notes
    /// </summary>
    [MaxLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Location where status changed (for tracking)
    /// </summary>
    [MaxLength(200)]
    public string? Location { get; set; }

    /// <summary>
    /// Timestamp of status change (defaults to current time)
    /// </summary>
    public DateTime? StatusChangedAt { get; set; }

    /// <summary>
    /// Proof photo (base64 encoded) - for delivery confirmation
    /// </summary>
    public string? ProofPhotoBase64 { get; set; }

    /// <summary>
    /// Recipient name (for PickedUp/Received status)
    /// </summary>
    [MaxLength(150)]
    public string? RecipientName { get; set; }

    /// <summary>
    /// Recipient mobile (for PickedUp/Received status)
    /// </summary>
    [MaxLength(30)]
    public string? RecipientMobile { get; set; }

    /// <summary>
    /// Recipient relation to owner (for PickedUp/Received status)
    /// </summary>
    [MaxLength(50)]
    public string? RecipientRelation { get; set; }

    /// <summary>
    /// OTP for verification (if required)
    /// </summary>
    [MaxLength(10)]
    public string? Otp { get; set; }

    /// <summary>
    /// Send notification to resident about status change
    /// </summary>
    public bool NotifyResident { get; set; } = true;
}

/// <summary>
/// Response DTO after status update
/// </summary>
public class UpdateDeliveryStatusResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid DeliveryId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? PreviousStatus { get; set; }
    public string? CurrentStatus { get; set; }
    public DateTime? StatusChangedAt { get; set; }
    public string? UnitNumber { get; set; }
    public string? CourierCompany { get; set; }
    public bool NotificationSent { get; set; }
    public List<string> Warnings { get; set; } = [];
}

/// <summary>
/// Delivery tracking information
/// </summary>
public class DeliveryTrackingDto
{
    public Guid DeliveryId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string CourierCompany { get; set; } = string.Empty;
    public string? AwbNumber { get; set; }
    public string DeliveryType { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public string StatusDescription { get; set; } = string.Empty;
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public DateTime? CollectedAt { get; set; }
    public string? CollectedBy { get; set; }
    public string? CollectorName { get; set; }
    public bool StoredAtSecurity { get; set; }
    public string? StorageLocation { get; set; }
    public int PackageCount { get; set; }
    public bool IsCod { get; set; }
    public decimal? CodAmount { get; set; }
    public string? PackagePhotoUrl { get; set; }
    public List<DeliveryTrackingEventDto> Timeline { get; set; } = [];
}

/// <summary>
/// Delivery tracking timeline event
/// </summary>
public class DeliveryTrackingEventDto
{
    public string Status { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? Location { get; set; }
    public string? PerformedBy { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// Bulk status update request
/// </summary>
public class BulkDeliveryStatusUpdateDto
{
    /// <summary>
    /// List of delivery IDs to update
    /// </summary>
    [Required]
    public List<Guid> DeliveryIds { get; set; } = [];

    /// <summary>
    /// New status for all deliveries
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Reason for bulk status change
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Send notifications to residents
    /// </summary>
    public bool NotifyResidents { get; set; } = true;
}

/// <summary>
/// Response for bulk status update
/// </summary>
public class BulkDeliveryStatusUpdateResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<BulkStatusUpdateResultDto> Results { get; set; } = [];
}

/// <summary>
/// Individual result for bulk status update
/// </summary>
public class BulkStatusUpdateResultDto
{
    public Guid DeliveryId { get; set; }
    public string? TrackingNumber { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
}

#endregion

#region Delivery History DTOs

/// <summary>
/// Query DTO for delivery history
/// </summary>
public class DeliveryHistoryQueryDto
{
    /// <summary>
    /// Filter by unit ID
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Filter by building ID
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Filter by start date (inclusive)
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// Filter by end date (inclusive)
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Filter by status
    /// </summary>
    [MaxLength(30)]
    public string? Status { get; set; }

    /// <summary>
    /// Filter by delivery type
    /// </summary>
    [MaxLength(50)]
    public string? DeliveryType { get; set; }

    /// <summary>
    /// Filter by courier company
    /// </summary>
    [MaxLength(200)]
    public string? CourierCompany { get; set; }

    /// <summary>
    /// Search by tracking number, AWB, or package description
    /// </summary>
    [MaxLength(200)]
    public string? SearchTerm { get; set; }

    /// <summary>
    /// Include only COD deliveries
    /// </summary>
    public bool? IsCod { get; set; }

    /// <summary>
    /// Include only deliveries stored at security
    /// </summary>
    public bool? StoredAtSecurity { get; set; }

    /// <summary>
    /// Sort by field: EntryTime, ExitTime, CourierCompany, Status, UnitNumber
    /// </summary>
    [MaxLength(50)]
    public string SortBy { get; set; } = "EntryTime";

    /// <summary>
    /// Sort direction: asc or desc
    /// </summary>
    [MaxLength(4)]
    public string SortDirection { get; set; } = "desc";

    /// <summary>
    /// Page number (1-based)
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size (max 100)
    /// </summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Delivery history response with pagination
/// </summary>
public class DeliveryHistoryResponseDto
{
    public List<DeliveryHistoryItemDto> Deliveries { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
    public DeliveryHistorySummaryDto Summary { get; set; } = new();
}

/// <summary>
/// Individual delivery history item
/// </summary>
public class DeliveryHistoryItemDto
{
    public Guid DeliveryId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string CourierCompany { get; set; } = string.Empty;
    public string? CourierPersonName { get; set; }
    public string? AwbNumber { get; set; }
    public string DeliveryType { get; set; } = string.Empty;
    public string? PackageDescription { get; set; }
    public int PackageCount { get; set; }
    public string? PackageSize { get; set; }
    public bool IsCod { get; set; }
    public decimal? CodAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusDescription { get; set; } = string.Empty;

    // Unit details
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? FloorNumber { get; set; }
    public string? ResidentName { get; set; }
    public string? ResidentMobile { get; set; }

    // Timestamps
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public int? DeliveryDurationMinutes { get; set; }
    public string? DurationFormatted { get; set; }

    // Collection details
    public DateTime? CollectedAt { get; set; }
    public string? CollectedBy { get; set; }
    public string? CollectorName { get; set; }
    public string? CollectorRelation { get; set; }

    // Storage details
    public bool StoredAtSecurity { get; set; }
    public DateTime? StoredAt { get; set; }
    public string? StorageLocation { get; set; }
    public int? StorageDurationMinutes { get; set; }

    // Response details
    public string? ResidentResponse { get; set; }
    public DateTime? RespondedAt { get; set; }

    // Photos
    public string? PackagePhotoUrl { get; set; }
    public string? ProofPhotoUrl { get; set; }

    // Pre-approval
    public bool WasPreApproved { get; set; }
    public Guid? PreApprovalId { get; set; }

    // Security
    public string? SecurityGuardName { get; set; }
    public string? SecurityRemarks { get; set; }
}

/// <summary>
/// Summary statistics for delivery history query
/// </summary>
public class DeliveryHistorySummaryDto
{
    public int TotalDeliveries { get; set; }
    public int Delivered { get; set; }
    public int Returned { get; set; }
    public int Rejected { get; set; }
    public int StoredAtSecurity { get; set; }
    public int CodDeliveries { get; set; }
    public decimal TotalCodAmount { get; set; }
    public double AverageDeliveryTimeMinutes { get; set; }
    public Dictionary<string, int> ByStatus { get; set; } = [];
    public Dictionary<string, int> ByCourier { get; set; } = [];
    public Dictionary<string, int> ByDeliveryType { get; set; } = [];
}

/// <summary>
/// Request DTO for exporting delivery history
/// </summary>
public class DeliveryHistoryExportDto
{
    /// <summary>
    /// Export format: csv, xlsx, pdf
    /// </summary>
    [Required]
    [MaxLength(10)]
    public string Format { get; set; } = "csv";

    /// <summary>
    /// Filter criteria (same as history query)
    /// </summary>
    public DeliveryHistoryQueryDto? Filter { get; set; }

    /// <summary>
    /// Columns to include in export (empty = all)
    /// </summary>
    public List<string> Columns { get; set; } = [];

    /// <summary>
    /// Include summary in export
    /// </summary>
    public bool IncludeSummary { get; set; } = true;

    /// <summary>
    /// Include photos (only for PDF export)
    /// </summary>
    public bool IncludePhotos { get; set; } = false;
}

/// <summary>
/// Response for delivery history export
/// </summary>
public class DeliveryHistoryExportResponseDto
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? FileUrl { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public int RecordCount { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>
/// Unit delivery history summary
/// </summary>
public class UnitDeliveryHistoryDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? ResidentName { get; set; }
    public int TotalDeliveries { get; set; }
    public int DeliveredCount { get; set; }
    public int ReturnedCount { get; set; }
    public int RejectedCount { get; set; }
    public int CodCount { get; set; }
    public decimal TotalCodAmount { get; set; }
    public double AverageDeliveryTimeMinutes { get; set; }
    public DateTime? LastDeliveryDate { get; set; }
    public string? MostFrequentCourier { get; set; }
    public string? MostFrequentDeliveryType { get; set; }
    public List<DeliveryHistoryItemDto> RecentDeliveries { get; set; } = [];
}

/// <summary>
/// Delivery analytics/trends DTO
/// </summary>
public class DeliveryTrendsDto
{
    public Guid SocietyId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public List<DailyDeliveryTrendDto> DailyTrends { get; set; } = [];
    public List<HourlyDeliveryTrendDto> HourlyTrends { get; set; } = [];
    public List<CourierTrendDto> CourierTrends { get; set; } = [];
    public List<DeliveryTypeTrendDto> TypeTrends { get; set; } = [];
    public double AverageDeliveriesPerDay { get; set; }
    public int PeakHour { get; set; }
    public string PeakDay { get; set; } = string.Empty;
    public double SuccessRate { get; set; }
    public double CodPercentage { get; set; }
}

/// <summary>
/// Daily delivery trend
/// </summary>
public class DailyDeliveryTrendDto
{
    public DateTime Date { get; set; }
    public string DayOfWeek { get; set; } = string.Empty;
    public int TotalDeliveries { get; set; }
    public int Delivered { get; set; }
    public int Returned { get; set; }
    public int Rejected { get; set; }
    public int CodDeliveries { get; set; }
    public decimal CodAmount { get; set; }
}

/// <summary>
/// Hourly delivery trend
/// </summary>
public class HourlyDeliveryTrendDto
{
    public int Hour { get; set; }
    public string TimeRange { get; set; } = string.Empty;
    public int TotalDeliveries { get; set; }
    public double Percentage { get; set; }
}

/// <summary>
/// Courier company trend
/// </summary>
public class CourierTrendDto
{
    public string CourierCompany { get; set; } = string.Empty;
    public int TotalDeliveries { get; set; }
    public int Delivered { get; set; }
    public int Returned { get; set; }
    public double SuccessRate { get; set; }
    public double AverageDeliveryTimeMinutes { get; set; }
}

/// <summary>
/// Delivery type trend
/// </summary>
public class DeliveryTypeTrendDto
{
    public string DeliveryType { get; set; } = string.Empty;
    public int TotalDeliveries { get; set; }
    public double Percentage { get; set; }
    public double AverageDeliveryTimeMinutes { get; set; }
}

#endregion
