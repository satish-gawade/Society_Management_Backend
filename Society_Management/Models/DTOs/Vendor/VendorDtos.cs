using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Vendor;

#region Create/Update DTOs

/// <summary>
/// DTO for registering a new vendor
/// </summary>
public class RegisterVendorDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SubCategory { get; set; }

    public List<string> ServicesOffered { get; set; } = [];

    [MaxLength(50)]
    public string VendorType { get; set; } = "Individual";

    // Contact
    [MaxLength(200)]
    public string? ContactPerson { get; set; }

    [MaxLength(100)]
    public string? Designation { get; set; }

    [MaxLength(20)]
    public string? PrimaryPhone { get; set; }

    [MaxLength(20)]
    public string? SecondaryPhone { get; set; }

    [EmailAddress]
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

    // Emergency Contact
    [MaxLength(100)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(20)]
    public string? EmergencyContactPhone { get; set; }

    // Availability
    public bool IsAvailable24x7 { get; set; }

    public Dictionary<string, string>? WorkingHours { get; set; }

    public List<Guid>? ServiceAreaBuildingIds { get; set; }

    public bool ServiceAllBuildings { get; set; } = true;

    // Preferences
    public bool EnableSmsNotifications { get; set; } = true;

    public bool EnableEmailNotifications { get; set; } = true;

    public int RenewalReminderDays { get; set; } = 30;

    // Notes
    [MaxLength(2000)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? SpecialInstructions { get; set; }

    // Photo (base64)
    public string? ProfilePhotoBase64 { get; set; }

    public string? LogoBase64 { get; set; }
}

/// <summary>
/// DTO for updating vendor details
/// </summary>
public class UpdateVendorDto
{
    [MaxLength(200)]
    public string? Name { get; set; }

    [MaxLength(100)]
    public string? Category { get; set; }

    [MaxLength(100)]
    public string? SubCategory { get; set; }

    public List<string>? ServicesOffered { get; set; }

    [MaxLength(50)]
    public string? VendorType { get; set; }

    // Contact
    [MaxLength(200)]
    public string? ContactPerson { get; set; }

    [MaxLength(100)]
    public string? Designation { get; set; }

    [MaxLength(20)]
    public string? PrimaryPhone { get; set; }

    [MaxLength(20)]
    public string? SecondaryPhone { get; set; }

    [EmailAddress]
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

    // Emergency Contact
    [MaxLength(100)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(20)]
    public string? EmergencyContactPhone { get; set; }

    // Availability
    public bool? IsAvailable24x7 { get; set; }

    public Dictionary<string, string>? WorkingHours { get; set; }

    public List<Guid>? ServiceAreaBuildingIds { get; set; }

    public bool? ServiceAllBuildings { get; set; }

    // Preferences
    public bool? EnableSmsNotifications { get; set; }

    public bool? EnableEmailNotifications { get; set; }

    public int? RenewalReminderDays { get; set; }

    // Notes
    [MaxLength(2000)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? SpecialInstructions { get; set; }

    // Photo (base64)
    public string? ProfilePhotoBase64 { get; set; }

    public string? LogoBase64 { get; set; }
}

/// <summary>
/// DTO for updating vendor status
/// </summary>
public class UpdateVendorStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty; // Active, Inactive, Blacklisted, Suspended

    [MaxLength(500)]
    public string? Reason { get; set; }
}

#endregion

#region Contract DTOs

/// <summary>
/// DTO for creating a vendor contract
/// </summary>
public class CreateVendorContractDto
{
    [Required]
    [MaxLength(200)]
    public string ContractTitle { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? ContractNumber { get; set; }

    [MaxLength(50)]
    public string ContractType { get; set; } = "Service";

    [MaxLength(2000)]
    public string? Description { get; set; }

    // Period
    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    public bool AutoRenew { get; set; }

    // Financial
    [Required]
    [Range(0, double.MaxValue)]
    public decimal ContractValue { get; set; }

    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Monthly";

    public decimal? PaymentAmount { get; set; }

    public int? PaymentDueDay { get; set; }

    public decimal? SecurityDeposit { get; set; }

    [MaxLength(50)]
    public string? PaymentTerms { get; set; }

    // Scope
    [MaxLength(4000)]
    public string? ScopeOfWork { get; set; }

    [MaxLength(2000)]
    public string? Deliverables { get; set; }

    [MaxLength(2000)]
    public string? TermsAndConditions { get; set; }

    [MaxLength(2000)]
    public string? PenaltyClause { get; set; }

    // SLA
    [MaxLength(1000)]
    public string? SlaTerms { get; set; }

    public int? ResponseTimeHours { get; set; }

    public int? ResolutionTimeHours { get; set; }

    // Notes
    [MaxLength(2000)]
    public string? Notes { get; set; }

    // Document (base64)
    public string? ContractDocumentBase64 { get; set; }

    public string? ContractDocumentFileName { get; set; }

    public bool ActivateImmediately { get; set; }
}

/// <summary>
/// DTO for updating a vendor contract
/// </summary>
public class UpdateVendorContractDto
{
    [MaxLength(200)]
    public string? ContractTitle { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    public DateTime? EndDate { get; set; }

    public bool? AutoRenew { get; set; }

    public decimal? ContractValue { get; set; }

    public decimal? PaymentAmount { get; set; }

    public int? PaymentDueDay { get; set; }

    public decimal? SecurityDeposit { get; set; }

    [MaxLength(50)]
    public string? PaymentTerms { get; set; }

    [MaxLength(4000)]
    public string? ScopeOfWork { get; set; }

    [MaxLength(2000)]
    public string? Deliverables { get; set; }

    [MaxLength(2000)]
    public string? TermsAndConditions { get; set; }

    [MaxLength(1000)]
    public string? SlaTerms { get; set; }

    public int? ResponseTimeHours { get; set; }

    public int? ResolutionTimeHours { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO for terminating a contract
/// </summary>
public class TerminateContractDto
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public DateTime? EffectiveDate { get; set; }

    public bool RefundSecurityDeposit { get; set; }
}

/// <summary>
/// DTO for renewing a contract
/// </summary>
public class RenewContractDto
{
    [Required]
    public DateTime NewStartDate { get; set; }

    [Required]
    public DateTime NewEndDate { get; set; }

    public decimal? NewContractValue { get; set; }

    public decimal? NewPaymentAmount { get; set; }

    public bool CopyTerms { get; set; } = true;

    [MaxLength(2000)]
    public string? UpdatedTerms { get; set; }

    public string? NewContractDocumentBase64 { get; set; }
}

/// <summary>
/// Contract response DTO
/// </summary>
public class VendorContractDto
{
    public Guid ContractId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string ContractTitle { get; set; } = string.Empty;
    public string? ContractNumber { get; set; }
    public string ContractType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DurationMonths { get; set; }
    public bool AutoRenew { get; set; }
    public decimal ContractValue { get; set; }
    public string PaymentFrequency { get; set; } = string.Empty;
    public decimal? PaymentAmount { get; set; }
    public int? PaymentDueDay { get; set; }
    public decimal? SecurityDeposit { get; set; }
    public bool SecurityDepositPaid { get; set; }
    public string? PaymentTerms { get; set; }
    public string? ScopeOfWork { get; set; }
    public string? Deliverables { get; set; }
    public string? SlaTerms { get; set; }
    public int? ResponseTimeHours { get; set; }
    public int? ResolutionTimeHours { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? ActivatedAt { get; set; }
    public DateTime? TerminatedAt { get; set; }
    public string? TerminationReason { get; set; }
    public string? ContractDocumentUrl { get; set; }
    public string? SignedCopyUrl { get; set; }
    public int DaysUntilExpiry { get; set; }
    public bool IsExpiringSoon { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
}

#endregion

#region Document DTOs

/// <summary>
/// DTO for uploading vendor document
/// </summary>
public class UploadVendorDocumentDto
{
    [Required]
    [MaxLength(200)]
    public string DocumentName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string DocumentType { get; set; } = "Other";

    [MaxLength(500)]
    public string? Description { get; set; }

    public Guid? ContractId { get; set; }

    public DateTime? IssueDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    [Required]
    public string FileBase64 { get; set; } = string.Empty;

    [Required]
    public string FileName { get; set; } = string.Empty;
}

/// <summary>
/// Document response DTO
/// </summary>
public class VendorDocumentDto
{
    public Guid DocumentId { get; set; }
    public Guid VendorId { get; set; }
    public Guid? ContractId { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileType { get; set; }
    public long? FileSizeBytes { get; set; }
    public string? FileSizeFormatted { get; set; }
    public DateTime? IssueDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool HasExpiry { get; set; }
    public bool IsExpired { get; set; }
    public bool IsExpiringSoon { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public bool IsVerified { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedByName { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? UploadedByName { get; set; }
}

/// <summary>
/// DTO for verifying a document
/// </summary>
public class VerifyDocumentDto
{
    public bool IsVerified { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

#endregion

#region Rating DTOs

/// <summary>
/// DTO for rating a vendor
/// </summary>
public class RateVendorDto
{
    public Guid? WorkOrderId { get; set; }

    [Required]
    [Range(1, 5)]
    public int OverallRating { get; set; }

    [Range(1, 5)]
    public int? QualityRating { get; set; }

    [Range(1, 5)]
    public int? TimelinessRating { get; set; }

    [Range(1, 5)]
    public int? CommunicationRating { get; set; }

    [Range(1, 5)]
    public int? ValueForMoneyRating { get; set; }

    [MaxLength(2000)]
    public string? Review { get; set; }

    [MaxLength(500)]
    public string? Pros { get; set; }

    [MaxLength(500)]
    public string? Cons { get; set; }

    public bool WouldRecommend { get; set; }
}

/// <summary>
/// Vendor rating response DTO
/// </summary>
public class VendorRatingDto
{
    public Guid RatingId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public Guid? WorkOrderId { get; set; }
    public string? WorkOrderNumber { get; set; }
    public int OverallRating { get; set; }
    public int? QualityRating { get; set; }
    public int? TimelinessRating { get; set; }
    public int? CommunicationRating { get; set; }
    public int? ValueForMoneyRating { get; set; }
    public string? Review { get; set; }
    public string? Pros { get; set; }
    public string? Cons { get; set; }
    public bool WouldRecommend { get; set; }
    public string? VendorResponse { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string RatedByName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO for vendor to respond to rating
/// </summary>
public class RespondToRatingDto
{
    [Required]
    [MaxLength(1000)]
    public string Response { get; set; } = string.Empty;
}

#endregion

#region Work Order DTOs

/// <summary>
/// DTO for creating a work order
/// </summary>
public class CreateWorkOrderDto
{
    [Required]
    public Guid VendorId { get; set; }

    public Guid? ContractId { get; set; }

    public Guid? ComplaintId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string WorkType { get; set; } = "Maintenance";

    [MaxLength(30)]
    public string Priority { get; set; } = "Normal";

    public Guid? BuildingId { get; set; }

    public Guid? UnitId { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    public DateTime? ScheduledDate { get; set; }

    public string? ScheduledTime { get; set; }

    public int? EstimatedHours { get; set; }

    public decimal? EstimatedCost { get; set; }

    public string? BeforePhotoBase64 { get; set; }
}

/// <summary>
/// DTO for updating work order status
/// </summary>
public class UpdateWorkOrderStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int? ActualHours { get; set; }

    public decimal? ActualCost { get; set; }

    public decimal? MaterialCost { get; set; }

    public decimal? LaborCost { get; set; }

    [MaxLength(2000)]
    public string? WorkDoneDescription { get; set; }

    public string? AfterPhotoBase64 { get; set; }
}

/// <summary>
/// Work order response DTO
/// </summary>
public class WorkOrderDto
{
    public Guid WorkOrderId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public Guid? ContractId { get; set; }
    public Guid? ComplaintId { get; set; }
    public string WorkOrderNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string WorkType { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public Guid? BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public Guid? UnitId { get; set; }
    public string? UnitNumber { get; set; }
    public string? Location { get; set; }
    public DateTime? ScheduledDate { get; set; }
    public TimeSpan? ScheduledTime { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? EstimatedHours { get; set; }
    public int? ActualHours { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public decimal? MaterialCost { get; set; }
    public decimal? LaborCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? StatusNotes { get; set; }
    public string? WorkDoneDescription { get; set; }
    public string? BeforePhotoUrl { get; set; }
    public string? AfterPhotoUrl { get; set; }
    public bool IsVerified { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedByName { get; set; }
    public bool HasRating { get; set; }
    public int? Rating { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
}

#endregion

#region Response DTOs

/// <summary>
/// Vendor summary response DTO
/// </summary>
public class VendorDto
{
    public Guid VendorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? VendorCode { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public List<string> ServicesOffered { get; set; } = [];
    public string VendorType { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Designation { get; set; }
    public string? PrimaryPhone { get; set; }
    public string? SecondaryPhone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public string? GstNumber { get; set; }
    public string? PanNumber { get; set; }
    public string? RegistrationNumber { get; set; }
    public DateTime? BusinessStartDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? Rating { get; set; }
    public int TotalRatings { get; set; }
    public int CompletedJobs { get; set; }
    public bool IsVerified { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsAvailable24x7 { get; set; }
    public Dictionary<string, string>? WorkingHours { get; set; }
    public string? Notes { get; set; }
    public string? SpecialInstructions { get; set; }
    public bool HasActiveContract { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public int? DaysUntilContractExpiry { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
}

/// <summary>
/// Detailed vendor response with contracts and documents
/// </summary>
public class VendorDetailDto : VendorDto
{
    // Bank Details
    public string? BankName { get; set; }
    public string? BankBranch { get; set; }
    public string? AccountNumber { get; set; }
    public string? IfscCode { get; set; }
    public string? AccountHolderName { get; set; }

    // Emergency Contact
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }

    // Service Areas
    public List<Guid>? ServiceAreaBuildingIds { get; set; }
    public List<string>? ServiceAreaBuildingNames { get; set; }
    public bool ServiceAllBuildings { get; set; }

    // Preferences
    public bool EnableSmsNotifications { get; set; }
    public bool EnableEmailNotifications { get; set; }
    public int RenewalReminderDays { get; set; }

    // Related data
    public VendorContractDto? ActiveContract { get; set; }
    public List<VendorContractDto> Contracts { get; set; } = [];
    public List<VendorDocumentDto> Documents { get; set; } = [];
    public List<VendorRatingDto> RecentRatings { get; set; } = [];
    public List<WorkOrderDto> RecentWorkOrders { get; set; } = [];

    // Statistics
    public VendorStatsDto? Statistics { get; set; }
}

/// <summary>
/// Vendor list item DTO
/// </summary>
public class VendorSummaryDto
{
    public Guid VendorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? VendorCode { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public string VendorType { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? PrimaryPhone { get; set; }
    public string? Email { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? Rating { get; set; }
    public int TotalRatings { get; set; }
    public int CompletedJobs { get; set; }
    public bool IsVerified { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public bool HasActiveContract { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public bool IsContractExpiringSoon { get; set; }
}

/// <summary>
/// Vendor statistics DTO
/// </summary>
public class VendorStatsDto
{
    public int TotalWorkOrders { get; set; }
    public int CompletedWorkOrders { get; set; }
    public int PendingWorkOrders { get; set; }
    public int CancelledWorkOrders { get; set; }
    public decimal CompletionRate { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal AverageRating { get; set; }
    public int TotalRatings { get; set; }
    public int FiveStarRatings { get; set; }
    public int OneStarRatings { get; set; }
    public int RecommendationCount { get; set; }
    public decimal RecommendationRate { get; set; }
    public double AverageResponseTimeHours { get; set; }
    public double AverageCompletionTimeHours { get; set; }
    public int TotalContracts { get; set; }
    public int ActiveContracts { get; set; }
}

#endregion

#region Search & Filter DTOs

/// <summary>
/// DTO for searching vendors
/// </summary>
public class VendorSearchDto
{
    public string? SearchText { get; set; }
    public string? Category { get; set; }
    public string? SubCategory { get; set; }
    public string? VendorType { get; set; }
    public string? Status { get; set; }
    public bool? IsVerified { get; set; }
    public bool? HasActiveContract { get; set; }
    public decimal? MinRating { get; set; }
    public string? City { get; set; }
    public Guid? BuildingId { get; set; }
    public string? SortBy { get; set; } = "Name";
    public bool SortDescending { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Vendor search result DTO
/// </summary>
public class VendorSearchResultDto
{
    public List<VendorSummaryDto> Vendors { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public Dictionary<string, int>? CategoryCounts { get; set; }
    public Dictionary<string, int>? StatusCounts { get; set; }
}

/// <summary>
/// DTO for contract search
/// </summary>
public class ContractSearchDto
{
    public Guid? VendorId { get; set; }
    public string? Status { get; set; }
    public string? ContractType { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool? ExpiringWithinDays { get; set; }
    public int? DaysThreshold { get; set; } = 30;
    public string? SortBy { get; set; } = "EndDate";
    public bool SortDescending { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// DTO for work order search with pagination
/// </summary>
public class WorkOrderSearchDto
{
    public Guid? VendorId { get; set; }
    public Guid? ComplaintId { get; set; }
    public Guid? ContractId { get; set; }
    public Guid? BuildingId { get; set; }
    public Guid? UnitId { get; set; }
    public string? Status { get; set; }
    public List<string>? Statuses { get; set; }
    public string? WorkType { get; set; }
    public string? Priority { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public DateTime? ScheduledFromDate { get; set; }
    public DateTime? ScheduledToDate { get; set; }
    public bool? IsVerified { get; set; }
    public bool? HasRating { get; set; }
    public string? SearchText { get; set; }
    public string? SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

#endregion

#region Renewal Reminder DTOs

/// <summary>
/// Renewal reminder DTO
/// </summary>
public class VendorRenewalReminderDto
{
    public Guid ReminderId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public Guid? ContractId { get; set; }
    public string? ContractTitle { get; set; }
    public Guid? DocumentId { get; set; }
    public string? DocumentName { get; set; }
    public string ReminderType { get; set; } = string.Empty;
    public string? ItemName { get; set; }
    public DateTime ExpiryDate { get; set; }
    public DateTime ReminderDate { get; set; }
    public int DaysBefore { get; set; }
    public int DaysUntilExpiry { get; set; }
    public bool IsSent { get; set; }
    public DateTime? SentAt { get; set; }
    public bool IsAcknowledged { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? ActionTaken { get; set; }
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// DTO for acknowledging a reminder
/// </summary>
public class AcknowledgeReminderDto
{
    [MaxLength(500)]
    public string? ActionTaken { get; set; }
}

/// <summary>
/// Expiring items dashboard DTO
/// </summary>
public class ExpiringItemsDashboardDto
{
    public List<ExpiringContractDto> ExpiringContracts { get; set; } = [];
    public List<ExpiringDocumentDto> ExpiringDocuments { get; set; } = [];
    public int TotalExpiringContracts { get; set; }
    public int TotalExpiringDocuments { get; set; }
    public int ContractsExpiringThisWeek { get; set; }
    public int ContractsExpiringThisMonth { get; set; }
    public int DocumentsExpiringThisWeek { get; set; }
    public int DocumentsExpiringThisMonth { get; set; }
}

/// <summary>
/// Expiring contract summary
/// </summary>
public class ExpiringContractDto
{
    public Guid ContractId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string ContractTitle { get; set; } = string.Empty;
    public DateTime EndDate { get; set; }
    public int DaysUntilExpiry { get; set; }
    public decimal ContractValue { get; set; }
    public bool AutoRenew { get; set; }
    public bool ReminderSent { get; set; }
}

/// <summary>
/// Expiring document summary
/// </summary>
public class ExpiringDocumentDto
{
    public Guid DocumentId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int DaysUntilExpiry { get; set; }
    public bool ReminderSent { get; set; }
}

#endregion

#region Dashboard DTOs

/// <summary>
/// Vendor management dashboard DTO
/// </summary>
public class VendorDashboardDto
{
    public Guid SocietyId { get; set; }

    // Vendor counts
    public int TotalVendors { get; set; }
    public int ActiveVendors { get; set; }
    public int InactiveVendors { get; set; }
    public int BlacklistedVendors { get; set; }
    public int PendingApprovalVendors { get; set; }
    public int VerifiedVendors { get; set; }

    // Contract counts
    public int TotalContracts { get; set; }
    public int ActiveContracts { get; set; }
    public int ExpiringContracts { get; set; }
    public int ExpiredContracts { get; set; }
    public decimal TotalContractValue { get; set; }

    // Work order counts
    public int TotalWorkOrders { get; set; }
    public int PendingWorkOrders { get; set; }
    public int InProgressWorkOrders { get; set; }
    public int CompletedWorkOrders { get; set; }
    public int OverdueWorkOrders { get; set; }

    // Breakdowns
    public Dictionary<string, int> VendorsByCategory { get; set; } = [];
    public Dictionary<string, int> VendorsByStatus { get; set; } = [];
    public Dictionary<string, int> WorkOrdersByStatus { get; set; } = [];

    // Top performers
    public List<VendorSummaryDto> TopRatedVendors { get; set; } = [];
    public List<VendorSummaryDto> MostActiveVendors { get; set; } = [];

    // Alerts
    public List<ExpiringContractDto> UpcomingExpirations { get; set; } = [];
    public List<VendorRenewalReminderDto> PendingReminders { get; set; } = [];

    public DateTime GeneratedAt { get; set; }
}

/// <summary>
/// Vendor categories list DTO
/// </summary>
public class VendorCategoryDto
{
    public string Category { get; set; } = string.Empty;
    public List<string> SubCategories { get; set; } = [];
    public int VendorCount { get; set; }
}

#endregion

#region Registration Response DTOs

/// <summary>
/// Registration response DTO
/// </summary>
public class RegisterVendorResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? VendorId { get; set; }
    public string? VendorCode { get; set; }
    public string? Status { get; set; }
    public List<string> Warnings { get; set; } = [];
}

/// <summary>
/// Contract creation response DTO
/// </summary>
public class CreateContractResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? ContractId { get; set; }
    public string? ContractNumber { get; set; }
    public string? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

/// <summary>
/// Document upload response DTO
/// </summary>
public class UploadDocumentResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? DocumentId { get; set; }
    public string? FileUrl { get; set; }
    public bool? ExpiryReminderScheduled { get; set; }
}

/// <summary>
/// Work order creation response DTO
/// </summary>
public class CreateWorkOrderResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? WorkOrderId { get; set; }
    public string? WorkOrderNumber { get; set; }
    public string? Status { get; set; }
}

#endregion

#region AMC Tracking DTOs

/// <summary>
/// AMC (Annual Maintenance Contract) Dashboard DTO
/// </summary>
public class AmcDashboardDto
{
    public Guid SocietyId { get; set; }
    public DateTime GeneratedAt { get; set; }

    // Contract Overview
    public int TotalAmcContracts { get; set; }
    public int ActiveAmcContracts { get; set; }
    public int ExpiringThisWeek { get; set; }
    public int ExpiringThisMonth { get; set; }
    public int ExpiringNext90Days { get; set; }
    public int ExpiredContracts { get; set; }
    public int PendingRenewalContracts { get; set; }
    public decimal TotalAmcValue { get; set; }
    public decimal MonthlyAmcValue { get; set; }

    // Compliance
    public int ComplianceScore { get; set; }
    public int VendorsWithValidContracts { get; set; }
    public int VendorsWithExpiredContracts { get; set; }
    public int VendorsWithoutContracts { get; set; }
    public int DocumentsExpiringSoon { get; set; }
    public int ExpiredDocuments { get; set; }

    // Auto-Renewal
    public int AutoRenewalEnabledContracts { get; set; }
    public int PendingAutoRenewalApprovals { get; set; }

    // Reminders
    public int PendingReminders { get; set; }
    public int SentRemindersThisMonth { get; set; }
    public int AcknowledgedReminders { get; set; }
    public int UnacknowledgedReminders { get; set; }

    // Breakdown by Category
    public Dictionary<string, AmcCategorySummaryDto> ByCategory { get; set; } = [];

    // Urgency Breakdown
    public List<AmcUrgencyItemDto> CriticalItems { get; set; } = []; // Expiring in 7 days
    public List<AmcUrgencyItemDto> HighPriorityItems { get; set; } = []; // Expiring in 30 days
    public List<AmcUrgencyItemDto> MediumPriorityItems { get; set; } = []; // Expiring in 60 days

    // Trend Data
    public List<AmcMonthlyTrendDto> MonthlyTrends { get; set; } = [];

    // Top Vendors by AMC Value
    public List<AmcVendorSummaryDto> TopVendorsByValue { get; set; } = [];
}

/// <summary>
/// AMC category summary
/// </summary>
public class AmcCategorySummaryDto
{
    public string Category { get; set; } = string.Empty;
    public int TotalContracts { get; set; }
    public int ActiveContracts { get; set; }
    public int ExpiringContracts { get; set; }
    public decimal TotalValue { get; set; }
    public decimal MonthlyValue { get; set; }
}

/// <summary>
/// AMC urgency item - for critical/high/medium priority lists
/// </summary>
public class AmcUrgencyItemDto
{
    public Guid ItemId { get; set; }
    public string ItemType { get; set; } = string.Empty; // Contract, Document
    public string ItemName { get; set; } = string.Empty;
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int DaysUntilExpiry { get; set; }
    public string UrgencyLevel { get; set; } = string.Empty;
    public decimal? ContractValue { get; set; }
    public bool ReminderSent { get; set; }
    public bool Acknowledged { get; set; }
    public string? ActionRequired { get; set; }
}

/// <summary>
/// AMC monthly trend data
/// </summary>
public class AmcMonthlyTrendDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int NewContracts { get; set; }
    public int RenewedContracts { get; set; }
    public int ExpiredContracts { get; set; }
    public int TerminatedContracts { get; set; }
    public decimal TotalValue { get; set; }
}

/// <summary>
/// AMC vendor summary
/// </summary>
public class AmcVendorSummaryDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string? VendorCode { get; set; }
    public string Category { get; set; } = string.Empty;
    public int ActiveContracts { get; set; }
    public decimal TotalContractValue { get; set; }
    public DateTime? NearestExpiry { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public bool HasExpiringSoon { get; set; }
}

/// <summary>
/// AMC compliance report DTO
/// </summary>
public class AmcComplianceReportDto
{
    public Guid SocietyId { get; set; }
    public DateTime GeneratedAt { get; set; }
    public DateTime ReportPeriodStart { get; set; }
    public DateTime ReportPeriodEnd { get; set; }

    // Overall Score
    public int OverallComplianceScore { get; set; }
    public string ComplianceStatus { get; set; } = string.Empty; // Excellent, Good, Fair, Poor, Critical

    // Component Scores
    public int ContractComplianceScore { get; set; }
    public int DocumentComplianceScore { get; set; }
    public int VerificationComplianceScore { get; set; }
    public int RenewalComplianceScore { get; set; }

    // Issues
    public List<AmcComplianceIssueDto> CriticalIssues { get; set; } = [];
    public List<AmcComplianceIssueDto> WarningIssues { get; set; } = [];
    public List<AmcComplianceIssueDto> InfoIssues { get; set; } = [];

    // Vendor Compliance
    public List<VendorComplianceDto> VendorCompliance { get; set; } = [];

    // Recommendations
    public List<string> Recommendations { get; set; } = [];

    // Historical Comparison
    public int? PreviousMonthScore { get; set; }
    public int ScoreChange { get; set; }
    public string ScoreTrend { get; set; } = string.Empty; // Improving, Stable, Declining
}

/// <summary>
/// Compliance issue DTO
/// </summary>
public class AmcComplianceIssueDto
{
    public string IssueType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty; // Critical, Warning, Info
    public string Description { get; set; } = string.Empty;
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public Guid? ContractId { get; set; }
    public string? ContractTitle { get; set; }
    public Guid? DocumentId { get; set; }
    public string? DocumentName { get; set; }
    public string? RecommendedAction { get; set; }
    public DateTime? DueDate { get; set; }
}

/// <summary>
/// Vendor compliance summary
/// </summary>
public class VendorComplianceDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int ComplianceScore { get; set; }
    public bool HasActiveContract { get; set; }
    public bool IsVerified { get; set; }
    public int ValidDocuments { get; set; }
    public int ExpiredDocuments { get; set; }
    public int TotalDocuments { get; set; }
    public List<string> Issues { get; set; } = [];
}

/// <summary>
/// AMC renewal history DTO
/// </summary>
public class AmcRenewalHistoryDto
{
    public Guid ContractId { get; set; }
    public string ContractTitle { get; set; } = string.Empty;
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public int RenewalCount { get; set; }
    public DateTime OriginalStartDate { get; set; }
    public DateTime CurrentEndDate { get; set; }
    public int TotalDurationYears { get; set; }
    public List<ContractRenewalEntryDto> RenewalHistory { get; set; } = [];
}

/// <summary>
/// Contract renewal entry
/// </summary>
public class ContractRenewalEntryDto
{
    public Guid ContractId { get; set; }
    public string? ContractNumber { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal ContractValue { get; set; }
    public decimal? ValueChange { get; set; }
    public decimal? PercentageChange { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? RenewedAt { get; set; }
    public string? RenewedByName { get; set; }
}

/// <summary>
/// AMC calendar view DTO
/// </summary>
public class AmcCalendarDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<AmcCalendarEventDto> Events { get; set; } = [];
}

/// <summary>
/// AMC calendar event
/// </summary>
public class AmcCalendarEventDto
{
    public DateTime Date { get; set; }
    public string EventType { get; set; } = string.Empty; // ContractExpiry, DocumentExpiry, ReminderDue, ContractStart
    public Guid EntityId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string UrgencyLevel { get; set; } = string.Empty;
    public decimal? Value { get; set; }
}

/// <summary>
/// AMC settings DTO
/// </summary>
public class AmcSettingsDto
{
    public Guid SocietyId { get; set; }
    public int[] ReminderDaysBeforeExpiry { get; set; } = [90, 60, 30, 14, 7, 3, 1];
    public bool AutoCreateReminders { get; set; } = true;
    public bool SendSmsReminders { get; set; } = true;
    public bool SendEmailReminders { get; set; } = true;
    public bool SendPushReminders { get; set; } = true;
    public bool NotifyAdminsOnExpiry { get; set; } = true;
    public int DefaultContractDurationMonths { get; set; } = 12;
    public bool RequireDocumentVerification { get; set; } = true;
    public List<string> RequiredDocumentTypes { get; set; } = ["License", "Insurance", "GST"];
}

/// <summary>
/// Update AMC settings DTO
/// </summary>
public class UpdateAmcSettingsDto
{
    public int[]? ReminderDaysBeforeExpiry { get; set; }
    public bool? AutoCreateReminders { get; set; }
    public bool? SendSmsReminders { get; set; }
    public bool? SendEmailReminders { get; set; }
    public bool? SendPushReminders { get; set; }
    public bool? NotifyAdminsOnExpiry { get; set; }
    public int? DefaultContractDurationMonths { get; set; }
    public bool? RequireDocumentVerification { get; set; }
    public List<string>? RequiredDocumentTypes { get; set; }
}

/// <summary>
/// Bulk renewal request DTO
/// </summary>
public class BulkRenewalRequestDto
{
    public List<Guid> ContractIds { get; set; } = [];
    public int ExtensionMonths { get; set; } = 12;
    public decimal? ValueAdjustmentPercentage { get; set; }
    public bool CopyExistingTerms { get; set; } = true;
    public bool SendNotifications { get; set; } = true;
}

/// <summary>
/// Bulk renewal response DTO
/// </summary>
public class BulkRenewalResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<BulkRenewalResultDto> Results { get; set; } = [];
}

/// <summary>
/// Bulk renewal result item
/// </summary>
public class BulkRenewalResultDto
{
    public Guid OldContractId { get; set; }
    public Guid? NewContractId { get; set; }
    public string ContractTitle { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Message { get; set; }
    public DateTime? NewEndDate { get; set; }
    public decimal? NewValue { get; set; }
}

#endregion

#region Work Order Enhanced DTOs

/// <summary>
/// DTO for creating work order from complaint
/// </summary>
public class CreateWorkOrderFromComplaintDto
{
    [Required]
    public Guid ComplaintId { get; set; }

    [Required]
    public Guid VendorId { get; set; }

    public Guid? ContractId { get; set; }

    [MaxLength(200)]
    public string? CustomTitle { get; set; }

    [MaxLength(2000)]
    public string? AdditionalDescription { get; set; }

    [MaxLength(50)]
    public string WorkType { get; set; } = "Repair";

    public DateTime? ScheduledDate { get; set; }

    public string? ScheduledTime { get; set; }

    public int? EstimatedHours { get; set; }

    public decimal? EstimatedCost { get; set; }

    public string? BeforePhotoBase64 { get; set; }

    public bool NotifyResident { get; set; } = true;

    public bool NotifyVendor { get; set; } = true;
}

/// <summary>
/// Work order search result with pagination
/// </summary>
public class WorkOrderSearchResultDto
{
    public List<WorkOrderDto> WorkOrders { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public WorkOrderSummaryStatsDto? Stats { get; set; }
}

/// <summary>
/// Work order summary statistics
/// </summary>
public class WorkOrderSummaryStatsDto
{
    public int TotalWorkOrders { get; set; }
    public int Pending { get; set; }
    public int Assigned { get; set; }
    public int InProgress { get; set; }
    public int OnHold { get; set; }
    public int Completed { get; set; }
    public int Verified { get; set; }
    public int Cancelled { get; set; }
    public decimal TotalEstimatedCost { get; set; }
    public decimal TotalActualCost { get; set; }
    public int TotalEstimatedHours { get; set; }
    public int TotalActualHours { get; set; }
    public double AverageCompletionTimeHours { get; set; }
}

/// <summary>
/// Detailed work order DTO with full info
/// </summary>
public class WorkOrderDetailDto : WorkOrderDto
{
    // Complaint details
    public string? ComplaintNumber { get; set; }
    public string? ComplaintSubject { get; set; }
    public string? ComplaintStatus { get; set; }
    public string? ComplaintUrgency { get; set; }

    // Contract details
    public string? ContractTitle { get; set; }
    public string? ContractNumber { get; set; }

    // Vendor details
    public string? VendorPhone { get; set; }
    public string? VendorEmail { get; set; }
    public string? VendorCategory { get; set; }

    // Resident details
    public string? ResidentName { get; set; }
    public string? ResidentPhone { get; set; }

    // Cost breakdown
    public List<WorkOrderMaterialDto> Materials { get; set; } = [];
    public List<WorkOrderLaborDto> LaborEntries { get; set; } = [];
    public decimal TotalMaterialCost { get; set; }
    public decimal TotalLaborCost { get; set; }

    // Status history
    public List<WorkOrderStatusHistoryDto> StatusHistory { get; set; } = [];

    // SLA info
    public DateTime? SlaDeadline { get; set; }
    public bool IsSlaBreached { get; set; }
    public int? HoursUntilSlaBreach { get; set; }
}

/// <summary>
/// Work order status history DTO
/// </summary>
public class WorkOrderStatusHistoryDto
{
    public Guid HistoryId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? Location { get; set; }
    public int? HoursWorked { get; set; }
    public decimal? CostIncurred { get; set; }
    public string? PhotoUrl { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedByName { get; set; }
}

/// <summary>
/// Work order material DTO
/// </summary>
public class WorkOrderMaterialDto
{
    public Guid MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public string? Unit { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public bool IsProvidedByVendor { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? InvoiceUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Work order labor DTO
/// </summary>
public class WorkOrderLaborDto
{
    public Guid LaborId { get; set; }
    public string WorkerName { get; set; } = string.Empty;
    public string? WorkerRole { get; set; }
    public string? WorkerContact { get; set; }
    public DateTime WorkDate { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public decimal HoursWorked { get; set; }
    public decimal HourlyRate { get; set; }
    public decimal TotalCost { get; set; }
    public string? WorkDescription { get; set; }
}

/// <summary>
/// DTO for adding material to work order
/// </summary>
public class AddWorkOrderMaterialDto
{
    [Required]
    [MaxLength(200)]
    public string MaterialName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;

    [MaxLength(30)]
    public string? Unit { get; set; }

    [Range(0, double.MaxValue)]
    public decimal UnitCost { get; set; }

    public bool IsProvidedByVendor { get; set; } = true;

    [MaxLength(100)]
    public string? InvoiceNumber { get; set; }

    public string? InvoiceBase64 { get; set; }
}

/// <summary>
/// DTO for adding labor entry to work order
/// </summary>
public class AddWorkOrderLaborDto
{
    [Required]
    [MaxLength(100)]
    public string WorkerName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? WorkerRole { get; set; }

    [MaxLength(20)]
    public string? WorkerContact { get; set; }

    [Required]
    public DateTime WorkDate { get; set; }

    public string? StartTime { get; set; }

    public string? EndTime { get; set; }

    [Range(0.1, 24)]
    public decimal HoursWorked { get; set; }

    [Range(0, double.MaxValue)]
    public decimal HourlyRate { get; set; }

    [MaxLength(500)]
    public string? WorkDescription { get; set; }
}

/// <summary>
/// DTO for work order status update with details
/// </summary>
public class UpdateWorkOrderProgressDto
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MaxLength(200)]
    public string? CurrentLocation { get; set; }

    public int? HoursWorkedToday { get; set; }

    public decimal? CostIncurredToday { get; set; }

    public string? ProgressPhotoBase64 { get; set; }

    public bool NotifyResident { get; set; }

    public bool NotifyAdmin { get; set; }
}

/// <summary>
/// DTO for completing work order
/// </summary>
public class CompleteWorkOrderDto
{
    [MaxLength(2000)]
    public string? WorkDoneDescription { get; set; }

    public int? ActualHours { get; set; }

    public decimal? ActualCost { get; set; }

    public decimal? MaterialCost { get; set; }

    public decimal? LaborCost { get; set; }

    public string? AfterPhotoBase64 { get; set; }

    public List<AddWorkOrderMaterialDto>? Materials { get; set; }

    public List<AddWorkOrderLaborDto>? LaborEntries { get; set; }

    [MaxLength(500)]
    public string? CompletionNotes { get; set; }

    public bool NotifyResident { get; set; } = true;

    public bool RequestVerification { get; set; } = true;
}

/// <summary>
/// DTO for verifying work order
/// </summary>
public class VerifyWorkOrderDto
{
    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsApproved { get; set; } = true;

    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    public int? QualityRating { get; set; }

    public bool NotifyVendor { get; set; } = true;

    public bool UpdateComplaintStatus { get; set; } = true;
}

/// <summary>
/// DTO for reassigning work order
/// </summary>
public class ReassignWorkOrderDto
{
    [Required]
    public Guid NewVendorId { get; set; }

    public Guid? NewContractId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    public DateTime? NewScheduledDate { get; set; }

    public string? NewScheduledTime { get; set; }

    public bool NotifyOldVendor { get; set; } = true;

    public bool NotifyNewVendor { get; set; } = true;

    public bool NotifyResident { get; set; } = true;
}

/// <summary>
/// DTO for putting work order on hold
/// </summary>
public class HoldWorkOrderDto
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public DateTime? ExpectedResumeDate { get; set; }

    public bool NotifyResident { get; set; } = true;
}

/// <summary>
/// DTO for cancelling work order
/// </summary>
public class CancelWorkOrderDto
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public bool NotifyVendor { get; set; } = true;

    public bool NotifyResident { get; set; } = true;

    public bool UpdateComplaintStatus { get; set; } = true;
}

/// <summary>
/// Work order dashboard DTO
/// </summary>
public class WorkOrderDashboardDto
{
    public Guid SocietyId { get; set; }
    public DateTime GeneratedAt { get; set; }

    // Overview counts
    public int TotalWorkOrders { get; set; }
    public int TodayWorkOrders { get; set; }
    public int PendingWorkOrders { get; set; }
    public int InProgressWorkOrders { get; set; }
    public int CompletedToday { get; set; }
    public int AwaitingVerification { get; set; }
    public int OnHold { get; set; }
    public int Overdue { get; set; }

    // Financial summary
    public decimal TotalEstimatedCost { get; set; }
    public decimal TotalActualCost { get; set; }
    public decimal CostVariance { get; set; }
    public decimal CostVariancePercentage { get; set; }

    // Time metrics
    public int TotalEstimatedHours { get; set; }
    public int TotalActualHours { get; set; }
    public double AverageCompletionTimeHours { get; set; }
    public double OnTimeCompletionRate { get; set; }

    // By status
    public Dictionary<string, int> ByStatus { get; set; } = [];

    // By work type
    public Dictionary<string, int> ByWorkType { get; set; } = [];

    // By priority
    public Dictionary<string, int> ByPriority { get; set; } = [];

    // By vendor
    public List<VendorWorkOrderSummaryDto> TopVendors { get; set; } = [];

    // Recent work orders
    public List<WorkOrderDto> RecentWorkOrders { get; set; } = [];

    // Overdue work orders
    public List<WorkOrderDto> OverdueWorkOrders { get; set; } = [];

    // Upcoming scheduled
    public List<WorkOrderDto> UpcomingScheduled { get; set; } = [];
}

/// <summary>
/// Vendor work order summary for dashboard
/// </summary>
public class VendorWorkOrderSummaryDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int TotalWorkOrders { get; set; }
    public int Completed { get; set; }
    public int InProgress { get; set; }
    public int Pending { get; set; }
    public decimal TotalCost { get; set; }
    public double AverageCompletionTimeHours { get; set; }
    public decimal AverageRating { get; set; }
    public double OnTimeCompletionRate { get; set; }
}

/// <summary>
/// Work order timeline event DTO
/// </summary>
public class WorkOrderTimelineEventDto
{
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Status { get; set; }
    public DateTime Timestamp { get; set; }
    public string? PerformedByName { get; set; }
    public string? PhotoUrl { get; set; }
    public Dictionary<string, object>? AdditionalData { get; set; }
}

/// <summary>
/// Work order tracking DTO for real-time updates
/// </summary>
public class WorkOrderTrackingDto
{
    public Guid WorkOrderId { get; set; }
    public string WorkOrderNumber { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = string.Empty;
    public string StatusDescription { get; set; } = string.Empty;
    public string? VendorName { get; set; }
    public string? VendorPhone { get; set; }
    public DateTime? ScheduledDate { get; set; }
    public TimeSpan? ScheduledTime { get; set; }
    public DateTime? EstimatedArrival { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CurrentLocation { get; set; }
    public List<WorkOrderTimelineEventDto> Timeline { get; set; } = [];
    public int? EstimatedMinutesToCompletion { get; set; }
    public bool CanBeCancelled { get; set; }
    public bool CanBeRescheduled { get; set; }
}

/// <summary>
/// Work order reschedule DTO
/// </summary>
public class RescheduleWorkOrderDto
{
    [Required]
    public DateTime NewScheduledDate { get; set; }

    public string? NewScheduledTime { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    public bool NotifyVendor { get; set; } = true;

    public bool NotifyResident { get; set; } = true;
}

/// <summary>
/// Work order response for operations
/// </summary>
public class WorkOrderOperationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? WorkOrderId { get; set; }
    public string? WorkOrderNumber { get; set; }
    public string? NewStatus { get; set; }
    public string? PreviousStatus { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool NotificationsSent { get; set; }
    public List<string> Warnings { get; set; } = [];
}

/// <summary>
/// Bulk work order operation DTO
/// </summary>
public class BulkWorkOrderOperationDto
{
    public List<Guid> WorkOrderIds { get; set; } = [];

    [Required]
    public string Operation { get; set; } = string.Empty; // Assign, Cancel, Complete, Verify

    public Guid? VendorId { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool NotifyVendors { get; set; } = true;

    public bool NotifyResidents { get; set; } = true;
}

/// <summary>
/// Bulk work order operation response
/// </summary>
public class BulkWorkOrderOperationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<WorkOrderOperationResponseDto> Results { get; set; } = [];
}

#endregion

#region Vendor Performance Metrics DTOs

/// <summary>
/// Comprehensive vendor performance metrics
/// </summary>
public class VendorPerformanceMetricsDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string VendorCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    // Overall Score (0-100)
    public decimal OverallScore { get; set; }
    public string PerformanceGrade { get; set; } = string.Empty; // A, B, C, D, F
    public string PerformanceRating { get; set; } = string.Empty; // Excellent, Good, Average, Below Average, Poor

    // Work Order Metrics
    public WorkOrderPerformanceDto WorkOrderMetrics { get; set; } = new();

    // Rating Metrics
    public RatingPerformanceDto RatingMetrics { get; set; } = new();

    // Time Metrics
    public TimePerformanceDto TimeMetrics { get; set; } = new();

    // Complaint Metrics
    public ComplaintHandlingMetricsDto ComplaintMetrics { get; set; } = new();

    // Financial Metrics
    public FinancialPerformanceDto FinancialMetrics { get; set; } = new();

    // Contract Metrics
    public ContractPerformanceDto ContractMetrics { get; set; } = new();

    // Score Breakdown
    public PerformanceScoreBreakdownDto ScoreBreakdown { get; set; } = new();
}

/// <summary>
/// Work order performance metrics
/// </summary>
public class WorkOrderPerformanceDto
{
    public int TotalWorkOrders { get; set; }
    public int CompletedOnTime { get; set; }
    public int CompletedLate { get; set; }
    public int PendingWorkOrders { get; set; }
    public int CancelledWorkOrders { get; set; }
    public int RejectedWorkOrders { get; set; }
    public int ReworkRequired { get; set; }

    public decimal CompletionRate { get; set; }
    public decimal OnTimeCompletionRate { get; set; }
    public decimal ReworkRate { get; set; }
    public decimal CancellationRate { get; set; }

    public int FirstTimeFixCount { get; set; }
    public decimal FirstTimeFixRate { get; set; }

    public Dictionary<string, int> ByPriority { get; set; } = new();
    public Dictionary<string, int> ByWorkType { get; set; } = new();
    public Dictionary<string, int> ByStatus { get; set; } = new();
}

/// <summary>
/// Rating performance metrics
/// </summary>
public class RatingPerformanceDto
{
    public decimal AverageOverallRating { get; set; }
    public decimal AverageQualityRating { get; set; }
    public decimal AverageTimelinessRating { get; set; }
    public decimal AverageCommunicationRating { get; set; }
    public decimal AverageProfessionalismRating { get; set; }
    public decimal AverageValueRating { get; set; }

    public int TotalRatings { get; set; }
    public int FiveStarCount { get; set; }
    public int FourStarCount { get; set; }
    public int ThreeStarCount { get; set; }
    public int TwoStarCount { get; set; }
    public int OneStarCount { get; set; }

    public decimal FiveStarPercentage { get; set; }
    public decimal NegativeRatingPercentage { get; set; }

    public int WouldRecommendCount { get; set; }
    public decimal RecommendationRate { get; set; }

    public decimal RatingTrend { get; set; } // Positive = improving, negative = declining
    public string TrendDirection { get; set; } = string.Empty; // Improving, Stable, Declining

    public List<RatingDistributionDto> MonthlyDistribution { get; set; } = [];
}

/// <summary>
/// Rating distribution by month
/// </summary>
public class RatingDistributionDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal AverageRating { get; set; }
    public int RatingCount { get; set; }
}

/// <summary>
/// Time performance metrics
/// </summary>
public class TimePerformanceDto
{
    // Response Time (assignment to start)
    public double AverageResponseTimeHours { get; set; }
    public double MinResponseTimeHours { get; set; }
    public double MaxResponseTimeHours { get; set; }
    public double MedianResponseTimeHours { get; set; }

    // Completion Time (start to completion)
    public double AverageCompletionTimeHours { get; set; }
    public double MinCompletionTimeHours { get; set; }
    public double MaxCompletionTimeHours { get; set; }
    public double MedianCompletionTimeHours { get; set; }

    // Total Turnaround Time (assignment to completion)
    public double AverageTurnaroundTimeHours { get; set; }

    // SLA Performance
    public int TotalSlaTrackedOrders { get; set; }
    public int SlaMetCount { get; set; }
    public int SlaBreachedCount { get; set; }
    public decimal SlaComplianceRate { get; set; }

    // Time by priority
    public Dictionary<string, double> AvgCompletionTimeByPriority { get; set; } = new();
    public Dictionary<string, double> AvgResponseTimeByPriority { get; set; } = new();

    // Trends
    public double ResponseTimeChange { get; set; } // % change from previous period
    public double CompletionTimeChange { get; set; } // % change from previous period
    public string TimeTrendDirection { get; set; } = string.Empty;
}

/// <summary>
/// Complaint handling metrics
/// </summary>
public class ComplaintHandlingMetricsDto
{
    public int TotalComplaintsHandled { get; set; }
    public int ComplaintsResolved { get; set; }
    public int ComplaintsPending { get; set; }
    public int ComplaintsEscalated { get; set; }
    public int ComplaintsReopened { get; set; }

    public decimal ResolutionRate { get; set; }
    public decimal EscalationRate { get; set; }
    public decimal ReopenRate { get; set; }

    public double AverageResolutionTimeHours { get; set; }
    public decimal FirstContactResolutionRate { get; set; }

    public Dictionary<string, int> ByCategory { get; set; } = new();
    public Dictionary<string, int> ByPriority { get; set; } = new();
    public Dictionary<string, decimal> ResolutionRateByCategory { get; set; } = new();

    // Customer satisfaction from complaint feedback
    public decimal AverageComplaintSatisfaction { get; set; }
    public int SatisfiedCustomers { get; set; }
    public int DissatisfiedCustomers { get; set; }
}

/// <summary>
/// Financial performance metrics
/// </summary>
public class FinancialPerformanceDto
{
    public decimal TotalContractValue { get; set; }
    public decimal TotalWorkOrderValue { get; set; }
    public decimal TotalEarnings { get; set; }

    public decimal TotalEstimatedCost { get; set; }
    public decimal TotalActualCost { get; set; }
    public decimal CostVariance { get; set; }
    public decimal CostVariancePercentage { get; set; }

    public decimal TotalMaterialCost { get; set; }
    public decimal TotalLaborCost { get; set; }

    public decimal AverageWorkOrderValue { get; set; }
    public int CostOverrunCount { get; set; }
    public int CostUnderrunCount { get; set; }
    public decimal CostAccuracyRate { get; set; }

    public Dictionary<string, decimal> EarningsByMonth { get; set; } = new();
    public Dictionary<string, decimal> EarningsByWorkType { get; set; } = new();
}

/// <summary>
/// Contract performance metrics
/// </summary>
public class ContractPerformanceDto
{
    public int TotalContracts { get; set; }
    public int ActiveContracts { get; set; }
    public int CompletedContracts { get; set; }
    public int TerminatedContracts { get; set; }
    public int RenewedContracts { get; set; }

    public decimal ContractRenewalRate { get; set; }
    public decimal ContractTerminationRate { get; set; }
    public int AverageContractDurationMonths { get; set; }
    public decimal ContractComplianceRate { get; set; }

    public int ContractsExpiringSoon { get; set; } // Next 30 days
    public int DocumentsExpiringSoon { get; set; }
}

/// <summary>
/// Performance score breakdown
/// </summary>
public class PerformanceScoreBreakdownDto
{
    // Score components (each out of 100)
    public decimal WorkOrderScore { get; set; }
    public decimal RatingScore { get; set; }
    public decimal TimelinessScore { get; set; }
    public decimal ComplaintScore { get; set; }
    public decimal FinancialScore { get; set; }
    public decimal ContractScore { get; set; }

    // Weights
    public decimal WorkOrderWeight { get; set; } = 25;
    public decimal RatingWeight { get; set; } = 25;
    public decimal TimelinessWeight { get; set; } = 20;
    public decimal ComplaintWeight { get; set; } = 15;
    public decimal FinancialWeight { get; set; } = 10;
    public decimal ContractWeight { get; set; } = 5;

    // Weighted contributions
    public decimal WorkOrderContribution { get; set; }
    public decimal RatingContribution { get; set; }
    public decimal TimelinessContribution { get; set; }
    public decimal ComplaintContribution { get; set; }
    public decimal FinancialContribution { get; set; }
    public decimal ContractContribution { get; set; }
}

/// <summary>
/// Vendor performance report with trends
/// </summary>
public class VendorPerformanceReportDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string VendorCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; } = DateTime.UtcNow;
    public string ReportPeriod { get; set; } = string.Empty; // "Last 30 Days", "Last Quarter", "Last Year"
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }

    // Current Period Metrics
    public VendorPerformanceMetricsDto CurrentPeriod { get; set; } = new();

    // Previous Period Comparison
    public VendorPerformanceMetricsDto? PreviousPeriod { get; set; }

    // Trends
    public List<PerformanceTrendPointDto> PerformanceTrends { get; set; } = [];
    public PerformanceComparisonDto? PeriodComparison { get; set; }

    // Highlights & Issues
    public List<string> Strengths { get; set; } = [];
    public List<string> AreasForImprovement { get; set; } = [];
    public List<string> Alerts { get; set; } = [];

    // Recommendations
    public List<string> Recommendations { get; set; } = [];
}

/// <summary>
/// Performance trend data point
/// </summary>
public class PerformanceTrendPointDto
{
    public DateTime Date { get; set; }
    public string Period { get; set; } = string.Empty; // "Week 1", "Jan 2024"
    public decimal OverallScore { get; set; }
    public decimal WorkOrderCompletionRate { get; set; }
    public decimal AverageRating { get; set; }
    public double AvgCompletionTimeHours { get; set; }
    public int WorkOrderCount { get; set; }
    public int ComplaintsHandled { get; set; }
}

/// <summary>
/// Performance comparison between periods
/// </summary>
public class PerformanceComparisonDto
{
    public decimal OverallScoreChange { get; set; }
    public decimal CompletionRateChange { get; set; }
    public decimal RatingChange { get; set; }
    public double ResponseTimeChange { get; set; }
    public double CompletionTimeChange { get; set; }
    public int WorkOrderCountChange { get; set; }
    public decimal EarningsChange { get; set; }

    public string OverallTrend { get; set; } = string.Empty; // Improving, Stable, Declining
    public List<string> ImprovementAreas { get; set; } = [];
    public List<string> DeclineAreas { get; set; } = [];
}

/// <summary>
/// Query parameters for performance metrics
/// </summary>
public class PerformanceMetricsQueryDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Period { get; set; } // Last30Days, LastQuarter, LastYear, Custom
    public bool IncludeComparison { get; set; } = true;
    public bool IncludeTrends { get; set; } = true;
    public bool IncludeBreakdown { get; set; } = true;
}

/// <summary>
/// Vendor comparison DTO
/// </summary>
public class VendorComparisonDto
{
    public Guid SocietyId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string? Category { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public int TotalVendorsCompared { get; set; }
    public List<VendorComparisonItemDto> Vendors { get; set; } = [];
    public VendorComparisonSummaryDto Summary { get; set; } = new();
    public List<VendorRankingDto> Rankings { get; set; } = [];
}

/// <summary>
/// Individual vendor in comparison
/// </summary>
public class VendorComparisonItemDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string VendorCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;

    public decimal OverallScore { get; set; }
    public string Grade { get; set; } = string.Empty;
    public int Rank { get; set; }
    public int RankChange { get; set; } // vs previous period

    // Key metrics
    public int TotalWorkOrders { get; set; }
    public int CompletedWorkOrders { get; set; }
    public decimal CompletionRate { get; set; }
    public decimal OnTimeRate { get; set; }
    public decimal AverageRating { get; set; }
    public int TotalRatings { get; set; }
    public double AvgResponseTimeHours { get; set; }
    public double AvgCompletionTimeHours { get; set; }
    public int ComplaintsHandled { get; set; }
    public decimal ComplaintResolutionRate { get; set; }
    public decimal TotalEarnings { get; set; }

    // Badges/Awards
    public List<string> Badges { get; set; } = []; // "Top Performer", "Quick Response", "Highly Rated"
}

/// <summary>
/// Comparison summary
/// </summary>
public class VendorComparisonSummaryDto
{
    public decimal AverageScore { get; set; }
    public decimal HighestScore { get; set; }
    public decimal LowestScore { get; set; }
    public decimal MedianScore { get; set; }

    public int TopPerformers { get; set; } // Score >= 80
    public int AveragePerformers { get; set; } // Score 60-79
    public int BelowAveragePerformers { get; set; } // Score < 60

    public Guid? TopScoringVendorId { get; set; }
    public string? TopScoringVendorName { get; set; }
    public Guid? MostImprovedVendorId { get; set; }
    public string? MostImprovedVendorName { get; set; }
}

/// <summary>
/// Vendor ranking in different categories
/// </summary>
public class VendorRankingDto
{
    public string Category { get; set; } = string.Empty; // "Overall", "Quality", "Speed", "Rating", "Value"
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public int Rank { get; set; }
    public decimal Score { get; set; }
    public string Metric { get; set; } = string.Empty;
}

/// <summary>
/// Performance trends response
/// </summary>
public class PerformanceTrendsDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string TrendGranularity { get; set; } = string.Empty; // Daily, Weekly, Monthly

    public List<PerformanceTrendPointDto> DataPoints { get; set; } = [];

    // Trend Analysis
    public TrendAnalysisDto OverallScoreTrend { get; set; } = new();
    public TrendAnalysisDto CompletionRateTrend { get; set; } = new();
    public TrendAnalysisDto RatingTrend { get; set; } = new();
    public TrendAnalysisDto ResponseTimeTrend { get; set; } = new();

    // Predictions (simple linear regression)
    public decimal? PredictedNextPeriodScore { get; set; }
    public string? PerformanceOutlook { get; set; } // "Improving", "Stable", "At Risk"
}

/// <summary>
/// Trend analysis for a specific metric
/// </summary>
public class TrendAnalysisDto
{
    public string MetricName { get; set; } = string.Empty;
    public decimal StartValue { get; set; }
    public decimal EndValue { get; set; }
    public decimal ChangeAmount { get; set; }
    public decimal ChangePercentage { get; set; }
    public string Direction { get; set; } = string.Empty; // Up, Down, Stable
    public string Significance { get; set; } = string.Empty; // Significant, Moderate, Minimal
    public decimal AverageValue { get; set; }
    public decimal MaxValue { get; set; }
    public decimal MinValue { get; set; }
}

/// <summary>
/// Leaderboard response
/// </summary>
public class VendorLeaderboardDto
{
    public Guid SocietyId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string Period { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public List<LeaderboardEntryDto> OverallLeaderboard { get; set; } = [];
    public List<LeaderboardEntryDto> QualityLeaderboard { get; set; } = [];
    public List<LeaderboardEntryDto> SpeedLeaderboard { get; set; } = [];
    public List<LeaderboardEntryDto> RatingLeaderboard { get; set; } = [];
    public List<LeaderboardEntryDto> VolumeLeaderboard { get; set; } = [];

    public Dictionary<string, List<LeaderboardEntryDto>> ByCategory { get; set; } = new();
}

/// <summary>
/// Leaderboard entry
/// </summary>
public class LeaderboardEntryDto
{
    public int Rank { get; set; }
    public int PreviousRank { get; set; }
    public int RankChange { get; set; }
    public string RankChangeIcon { get; set; } = string.Empty; // ↑, ↓, →

    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string VendorCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;

    public decimal Score { get; set; }
    public string Grade { get; set; } = string.Empty;

    // Key stats
    public int WorkOrdersCompleted { get; set; }
    public decimal AverageRating { get; set; }
    public double AvgCompletionHours { get; set; }

    public List<string> Badges { get; set; } = [];
}

/// <summary>
/// Performance alert/issue
/// </summary>
public class PerformanceAlertDto
{
    public Guid AlertId { get; set; }
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty; // RatingDrop, DelayedCompletion, HighCancellation, etc.
    public string Severity { get; set; } = string.Empty; // Low, Medium, High, Critical
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;
    public decimal CurrentValue { get; set; }
    public decimal ThresholdValue { get; set; }
    public DateTime DetectedAt { get; set; }
    public bool IsAcknowledged { get; set; }
    public string? ActionTaken { get; set; }
}

/// <summary>
/// Performance alerts response
/// </summary>
public class PerformanceAlertsResponseDto
{
    public Guid SocietyId { get; set; }
    public List<PerformanceAlertDto> Alerts { get; set; } = [];
    public int TotalAlerts { get; set; }
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public int UnacknowledgedCount { get; set; }
}

/// <summary>
/// Performance report export request
/// </summary>
public class PerformanceReportExportDto
{
    public Guid? VendorId { get; set; }
    public string? Category { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    [Required]
    public string Format { get; set; } = "pdf"; // pdf, xlsx, csv

    public bool IncludeCharts { get; set; } = true;
    public bool IncludeDetailedMetrics { get; set; } = true;
    public bool IncludeComparison { get; set; } = true;
    public bool IncludeTrends { get; set; } = true;
    public bool IncludeRecommendations { get; set; } = true;
}

/// <summary>
/// Performance report export response
/// </summary>
public class PerformanceReportExportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeBytes { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

#endregion
