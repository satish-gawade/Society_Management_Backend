using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Visitor entry record for gate access logging
/// </summary>
[Table("Visitors")]
public class Visitor
{
    [Key]
    public Guid VisitorId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Unit being visited (flat/apartment)
    /// </summary>
    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Unique visitor pass number
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string PassNumber { get; set; } = string.Empty;

    /// <summary>
    /// Visitor's full name
    /// </summary>
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Visitor's mobile number
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Mobile { get; set; } = string.Empty;

    /// <summary>
    /// Email address (optional)
    /// </summary>
    [MaxLength(200)]
    public string? Email { get; set; }

    /// <summary>
    /// Photo URL (captured at entry)
    /// </summary>
    [MaxLength(1000)]
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// ID proof type: Aadhaar, PAN, Passport, DrivingLicense, VoterId, Other
    /// </summary>
    [MaxLength(30)]
    public string? IdProofType { get; set; }

    /// <summary>
    /// ID proof number (masked for privacy)
    /// </summary>
    [MaxLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Purpose of visit: Delivery, Guest, Service, Vendor, Meeting, Other
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Purpose { get; set; } = "Guest";

    /// <summary>
    /// Detailed purpose description
    /// </summary>
    [MaxLength(500)]
    public string? PurposeDetails { get; set; }

    /// <summary>
    /// Company/Organization name (for delivery/service)
    /// </summary>
    [MaxLength(200)]
    public string? CompanyName { get; set; }

    /// <summary>
    /// Number of visitors in the group
    /// </summary>
    public int NumberOfVisitors { get; set; } = 1;

    /// <summary>
    /// Additional visitor names (for groups)
    /// </summary>
    [MaxLength(1000)]
    public string? AdditionalVisitorNames { get; set; }

    /// <summary>
    /// Does visitor have a vehicle
    /// </summary>
    public bool HasVehicle { get; set; } = false;

    /// <summary>
    /// Vehicle type: Car, Bike, Scooter, Auto, Truck, Van, Other
    /// </summary>
    [MaxLength(30)]
    public string? VehicleType { get; set; }

    /// <summary>
    /// Vehicle registration number
    /// </summary>
    [MaxLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// Parking slot assigned (if any)
    /// </summary>
    [MaxLength(30)]
    public string? ParkingSlot { get; set; }

    /// <summary>
    /// Whether visitor was carrying items
    /// </summary>
    public bool CarryingItems { get; set; } = false;

    /// <summary>
    /// Description of items carried
    /// </summary>
    [MaxLength(500)]
    public string? ItemsDescription { get; set; }

    /// <summary>
    /// Entry timestamp
    /// </summary>
    [Required]
    public DateTime EntryTime { get; set; }

    /// <summary>
    /// Exit timestamp
    /// </summary>
    public DateTime? ExitTime { get; set; }

    /// <summary>
    /// Visit status: CheckedIn, CheckedOut, Denied, Cancelled
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "CheckedIn";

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
    /// Security guard who checked in
    /// </summary>
    public Guid? CheckedInBy { get; set; }

    /// <summary>
    /// Security guard who checked out
    /// </summary>
    public Guid? CheckedOutBy { get; set; }

    /// <summary>
    /// Whether resident approved the visit
    /// </summary>
    public bool? ResidentApproved { get; set; }

    /// <summary>
    /// Resident who approved/denied
    /// </summary>
    public Guid? ApprovedBy { get; set; }

    /// <summary>
    /// Approval timestamp
    /// </summary>
    public DateTime? ApprovedAt { get; set; }

    /// <summary>
    /// Denial reason (if denied)
    /// </summary>
    [MaxLength(500)]
    public string? DenialReason { get; set; }

    /// <summary>
    /// Whether this is a pre-approved/expected visitor
    /// </summary>
    public bool IsPreApproved { get; set; } = false;

    /// <summary>
    /// Pre-approval reference ID
    /// </summary>
    public Guid? PreApprovalId { get; set; }

    /// <summary>
    /// Is this a frequent visitor (registered)
    /// </summary>
    public bool IsFrequentVisitor { get; set; } = false;

    /// <summary>
    /// Frequent visitor registration ID
    /// </summary>
    public Guid? FrequentVisitorId { get; set; }

    /// <summary>
    /// Whether entry OTP was sent
    /// </summary>
    public bool OtpSent { get; set; } = false;

    /// <summary>
    /// OTP verified by resident
    /// </summary>
    public bool OtpVerified { get; set; } = false;

    /// <summary>
    /// Special instructions or notes
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Security remarks
    /// </summary>
    [MaxLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Whether visitor is blacklisted
    /// </summary>
    public bool IsBlacklisted { get; set; } = false;

    /// <summary>
    /// Blacklist check performed
    /// </summary>
    public bool BlacklistChecked { get; set; } = false;

    /// <summary>
    /// Body temperature (COVID protocol)
    /// </summary>
    [Column(TypeName = "decimal(4,1)")]
    public decimal? BodyTemperature { get; set; }

    /// <summary>
    /// Health declaration completed
    /// </summary>
    public bool HealthDeclarationDone { get; set; } = false;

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

    [ForeignKey("CheckedInBy")]
    public virtual User? CheckedInByUser { get; set; }

    [ForeignKey("CheckedOutBy")]
    public virtual User? CheckedOutByUser { get; set; }

    [ForeignKey("ApprovedBy")]
    public virtual User? ApprovedByUser { get; set; }

    [ForeignKey("PreApprovalId")]
    public virtual VisitorPreApproval? PreApproval { get; set; }

    [ForeignKey("FrequentVisitorId")]
    public virtual FrequentVisitor? FrequentVisitorRegistration { get; set; }
}

/// <summary>
/// Pre-approved visitor (expected guests)
/// </summary>
[Table("VisitorPreApprovals")]
public class VisitorPreApproval
{
    [Key]
    public Guid PreApprovalId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Expected visitor name
    /// </summary>
    [Required]
    [MaxLength(150)]
    public string VisitorName { get; set; } = string.Empty;

    /// <summary>
    /// Expected visitor mobile
    /// </summary>
    [MaxLength(30)]
    public string? VisitorMobile { get; set; }

    /// <summary>
    /// Purpose of expected visit
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Purpose { get; set; } = "Guest";

    /// <summary>
    /// Expected date of visit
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
    /// Number of expected visitors
    /// </summary>
    public int ExpectedCount { get; set; } = 1;

    /// <summary>
    /// Vehicle expected
    /// </summary>
    public bool ExpectVehicle { get; set; } = false;

    /// <summary>
    /// Expected vehicle number
    /// </summary>
    [MaxLength(30)]
    public string? ExpectedVehicleNumber { get; set; }

    /// <summary>
    /// Special instructions for security
    /// </summary>
    [MaxLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Auto-approve entry (no call to resident)
    /// </summary>
    public bool AutoApprove { get; set; } = false;

    /// <summary>
    /// Status: Active, Used, Expired, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Unique access token for QR code
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Short code for manual entry (6 digits)
    /// </summary>
    [MaxLength(10)]
    public string? ShortCode { get; set; }

    /// <summary>
    /// QR code image URL (stored in blob storage)
    /// </summary>
    [MaxLength(1000)]
    public string? QrCodeUrl { get; set; }

    /// <summary>
    /// Token expiry time
    /// </summary>
    public DateTime TokenExpiresAt { get; set; }

    /// <summary>
    /// Number of times this token can be used (0 = unlimited within validity)
    /// </summary>
    public int MaxUsageCount { get; set; } = 1;

    /// <summary>
    /// Current usage count
    /// </summary>
    public int CurrentUsageCount { get; set; } = 0;

    /// <summary>
    /// Allow multiple entries on same day
    /// </summary>
    public bool AllowMultipleEntries { get; set; } = false;

    /// <summary>
    /// Whether notification was sent to security
    /// </summary>
    public bool NotificationSent { get; set; } = false;

    /// <summary>
    /// Whether notification was sent to visitor (SMS/WhatsApp)
    /// </summary>
    public bool VisitorNotified { get; set; } = false;

    /// <summary>
    /// Notification sent timestamp
    /// </summary>
    public DateTime? VisitorNotifiedAt { get; set; }

    /// <summary>
    /// Last scanned timestamp
    /// </summary>
    public DateTime? LastScannedAt { get; set; }

    /// <summary>
    /// Last scanned by (security guard)
    /// </summary>
    public Guid? LastScannedBy { get; set; }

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

    [ForeignKey("LastScannedBy")]
    public virtual User? LastScannedByUser { get; set; }

    public virtual ICollection<Visitor> Visitors { get; set; } = [];
}

/// <summary>
/// Frequent visitor registration (domestic help, regular service providers)
/// </summary>
[Table("FrequentVisitors")]
public class FrequentVisitor
{
    [Key]
    public Guid FrequentVisitorId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Visitor name
    /// </summary>
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Mobile number
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Mobile { get; set; } = string.Empty;

    /// <summary>
    /// Photo URL
    /// </summary>
    [MaxLength(1000)]
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// ID proof type
    /// </summary>
    [MaxLength(30)]
    public string? IdProofType { get; set; }

    /// <summary>
    /// ID proof number
    /// </summary>
    [MaxLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Visitor category: DomesticHelp, Driver, Cook, Nanny, Tutor, Gardener, Plumber, Electrician, Other
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "DomesticHelp";

    /// <summary>
    /// Working days (comma-separated: Mon,Tue,Wed,Thu,Fri,Sat,Sun)
    /// </summary>
    [MaxLength(50)]
    public string? WorkingDays { get; set; }

    /// <summary>
    /// Expected arrival time
    /// </summary>
    public TimeSpan? ExpectedArrivalTime { get; set; }

    /// <summary>
    /// Expected departure time
    /// </summary>
    public TimeSpan? ExpectedDepartureTime { get; set; }

    /// <summary>
    /// Whether they have vehicle
    /// </summary>
    public bool HasVehicle { get; set; } = false;

    /// <summary>
    /// Vehicle number
    /// </summary>
    [MaxLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// Registration status: Active, Suspended, Expired, Terminated
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Valid from date
    /// </summary>
    [Required]
    public DateTime ValidFrom { get; set; }

    /// <summary>
    /// Valid until date
    /// </summary>
    public DateTime? ValidUntil { get; set; }

    /// <summary>
    /// Background verification done
    /// </summary>
    public bool BackgroundVerified { get; set; } = false;

    /// <summary>
    /// Verification date
    /// </summary>
    public DateTime? VerificationDate { get; set; }

    /// <summary>
    /// Verification agency/method
    /// </summary>
    [MaxLength(200)]
    public string? VerificationDetails { get; set; }

    /// <summary>
    /// Total visits count
    /// </summary>
    public int TotalVisits { get; set; } = 0;

    /// <summary>
    /// Last visit date
    /// </summary>
    public DateTime? LastVisitDate { get; set; }

    /// <summary>
    /// Notes/Instructions
    /// </summary>
    [MaxLength(500)]
    public string? Notes { get; set; }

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

    public virtual ICollection<Visitor> Visits { get; set; } = [];
}

/// <summary>
/// Blacklisted visitors
/// </summary>
[Table("VisitorBlacklist")]
public class VisitorBlacklist
{
    [Key]
    public Guid BlacklistId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Blacklisted mobile number
    /// </summary>
    [MaxLength(30)]
    public string? Mobile { get; set; }

    /// <summary>
    /// Blacklisted name
    /// </summary>
    [MaxLength(150)]
    public string? Name { get; set; }

    /// <summary>
    /// Blacklisted vehicle number
    /// </summary>
    [MaxLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// Blacklisted ID proof number
    /// </summary>
    [MaxLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Reason for blacklisting
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Incident date
    /// </summary>
    public DateTime? IncidentDate { get; set; }

    /// <summary>
    /// Photo URL
    /// </summary>
    [MaxLength(1000)]
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// Status: Active, Removed
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Is society-wide blacklist (vs unit-specific)
    /// </summary>
    public bool IsSocietyWide { get; set; } = true;

    /// <summary>
    /// Specific unit (if not society-wide)
    /// </summary>
    public Guid? UnitId { get; set; }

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
}

/// <summary>
/// Visitor pass sequence for generating pass numbers
/// </summary>
[Table("VisitorPassSequence")]
public class VisitorPassSequence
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
    /// Prefix for pass number
    /// </summary>
    [MaxLength(10)]
    public string? Prefix { get; set; }

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}

/// <summary>
/// Visitor approval request for resident notification
/// </summary>
[Table("VisitorApprovalRequests")]
public class VisitorApprovalRequest
{
    [Key]
    public Guid RequestId { get; set; }

    [Required]
    public Guid VisitorId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Resident user who should approve
    /// </summary>
    [Required]
    public Guid ResidentUserId { get; set; }

    /// <summary>
    /// Request status: Pending, Approved, Rejected, Expired, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Token for approval link (secure)
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ApprovalToken { get; set; } = string.Empty;

    /// <summary>
    /// When the request expires
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Notification sent via SMS
    /// </summary>
    public bool SmsSent { get; set; } = false;

    /// <summary>
    /// SMS sent at
    /// </summary>
    public DateTime? SmsSentAt { get; set; }

    /// <summary>
    /// Notification sent via push
    /// </summary>
    public bool PushSent { get; set; } = false;

    /// <summary>
    /// Push sent at
    /// </summary>
    public DateTime? PushSentAt { get; set; }

    /// <summary>
    /// Notification sent via WhatsApp
    /// </summary>
    public bool WhatsAppSent { get; set; } = false;

    /// <summary>
    /// WhatsApp sent at
    /// </summary>
    public DateTime? WhatsAppSentAt { get; set; }

    /// <summary>
    /// Resident response (approve/reject)
    /// </summary>
    public bool? Approved { get; set; }

    /// <summary>
    /// Response timestamp
    /// </summary>
    public DateTime? RespondedAt { get; set; }

    /// <summary>
    /// Rejection/denial reason
    /// </summary>
    [MaxLength(500)]
    public string? DenialReason { get; set; }

    /// <summary>
    /// Instructions for security guard
    /// </summary>
    [MaxLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Assigned parking slot
    /// </summary>
    [MaxLength(30)]
    public string? ParkingSlot { get; set; }

    /// <summary>
    /// Reminder sent count
    /// </summary>
    public int ReminderCount { get; set; } = 0;

    /// <summary>
    /// Last reminder sent at
    /// </summary>
    public DateTime? LastReminderAt { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }

    // Navigation properties
    [ForeignKey("VisitorId")]
    public virtual Visitor? Visitor { get; set; }

    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("ResidentUserId")]
    public virtual User? ResidentUser { get; set; }
}