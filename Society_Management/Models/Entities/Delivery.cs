using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Parcel/Delivery entry record for tracking courier deliveries
/// </summary>
[Table("Deliveries")]
public class Delivery
{
    [Key]
    public Guid DeliveryId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Unit receiving the delivery (flat/apartment)
    /// </summary>
    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Unique delivery tracking number (system-generated)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string TrackingNumber { get; set; } = string.Empty;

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
    [Required]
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
    [Column(TypeName = "decimal(18,2)")]
    public decimal? CodAmount { get; set; }

    /// <summary>
    /// Photo URL of package (captured at entry)
    /// </summary>
    [MaxLength(1000)]
    public string? PackagePhotoUrl { get; set; }

    /// <summary>
    /// Photo of delivery person (optional)
    /// </summary>
    [MaxLength(1000)]
    public string? CourierPhotoUrl { get; set; }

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
    /// Entry timestamp (when courier arrived)
    /// </summary>
    [Required]
    public DateTime EntryTime { get; set; }

    /// <summary>
    /// Exit timestamp (when courier left)
    /// </summary>
    public DateTime? ExitTime { get; set; }

    /// <summary>
    /// Delivery status: Pending, AtGate, InTransit, Delivered, Returned, Rejected
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "AtGate";

    /// <summary>
    /// Entry gate/point
    /// </summary>
    [MaxLength(50)]
    public string? EntryGate { get; set; }

    /// <summary>
    /// Exit gate/point
    /// </summary>
    [MaxLength(50)]
    public string? ExitGate { get; set; }

    /// <summary>
    /// Security guard who logged entry
    /// </summary>
    public Guid? LoggedBy { get; set; }

    /// <summary>
    /// Security guard who logged exit
    /// </summary>
    public Guid? ExitLoggedBy { get; set; }

    /// <summary>
    /// Whether resident was notified
    /// </summary>
    public bool ResidentNotified { get; set; } = false;

    /// <summary>
    /// Notification timestamp
    /// </summary>
    public DateTime? NotifiedAt { get; set; }

    /// <summary>
    /// Resident response: Accepted, Rejected, NoResponse
    /// </summary>
    [MaxLength(30)]
    public string? ResidentResponse { get; set; }

    /// <summary>
    /// Response timestamp
    /// </summary>
    public DateTime? RespondedAt { get; set; }

    /// <summary>
    /// Rejection reason (if rejected)
    /// </summary>
    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    /// <summary>
    /// Who collected the delivery: Resident, FamilyMember, DomesticHelp, Security
    /// </summary>
    [MaxLength(50)]
    public string? CollectedBy { get; set; }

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
    /// Signature/Photo proof of collection
    /// </summary>
    [MaxLength(1000)]
    public string? CollectionProofUrl { get; set; }

    /// <summary>
    /// Collection timestamp
    /// </summary>
    public DateTime? CollectedAt { get; set; }

    /// <summary>
    /// Is package stored at security (not yet collected)
    /// </summary>
    public bool StoredAtSecurity { get; set; } = false;

    /// <summary>
    /// Storage location at security
    /// </summary>
    [MaxLength(100)]
    public string? StorageLocation { get; set; }

    /// <summary>
    /// Storage start time
    /// </summary>
    public DateTime? StoredAt { get; set; }

    /// <summary>
    /// OTP sent for collection verification
    /// </summary>
    public bool OtpSent { get; set; } = false;

    /// <summary>
    /// OTP verified for collection
    /// </summary>
    public bool OtpVerified { get; set; } = false;

    /// <summary>
    /// Security remarks
    /// </summary>
    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Additional notes
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Sender name (if known)
    /// </summary>
    [MaxLength(150)]
    public string? SenderName { get; set; }

    /// <summary>
    /// Sender address (if known)
    /// </summary>
    [MaxLength(500)]
    public string? SenderAddress { get; set; }

    /// <summary>
    /// Expected delivery date (from resident pre-approval)
    /// </summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>
    /// Pre-approval reference ID (if pre-approved)
    /// </summary>
    public Guid? PreApprovalId { get; set; }

    /// <summary>
    /// Is this a return pickup
    /// </summary>
    public bool IsReturn { get; set; } = false;

    /// <summary>
    /// Original delivery ID (for returns)
    /// </summary>
    public Guid? OriginalDeliveryId { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("LoggedBy")]
    public virtual User? LoggedByUser { get; set; }

    [ForeignKey("ExitLoggedBy")]
    public virtual User? ExitLoggedByUser { get; set; }

    [ForeignKey("PreApprovalId")]
    public virtual DeliveryPreApproval? PreApproval { get; set; }

    [ForeignKey("OriginalDeliveryId")]
    public virtual Delivery? OriginalDelivery { get; set; }

    public virtual ICollection<DeliveryStatusHistory> StatusHistory { get; set; } = [];
}

/// <summary>
/// Pre-approved expected deliveries
/// </summary>
[Table("DeliveryPreApprovals")]
public class DeliveryPreApproval
{
    [Key]
    public Guid PreApprovalId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Courier company name (optional - if known)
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
    [Required]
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
    /// Expected time window start
    /// </summary>
    public TimeSpan? ExpectedTimeFrom { get; set; }

    /// <summary>
    /// Expected time window end
    /// </summary>
    public TimeSpan? ExpectedTimeTo { get; set; }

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
    /// Auto-accept at gate (no notification needed)
    /// </summary>
    public bool AutoAccept { get; set; } = false;

    /// <summary>
    /// Allow security to collect and store
    /// </summary>
    public bool AllowSecurityCollection { get; set; } = true;

    /// <summary>
    /// Status: Active, Used, Expired, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<Delivery> Deliveries { get; set; } = [];
}

/// <summary>
/// Delivery status change history
/// </summary>
[Table("DeliveryStatusHistory")]
public class DeliveryStatusHistory
{
    [Key]
    public Guid HistoryId { get; set; }

    [Required]
    public Guid DeliveryId { get; set; }

    /// <summary>
    /// Previous status
    /// </summary>
    [MaxLength(30)]
    public string? FromStatus { get; set; }

    /// <summary>
    /// New status
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ToStatus { get; set; } = string.Empty;

    /// <summary>
    /// Reason for status change
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Changed by
    /// </summary>
    public Guid ChangedBy { get; set; }

    /// <summary>
    /// Change timestamp
    /// </summary>
    public DateTime ChangedAt { get; set; }

    // Navigation
    [ForeignKey("DeliveryId")]
    public virtual Delivery? Delivery { get; set; }

    [ForeignKey("ChangedBy")]
    public virtual User? ChangedByUser { get; set; }
}

/// <summary>
/// Delivery pass sequence for generating tracking numbers
/// </summary>
[Table("DeliveryPassSequence")]
public class DeliveryPassSequence
{
    [Key]
    public Guid SequenceId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Date for daily sequence
    /// </summary>
    [Required]
    public DateOnly SequenceDate { get; set; }

    /// <summary>
    /// Last used sequence number
    /// </summary>
    public int LastSequence { get; set; } = 0;

    /// <summary>
    /// Prefix for tracking number
    /// </summary>
    [MaxLength(10)]
    public string? Prefix { get; set; } = "D";

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}
