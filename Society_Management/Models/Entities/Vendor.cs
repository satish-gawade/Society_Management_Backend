using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Vendor/Service Provider entity for society management
/// </summary>
[Table("Vendor")]
public class Vendor
{
    [Key]
    public Guid VendorId { get; set; }

    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? VendorCode { get; set; }

    // Category & Services
    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty; // Housekeeping, Security, Plumbing, Electrical, etc.

    [MaxLength(100)]
    public string? SubCategory { get; set; }

    [MaxLength(1000)]
    public string? ServicesOffered { get; set; } // JSON array of services

    [MaxLength(50)]
    public string VendorType { get; set; } = "Individual"; // Individual, Company, Agency

    // Contact Information
    [MaxLength(200)]
    public string? ContactPerson { get; set; }

    [MaxLength(100)]
    public string? Designation { get; set; }

    [MaxLength(20)]
    public string? PrimaryPhone { get; set; }

    [MaxLength(20)]
    public string? SecondaryPhone { get; set; }

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(150)]
    public string? Website { get; set; }

    // Address
    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? PinCode { get; set; }

    // Business Details
    [MaxLength(50)]
    public string? GstNumber { get; set; }

    [MaxLength(20)]
    public string? PanNumber { get; set; }

    [MaxLength(100)]
    public string? RegistrationNumber { get; set; }

    public DateTime? BusinessStartDate { get; set; }

    // Bank Details
    [MaxLength(100)]
    public string? BankName { get; set; }

    [MaxLength(100)]
    public string? BankBranch { get; set; }

    [MaxLength(50)]
    public string? AccountNumber { get; set; }

    [MaxLength(20)]
    public string? IfscCode { get; set; }

    [MaxLength(100)]
    public string? AccountHolderName { get; set; }

    // Status & Rating
    [MaxLength(30)]
    public string Status { get; set; } = "Active"; // Active, Inactive, Blacklisted, Suspended, PendingApproval

    public decimal? Rating { get; set; } // 1-5 scale

    public int TotalRatings { get; set; }

    public int CompletedJobs { get; set; }

    // Contract Summary (current active contract)
    public Guid? ActiveContractId { get; set; }

    public DateTime? ContractStartDate { get; set; }

    public DateTime? ContractEndDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ContractValue { get; set; }

    [MaxLength(50)]
    public string? PaymentTerms { get; set; } // Monthly, Quarterly, OnCompletion, Advance

    // Documents
    [MaxLength(500)]
    public string? ProfilePhotoUrl { get; set; }

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    // Notes & Remarks
    [MaxLength(2000)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? SpecialInstructions { get; set; }

    // Emergency Contact
    [MaxLength(100)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(20)]
    public string? EmergencyContactPhone { get; set; }

    // Service Availability
    public bool IsAvailable24x7 { get; set; }

    [MaxLength(500)]
    public string? WorkingHours { get; set; } // JSON: {"monday": "09:00-18:00", ...}

    [MaxLength(200)]
    public string? ServiceAreas { get; set; } // JSON array of building IDs or "All"

    // Verification
    public bool IsVerified { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public Guid? VerifiedBy { get; set; }

    // Preferences
    public bool EnableSmsNotifications { get; set; } = true;

    public bool EnableEmailNotifications { get; set; } = true;

    public int RenewalReminderDays { get; set; } = 30; // Days before contract expiry

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public Guid? DeletedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("VerifiedBy")]
    public virtual User? VerifiedByUser { get; set; }

    public virtual ICollection<VendorContract> Contracts { get; set; } = [];

    public virtual ICollection<VendorDocument> Documents { get; set; } = [];

    public virtual ICollection<VendorRating> Ratings { get; set; } = [];

    public virtual ICollection<VendorWorkOrder> WorkOrders { get; set; } = [];

    public virtual ICollection<VendorRenewalReminder> RenewalReminders { get; set; } = [];
}

/// <summary>
/// Vendor contract details
/// </summary>
[Table("VendorContract")]
public class VendorContract
{
    [Key]
    public Guid ContractId { get; set; }

    public Guid VendorId { get; set; }

    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(200)]
    public string ContractTitle { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? ContractNumber { get; set; }

    [MaxLength(50)]
    public string ContractType { get; set; } = "Service"; // Service, Maintenance, AMC, Project, Retainer

    [MaxLength(2000)]
    public string? Description { get; set; }

    // Contract Period
    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int DurationMonths { get; set; }

    public bool AutoRenew { get; set; }

    // Financial Terms
    [Column(TypeName = "decimal(18,2)")]
    public decimal ContractValue { get; set; }

    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Monthly"; // Monthly, Quarterly, HalfYearly, Yearly, OneTime

    [Column(TypeName = "decimal(18,2)")]
    public decimal? PaymentAmount { get; set; }

    public int? PaymentDueDay { get; set; } // Day of month for payment

    [Column(TypeName = "decimal(18,2)")]
    public decimal? SecurityDeposit { get; set; }

    public bool SecurityDepositPaid { get; set; }

    [MaxLength(50)]
    public string? PaymentTerms { get; set; } // Net30, Net60, Immediate

    // Scope of Work
    [MaxLength(4000)]
    public string? ScopeOfWork { get; set; }

    [MaxLength(2000)]
    public string? Deliverables { get; set; }

    [MaxLength(2000)]
    public string? TermsAndConditions { get; set; }

    [MaxLength(2000)]
    public string? PenaltyClause { get; set; }

    // SLA Terms
    [MaxLength(1000)]
    public string? SlaTerms { get; set; }

    public int? ResponseTimeHours { get; set; }

    public int? ResolutionTimeHours { get; set; }

    // Status
    [MaxLength(30)]
    public string Status { get; set; } = "Draft"; // Draft, Active, Expired, Terminated, Renewed, Cancelled

    public DateTime? ActivatedAt { get; set; }

    public Guid? ActivatedBy { get; set; }

    public DateTime? TerminatedAt { get; set; }

    public Guid? TerminatedBy { get; set; }

    [MaxLength(500)]
    public string? TerminationReason { get; set; }

    // Documents
    [MaxLength(500)]
    public string? ContractDocumentUrl { get; set; }

    [MaxLength(500)]
    public string? SignedCopyUrl { get; set; }

    // Renewal
    public bool RenewalReminderSent { get; set; }

    public DateTime? RenewalReminderSentAt { get; set; }

    public Guid? RenewedContractId { get; set; }

    // Notes
    [MaxLength(2000)]
    public string? Notes { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation
    [ForeignKey("VendorId")]
    public virtual Vendor? Vendor { get; set; }

    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("RenewedContractId")]
    public virtual VendorContract? RenewedContract { get; set; }
}

/// <summary>
/// Vendor documents (licenses, insurance, certificates)
/// </summary>
[Table("VendorDocument")]
public class VendorDocument
{
    [Key]
    public Guid DocumentId { get; set; }

    public Guid VendorId { get; set; }

    public Guid? ContractId { get; set; }

    [Required]
    [MaxLength(200)]
    public string DocumentName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string DocumentType { get; set; } = "Other"; // Contract, License, Insurance, Certificate, ID, GST, PAN, BankStatement, Other

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(500)]
    public string FileUrl { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? FileName { get; set; }

    [MaxLength(50)]
    public string? FileType { get; set; }

    public long? FileSizeBytes { get; set; }

    // Validity
    public DateTime? IssueDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public bool HasExpiry { get; set; }

    public bool ExpiryReminderSent { get; set; }

    // Verification
    public bool IsVerified { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public Guid? VerifiedBy { get; set; }

    [MaxLength(500)]
    public string? VerificationNotes { get; set; }

    // Audit
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Guid? UploadedBy { get; set; }

    public bool IsDeleted { get; set; }

    // Navigation
    [ForeignKey("VendorId")]
    public virtual Vendor? Vendor { get; set; }

    [ForeignKey("ContractId")]
    public virtual VendorContract? Contract { get; set; }

    [ForeignKey("UploadedBy")]
    public virtual User? UploadedByUser { get; set; }
}

/// <summary>
/// Vendor ratings and reviews
/// </summary>
[Table("VendorRating")]
public class VendorRating
{
    [Key]
    public Guid RatingId { get; set; }

    public Guid VendorId { get; set; }

    public Guid SocietyId { get; set; }

    public Guid? WorkOrderId { get; set; }

    public Guid RatedBy { get; set; }

    public Guid? UnitId { get; set; }

    // Rating
    public int OverallRating { get; set; } // 1-5

    public int? QualityRating { get; set; }

    public int? TimelinessRating { get; set; }

    public int? CommunicationRating { get; set; }

    public int? ValueForMoneyRating { get; set; }

    // Review
    [MaxLength(2000)]
    public string? Review { get; set; }

    [MaxLength(500)]
    public string? Pros { get; set; }

    [MaxLength(500)]
    public string? Cons { get; set; }

    public bool WouldRecommend { get; set; }

    // Response
    [MaxLength(1000)]
    public string? VendorResponse { get; set; }

    public DateTime? RespondedAt { get; set; }

    // Moderation
    public bool IsApproved { get; set; } = true;

    public bool IsVisible { get; set; } = true;

    public Guid? ApprovedBy { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("VendorId")]
    public virtual Vendor? Vendor { get; set; }

    [ForeignKey("RatedBy")]
    public virtual User? RatedByUser { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("WorkOrderId")]
    public virtual VendorWorkOrder? WorkOrder { get; set; }
}

/// <summary>
/// Work orders assigned to vendors
/// </summary>
[Table("VendorWorkOrder")]
public class VendorWorkOrder
{
    [Key]
    public Guid WorkOrderId { get; set; }

    public Guid VendorId { get; set; }

    public Guid SocietyId { get; set; }

    public Guid? ContractId { get; set; }

    public Guid? ComplaintId { get; set; }

    [Required]
    [MaxLength(100)]
    public string WorkOrderNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string WorkType { get; set; } = "Maintenance"; // Maintenance, Repair, Installation, Inspection, Cleaning, Other

    [MaxLength(30)]
    public string Priority { get; set; } = "Normal"; // Low, Normal, High, Urgent

    // Location
    public Guid? BuildingId { get; set; }

    public Guid? UnitId { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    // Schedule
    public DateTime? ScheduledDate { get; set; }

    public TimeSpan? ScheduledTime { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? EstimatedHours { get; set; }

    public int? ActualHours { get; set; }

    // Cost
    [Column(TypeName = "decimal(18,2)")]
    public decimal? EstimatedCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ActualCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MaterialCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? LaborCost { get; set; }

    // Status
    [MaxLength(30)]
    public string Status { get; set; } = "Pending"; // Pending, Assigned, InProgress, OnHold, Completed, Cancelled, Verified

    [MaxLength(500)]
    public string? StatusNotes { get; set; }

    // Completion
    [MaxLength(2000)]
    public string? WorkDoneDescription { get; set; }

    [MaxLength(500)]
    public string? BeforePhotoUrl { get; set; }

    [MaxLength(500)]
    public string? AfterPhotoUrl { get; set; }

    // Verification
    public bool IsVerified { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public Guid? VerifiedBy { get; set; }

    [MaxLength(500)]
    public string? VerificationNotes { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation
    [ForeignKey("VendorId")]
    public virtual Vendor? Vendor { get; set; }

    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("ContractId")]
    public virtual VendorContract? Contract { get; set; }

    [ForeignKey("BuildingId")]
    public virtual Building? Building { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    public virtual VendorRating? Rating { get; set; }

    public virtual ICollection<WorkOrderStatusHistory> StatusHistory { get; set; } = new List<WorkOrderStatusHistory>();

    public virtual ICollection<WorkOrderMaterial> Materials { get; set; } = new List<WorkOrderMaterial>();

    public virtual ICollection<WorkOrderLabor> LaborEntries { get; set; } = new List<WorkOrderLabor>();
}

/// <summary>
/// Renewal reminders for vendor contracts and documents
/// </summary>
[Table("VendorRenewalReminder")]
public class VendorRenewalReminder
{
    [Key]
    public Guid ReminderId { get; set; }

    public Guid VendorId { get; set; }

    public Guid SocietyId { get; set; }

    public Guid? ContractId { get; set; }

    public Guid? DocumentId { get; set; }

    [MaxLength(50)]
    public string ReminderType { get; set; } = "ContractExpiry"; // ContractExpiry, DocumentExpiry, LicenseExpiry, InsuranceExpiry

    [MaxLength(200)]
    public string? ItemName { get; set; }

    public DateTime ExpiryDate { get; set; }

    public DateTime ReminderDate { get; set; }

    public int DaysBefore { get; set; }

    // Notification Status
    public bool IsSent { get; set; }

    public DateTime? SentAt { get; set; }

    [MaxLength(200)]
    public string? SentChannels { get; set; } // SMS, Email, Push

    // Response
    public bool IsAcknowledged { get; set; }

    public DateTime? AcknowledgedAt { get; set; }

    public Guid? AcknowledgedBy { get; set; }

    [MaxLength(500)]
    public string? ActionTaken { get; set; }

    // Status
    [MaxLength(30)]
    public string Status { get; set; } = "Pending"; // Pending, Sent, Acknowledged, Renewed, Expired

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("VendorId")]
    public virtual Vendor? Vendor { get; set; }

    [ForeignKey("ContractId")]
    public virtual VendorContract? Contract { get; set; }

    [ForeignKey("DocumentId")]
    public virtual VendorDocument? Document { get; set; }
}

/// <summary>
/// Sequence generator for vendor codes and work order numbers
/// </summary>
[Table("VendorSequence")]
public class VendorSequence
{
    [Key]
    public Guid SequenceId { get; set; }

    public Guid SocietyId { get; set; }

    [MaxLength(30)]
    public string SequenceType { get; set; } = "VendorCode"; // VendorCode, WorkOrder, Contract

    [MaxLength(10)]
    public string? Prefix { get; set; }

    public int CurrentValue { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Work order status history for tracking status changes
/// </summary>
[Table("WorkOrderStatusHistory")]
public class WorkOrderStatusHistory
{
    [Key]
    public Guid HistoryId { get; set; }

    public Guid WorkOrderId { get; set; }

    [MaxLength(30)]
    public string? FromStatus { get; set; }

    [Required]
    [MaxLength(30)]
    public string ToStatus { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    // Work details
    public int? HoursWorked { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? CostIncurred { get; set; }

    // Photos
    [MaxLength(500)]
    public string? PhotoUrl { get; set; }

    // Audit
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public Guid ChangedBy { get; set; }

    // Navigation
    [ForeignKey("WorkOrderId")]
    public virtual VendorWorkOrder? WorkOrder { get; set; }

    [ForeignKey("ChangedBy")]
    public virtual User? ChangedByUser { get; set; }
}

/// <summary>
/// Work order materials used
/// </summary>
[Table("WorkOrderMaterial")]
public class WorkOrderMaterial
{
    [Key]
    public Guid MaterialId { get; set; }

    public Guid WorkOrderId { get; set; }

    [Required]
    [MaxLength(200)]
    public string MaterialName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public int Quantity { get; set; } = 1;

    [MaxLength(30)]
    public string? Unit { get; set; } // Pcs, Kgs, Ltrs, etc.

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalCost { get; set; }

    public bool IsProvidedByVendor { get; set; } = true;

    [MaxLength(100)]
    public string? InvoiceNumber { get; set; }

    [MaxLength(500)]
    public string? InvoiceUrl { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    // Navigation
    [ForeignKey("WorkOrderId")]
    public virtual VendorWorkOrder? WorkOrder { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }
}

/// <summary>
/// Work order labor entries
/// </summary>
[Table("WorkOrderLabor")]
public class WorkOrderLabor
{
    [Key]
    public Guid LaborId { get; set; }

    public Guid WorkOrderId { get; set; }

    [Required]
    [MaxLength(100)]
    public string WorkerName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? WorkerRole { get; set; } // Technician, Helper, Supervisor

    [MaxLength(20)]
    public string? WorkerContact { get; set; }

    public DateTime WorkDate { get; set; }

    public TimeSpan? StartTime { get; set; }

    public TimeSpan? EndTime { get; set; }

    public decimal HoursWorked { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal HourlyRate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalCost { get; set; }

    [MaxLength(500)]
    public string? WorkDescription { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    // Navigation
    [ForeignKey("WorkOrderId")]
    public virtual VendorWorkOrder? WorkOrder { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }
}