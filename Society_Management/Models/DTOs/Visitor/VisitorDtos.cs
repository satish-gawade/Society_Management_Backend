using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Visitor;

#region Visitor Entry DTOs

/// <summary>
/// Request DTO for visitor entry (check-in)
/// </summary>
public class VisitorEntryDto
{
    /// <summary>
    /// Unit ID being visited (flat/apartment)
    /// </summary>
    [Required(ErrorMessage = "Unit ID is required")]
    public Guid UnitId { get; set; }

    /// <summary>
    /// Visitor's full name
    /// </summary>
    [Required(ErrorMessage = "Visitor name is required")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 150 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Visitor's mobile number
    /// </summary>
    [Required(ErrorMessage = "Mobile number is required")]
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Mobile must be 10 digits")]
    public string Mobile { get; set; } = string.Empty;

    /// <summary>
    /// Email address (optional)
    /// </summary>
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(200)]
    public string? Email { get; set; }

    /// <summary>
    /// Photo as base64 encoded string (captured at entry)
    /// </summary>
    public string? PhotoBase64 { get; set; }

    /// <summary>
    /// ID proof type: Aadhaar, PAN, Passport, DrivingLicense, VoterId, Other
    /// </summary>
    [RegularExpression("^(Aadhaar|PAN|Passport|DrivingLicense|VoterId|Other)?$",
        ErrorMessage = "Invalid ID proof type")]
    public string? IdProofType { get; set; }

    /// <summary>
    /// ID proof number (last 4 digits for privacy)
    /// </summary>
    [StringLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Purpose of visit: Delivery, Guest, Service, Vendor, Meeting, Other
    /// </summary>
    [Required(ErrorMessage = "Purpose is required")]
    [RegularExpression("^(Delivery|Guest|Service|Vendor|Meeting|Other)$",
        ErrorMessage = "Purpose must be Delivery, Guest, Service, Vendor, Meeting, or Other")]
    public string Purpose { get; set; } = "Guest";

    /// <summary>
    /// Detailed purpose description
    /// </summary>
    [StringLength(500)]
    public string? PurposeDetails { get; set; }

    /// <summary>
    /// Company/Organization name (for delivery/service)
    /// </summary>
    [StringLength(200)]
    public string? CompanyName { get; set; }

    /// <summary>
    /// Number of visitors in the group
    /// </summary>
    [Range(1, 50, ErrorMessage = "Number of visitors must be between 1 and 50")]
    public int NumberOfVisitors { get; set; } = 1;

    /// <summary>
    /// Additional visitor names (for groups)
    /// </summary>
    [StringLength(1000)]
    public string? AdditionalVisitorNames { get; set; }

    /// <summary>
    /// Vehicle type: Car, Bike, Scooter, Auto, Truck, Van, Other
    /// </summary>
    [RegularExpression("^(Car|Bike|Scooter|Auto|Truck|Van|Other)?$",
        ErrorMessage = "Invalid vehicle type")]
    public string? VehicleType { get; set; }

    /// <summary>
    /// Vehicle registration number
    /// </summary>
    [StringLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// Whether visitor is carrying items
    /// </summary>
    public bool CarryingItems { get; set; } = false;

    /// <summary>
    /// Description of items carried
    /// </summary>
    [StringLength(500)]
    public string? ItemsDescription { get; set; }

    /// <summary>
    /// Entry gate/point
    /// </summary>
    [StringLength(50)]
    public string? EntryGate { get; set; }

    /// <summary>
    /// Special notes
    /// </summary>
    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Pre-approval ID if this is a pre-approved visitor
    /// </summary>
    public Guid? PreApprovalId { get; set; }

    /// <summary>
    /// Frequent visitor ID if this is a registered frequent visitor
    /// </summary>
    public Guid? FrequentVisitorId { get; set; }

    /// <summary>
    /// Body temperature (COVID protocol)
    /// </summary>
    [Range(95.0, 110.0, ErrorMessage = "Temperature must be between 95.0 and 110.0°F")]
    public decimal? BodyTemperature { get; set; }

    /// <summary>
    /// Health declaration completed
    /// </summary>
    public bool HealthDeclarationDone { get; set; } = false;
}

/// <summary>
/// Response DTO for visitor entry
/// </summary>
public class VisitorEntryResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string VisitorName { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string ResidentName { get; set; } = string.Empty;
    public DateTime EntryTime { get; set; }
    public string? EntryGate { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsBlacklisted { get; set; }
    public string? BlacklistReason { get; set; }
    public bool IsPreApproved { get; set; }
    public bool IsFrequentVisitor { get; set; }
    public string? ParkingSlot { get; set; }
    public string? SecurityRemarks { get; set; }
}

/// <summary>
/// Request DTO for visitor exit (check-out)
/// </summary>
public class VisitorExitDto
{
    /// <summary>
    /// Exit gate/point
    /// </summary>
    [StringLength(50)]
    public string? ExitGate { get; set; }

    /// <summary>
    /// Custom exit time (optional, defaults to current time)
    /// </summary>
    public DateTime? ExitTime { get; set; }

    /// <summary>
    /// Whether visitor returned items (if they took any)
    /// </summary>
    public bool ItemsReturned { get; set; } = true;

    /// <summary>
    /// Description of items returned/not returned
    /// </summary>
    [StringLength(500)]
    public string? ItemsReturnedDescription { get; set; }

    /// <summary>
    /// Parking slot freed (if assigned during entry)
    /// </summary>
    [StringLength(30)]
    public string? ParkingSlotFreed { get; set; }

    /// <summary>
    /// Security remarks on exit
    /// </summary>
    [StringLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Force exit even if status is not CheckedIn
    /// </summary>
    public bool ForceExit { get; set; } = false;
}

/// <summary>
/// Response DTO for visitor exit
/// </summary>
public class VisitorExitResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string VisitorName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public string? BuildingName { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime ExitTime { get; set; }
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public string Duration { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string? Purpose { get; set; }
    public bool WasPreApproved { get; set; }
    public bool WasFrequentVisitor { get; set; }
    public string? CheckedInByName { get; set; }
    public string? CheckedOutByName { get; set; }
    public string? SecurityRemarks { get; set; }
}

/// <summary>
/// Bulk exit request for multiple visitors
/// </summary>
public class BulkVisitorExitDto
{
    /// <summary>
    /// List of visitor IDs to check out
    /// </summary>
    [Required]
    public List<Guid> VisitorIds { get; set; } = [];

    /// <summary>
    /// Exit gate/point (applies to all)
    /// </summary>
    [StringLength(50)]
    public string? ExitGate { get; set; }

    /// <summary>
    /// Security remarks (applies to all)
    /// </summary>
    [StringLength(500)]
    public string? SecurityRemarks { get; set; }
}

/// <summary>
/// Response for bulk exit operation
/// </summary>
public class BulkVisitorExitResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<VisitorExitResultDto> Results { get; set; } = [];
}

/// <summary>
/// Individual exit result in bulk operation
/// </summary>
public class VisitorExitResultDto
{
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string VisitorName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime? ExitTime { get; set; }
}

#endregion

#region Visitor Response DTOs

/// <summary>
/// Full visitor details DTO
/// </summary>
public class VisitorDto
{
    public Guid VisitorId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhotoUrl { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string? PurposeDetails { get; set; }
    public string? CompanyName { get; set; }
    public int NumberOfVisitors { get; set; }
    public string? AdditionalVisitorNames { get; set; }
    public bool HasVehicle { get; set; }
    public string? VehicleType { get; set; }
    public string? VehicleNumber { get; set; }
    public string? ParkingSlot { get; set; }
    public bool CarryingItems { get; set; }
    public string? ItemsDescription { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public string? CheckedInByName { get; set; }
    public string? CheckedOutByName { get; set; }
    public bool? ResidentApproved { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? DenialReason { get; set; }
    public bool IsPreApproved { get; set; }
    public bool IsFrequentVisitor { get; set; }
    public string? Notes { get; set; }
    public string? SecurityRemarks { get; set; }
    public bool IsBlacklisted { get; set; }
    public decimal? BodyTemperature { get; set; }
    public string DurationFormatted { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Summary visitor DTO for lists
/// </summary>
public class VisitorSummaryDto
{
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public int NumberOfVisitors { get; set; }
    public bool HasVehicle { get; set; }
    public string? VehicleNumber { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool? ResidentApproved { get; set; }
    public bool IsPreApproved { get; set; }
    public bool IsFrequentVisitor { get; set; }
    public string DurationFormatted { get; set; } = string.Empty;
}

#endregion

#region Search and Filter DTOs

/// <summary>
/// Search/filter DTO for visitors
/// </summary>
public class VisitorSearchDto
{
    public Guid? SocietyId { get; set; }
    public Guid? UnitId { get; set; }
    public string? Status { get; set; }
    public string? Purpose { get; set; }
    public string? SearchText { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool? HasVehicle { get; set; }
    public bool? IsPreApproved { get; set; }
    public bool? IsFrequentVisitor { get; set; }
    public bool? ResidentApproved { get; set; }
    public Guid? CheckedInBy { get; set; }
    public string? EntryGate { get; set; }
    
    // Currently checked in only
    public bool CurrentlyIn { get; set; } = false;
    
    // Pagination
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    
    // Sorting
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; } = true;
}

/// <summary>
/// Paginated response for visitors
/// </summary>
public class VisitorSearchResultDto
{
    public List<VisitorSummaryDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public int CurrentlyInCount { get; set; }
}

#endregion

#region Pre-Approval DTOs

/// <summary>
/// Request DTO for creating visitor pre-approval
/// </summary>
public class CreatePreApprovalDto
{
    /// <summary>
    /// Expected visitor name
    /// </summary>
    [Required(ErrorMessage = "Visitor name is required")]
    [StringLength(150, MinimumLength = 2)]
    public string VisitorName { get; set; } = string.Empty;

    /// <summary>
    /// Expected visitor mobile
    /// </summary>
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Mobile must be 10 digits")]
    public string? VisitorMobile { get; set; }

    /// <summary>
    /// Purpose of expected visit
    /// </summary>
    [Required]
    [RegularExpression("^(Delivery|Guest|Service|Vendor|Meeting|Other)$")]
    public string Purpose { get; set; } = "Guest";

    /// <summary>
    /// Expected date of visit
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
    /// Number of expected visitors
    /// </summary>
    [Range(1, 50)]
    public int ExpectedCount { get; set; } = 1;

    /// <summary>
    /// Vehicle expected
    /// </summary>
    public bool ExpectVehicle { get; set; } = false;

    /// <summary>
    /// Expected vehicle number
    /// </summary>
    [StringLength(30)]
    public string? ExpectedVehicleNumber { get; set; }

    /// <summary>
    /// Special instructions for security
    /// </summary>
    [StringLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Auto-approve entry (no call to resident)
    /// </summary>
    public bool AutoApprove { get; set; } = false;

    /// <summary>
    /// Allow multiple entries on the same day
    /// </summary>
    public bool AllowMultipleEntries { get; set; } = false;

    /// <summary>
    /// Maximum number of times the QR code can be used (0 = unlimited within validity)
    /// </summary>
    [Range(0, 100)]
    public int MaxUsageCount { get; set; } = 1;

    /// <summary>
    /// Send notification to visitor via SMS/WhatsApp
    /// </summary>
    public bool NotifyVisitor { get; set; } = false;

    /// <summary>
    /// Generate QR code image
    /// </summary>
    public bool GenerateQrCode { get; set; } = true;
}

/// <summary>
/// Response DTO for pre-approval with QR code
/// </summary>
public class PreApprovalDto
{
    public Guid PreApprovalId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string VisitorName { get; set; } = string.Empty;
    public string? VisitorMobile { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public DateTime ExpectedDate { get; set; }
    public string? ExpectedTimeFrom { get; set; }
    public string? ExpectedTimeTo { get; set; }
    public int ExpectedCount { get; set; }
    public bool ExpectVehicle { get; set; }
    public string? ExpectedVehicleNumber { get; set; }
    public string? Instructions { get; set; }
    public bool AutoApprove { get; set; }
    public string Status { get; set; } = string.Empty;

    // QR Code fields
    public string AccessToken { get; set; } = string.Empty;
    public string? ShortCode { get; set; }
    public string? QrCodeUrl { get; set; }
    public string? QrCodeBase64 { get; set; }
    public DateTime TokenExpiresAt { get; set; }
    public int MaxUsageCount { get; set; }
    public int CurrentUsageCount { get; set; }
    public bool AllowMultipleEntries { get; set; }
    public int RemainingUsage { get; set; }

    // Status fields
    public string? CreatedByName { get; set; }
    public string? ResidentName { get; set; }
    public string? ResidentMobile { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsUsed { get; set; }
    public bool IsExpired { get; set; }
    public bool IsValid { get; set; }
    public string? ValidationMessage { get; set; }
}

/// <summary>
/// Request DTO for validating QR code/token at gate
/// </summary>
public class ValidatePreApprovalDto
{
    /// <summary>
    /// Access token from QR code
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// Short code for manual entry
    /// </summary>
    public string? ShortCode { get; set; }
}

/// <summary>
/// Response DTO for QR code validation
/// </summary>
public class PreApprovalValidationResultDto
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public string ValidationStatus { get; set; } = string.Empty;
    public Guid? PreApprovalId { get; set; }
    public PreApprovalDto? PreApproval { get; set; }
    public bool CanProceedWithEntry { get; set; }
    public string? DenialReason { get; set; }
    public List<string> Warnings { get; set; } = [];
}

/// <summary>
/// Request DTO for sharing pre-approval with visitor
/// </summary>
public class SharePreApprovalDto
{
    /// <summary>
    /// Share via SMS
    /// </summary>
    public bool ShareViaSms { get; set; } = false;

    /// <summary>
    /// Share via WhatsApp
    /// </summary>
    public bool ShareViaWhatsApp { get; set; } = false;

    /// <summary>
    /// Share via Email
    /// </summary>
    public bool ShareViaEmail { get; set; } = false;

    /// <summary>
    /// Custom message to include
    /// </summary>
    [StringLength(500)]
    public string? CustomMessage { get; set; }
}

/// <summary>
/// Response DTO for share operation
/// </summary>
public class SharePreApprovalResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool SmsSent { get; set; }
    public bool WhatsAppSent { get; set; }
    public bool EmailSent { get; set; }
    public string? ShareableLink { get; set; }
}

#endregion

#region Frequent Visitor DTOs

/// <summary>
/// Request DTO for registering frequent visitor
/// </summary>
public class RegisterFrequentVisitorDto
{
    /// <summary>
    /// Visitor name
    /// </summary>
    [Required(ErrorMessage = "Name is required")]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Mobile number
    /// </summary>
    [Required]
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Mobile must be 10 digits")]
    public string Mobile { get; set; } = string.Empty;

    /// <summary>
    /// Photo as base64 encoded string
    /// </summary>
    public string? PhotoBase64 { get; set; }

    /// <summary>
    /// ID proof type
    /// </summary>
    public string? IdProofType { get; set; }

    /// <summary>
    /// ID proof number
    /// </summary>
    [StringLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Visitor category: DomesticHelp, Driver, Cook, Nanny, Tutor, Gardener, Plumber, Electrician, Other
    /// </summary>
    [Required]
    [RegularExpression("^(DomesticHelp|Driver|Cook|Nanny|Tutor|Gardener|Plumber|Electrician|Other)$")]
    public string Category { get; set; } = "DomesticHelp";

    /// <summary>
    /// Working days (e.g., "Mon,Tue,Wed,Thu,Fri")
    /// </summary>
    [StringLength(50)]
    public string? WorkingDays { get; set; }

    /// <summary>
    /// Expected arrival time (HH:mm)
    /// </summary>
    public string? ExpectedArrivalTime { get; set; }

    /// <summary>
    /// Expected departure time (HH:mm)
    /// </summary>
    public string? ExpectedDepartureTime { get; set; }

    /// <summary>
    /// Whether they have vehicle
    /// </summary>
    public bool HasVehicle { get; set; } = false;

    /// <summary>
    /// Vehicle number
    /// </summary>
    [StringLength(30)]
    public string? VehicleNumber { get; set; }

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
    /// Notes/Instructions
    /// </summary>
    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>
/// Response DTO for frequent visitor
/// </summary>
public class FrequentVisitorDto
{
    public Guid FrequentVisitorId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? WorkingDays { get; set; }
    public string? ExpectedArrivalTime { get; set; }
    public string? ExpectedDepartureTime { get; set; }
    public bool HasVehicle { get; set; }
    public string? VehicleNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
    public bool BackgroundVerified { get; set; }
    public DateTime? VerificationDate { get; set; }
    public int TotalVisits { get; set; }
    public DateTime? LastVisitDate { get; set; }
    public string? Notes { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Request to update frequent visitor status
/// </summary>
public class UpdateFrequentVisitorStatusDto
{
    /// <summary>
    /// New status: Active, Suspended, Terminated
    /// </summary>
    [Required]
    [RegularExpression("^(Active|Suspended|Terminated)$")]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Reason for status change
    /// </summary>
    [StringLength(500)]
    public string? Reason { get; set; }
}

#endregion

#region Blacklist DTOs

/// <summary>
/// Request DTO for adding to blacklist
/// </summary>
public class AddToBlacklistDto
{
    /// <summary>
    /// Mobile number to blacklist
    /// </summary>
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Mobile must be 10 digits")]
    public string? Mobile { get; set; }

    /// <summary>
    /// Name to blacklist
    /// </summary>
    [StringLength(150)]
    public string? Name { get; set; }

    /// <summary>
    /// Vehicle number to blacklist
    /// </summary>
    [StringLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// ID proof number to blacklist
    /// </summary>
    [StringLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Reason for blacklisting
    /// </summary>
    [Required(ErrorMessage = "Reason is required")]
    [StringLength(500, MinimumLength = 10)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Incident date
    /// </summary>
    public DateTime? IncidentDate { get; set; }

    /// <summary>
    /// Photo as base64
    /// </summary>
    public string? PhotoBase64 { get; set; }

    /// <summary>
    /// Is society-wide blacklist (vs unit-specific)
    /// </summary>
    public bool IsSocietyWide { get; set; } = true;

    /// <summary>
    /// Specific unit (if not society-wide)
    /// </summary>
    public Guid? UnitId { get; set; }
}

/// <summary>
/// Response DTO for blacklist entry
/// </summary>
public class BlacklistEntryDto
{
    public Guid BlacklistId { get; set; }
    public string? Mobile { get; set; }
    public string? Name { get; set; }
    public string? VehicleNumber { get; set; }
    public string? IdProofNumber { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime? IncidentDate { get; set; }
    public string? PhotoUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsSocietyWide { get; set; }
    public string? UnitNumber { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

#endregion

#region Approval DTOs

/// <summary>
/// Request DTO for resident to approve/deny visitor
/// </summary>
public class ResidentApprovalDto
{
    /// <summary>
    /// Approve or deny
    /// </summary>
    [Required]
    public bool Approve { get; set; }

    /// <summary>
    /// Denial reason (required if denying)
    /// </summary>
    [StringLength(500)]
    public string? DenialReason { get; set; }

    /// <summary>
    /// Instructions for security
    /// </summary>
    [StringLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Assign parking slot
    /// </summary>
    [StringLength(30)]
    public string? ParkingSlot { get; set; }
}

/// <summary>
/// Response for approval action
/// </summary>
public class ApprovalResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid VisitorId { get; set; }
    public string VisitorName { get; set; } = string.Empty;
    public bool Approved { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

#endregion

#region Statistics DTOs

/// <summary>
/// Visitor statistics DTO
/// </summary>
public class VisitorStatisticsDto
{
    public Guid? SocietyId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    // Overall counts
    public int TotalVisitors { get; set; }
    public int CurrentlyIn { get; set; }
    public int TodayVisitors { get; set; }
    public int TodayCheckouts { get; set; }

    // By purpose
    public Dictionary<string, int> ByPurpose { get; set; } = new();

    // By status
    public int Approved { get; set; }
    public int Denied { get; set; }
    public int PendingApproval { get; set; }

    // Frequent visitors
    public int FrequentVisitorsCount { get; set; }
    public int PreApprovedToday { get; set; }

    // Vehicle stats
    public int WithVehicle { get; set; }
    public Dictionary<string, int> ByVehicleType { get; set; } = new();

    // Time-based
    public double AverageVisitDurationMinutes { get; set; }
    public List<HourlyVisitorCount> HourlyDistribution { get; set; } = [];

    // Top visited units
    public List<UnitVisitorCount> TopVisitedUnits { get; set; } = [];
}

/// <summary>
/// Hourly visitor count
/// </summary>
public class HourlyVisitorCount
{
    public int Hour { get; set; }
    public string TimeRange { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>
/// Unit visitor count
/// </summary>
public class UnitVisitorCount
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public int VisitorCount { get; set; }
}

/// <summary>
/// Gate activity summary
/// </summary>
public class GateActivitySummaryDto
{
    public string GateName { get; set; } = string.Empty;
    public int TotalEntries { get; set; }
    public int TotalExits { get; set; }
    public int CurrentlyIn { get; set; }
    public DateTime? LastEntryTime { get; set; }
    public DateTime? LastExitTime { get; set; }
}

#endregion

#region Quick Entry DTOs

/// <summary>
/// Quick entry for delivery (minimal info)
/// </summary>
public class QuickDeliveryEntryDto
{
    [Required]
    public Guid UnitId { get; set; }

    [Required]
    [StringLength(150)]
    public string DeliveryPersonName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[0-9]{10}$")]
    public string Mobile { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ItemsDescription { get; set; }

    [StringLength(50)]
    public string? EntryGate { get; set; }
}

/// <summary>
/// Quick entry for cab/taxi
/// </summary>
public class QuickCabEntryDto
{
    [Required]
    public Guid UnitId { get; set; }

    [StringLength(150)]
    public string? DriverName { get; set; }

    [RegularExpression(@"^[0-9]{10}$")]
    public string? DriverMobile { get; set; }

    [Required]
    [StringLength(30)]
    public string VehicleNumber { get; set; } = string.Empty;

    [StringLength(100)]
    public string? CabService { get; set; }

    [StringLength(50)]
    public string? EntryGate { get; set; }
}

#endregion

#region QR Scan & Auto-Approve DTOs

/// <summary>
/// Request DTO for scanning QR code at gate
/// </summary>
public class QrScanEntryDto
{
    /// <summary>
    /// QR code content (scanned from camera)
    /// </summary>
    public string? QrContent { get; set; }

    /// <summary>
    /// Access token (from QR code parsing)
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// Short code for manual entry (6-digit code)
    /// </summary>
    public string? ShortCode { get; set; }

    /// <summary>
    /// Photo captured at entry (base64)
    /// </summary>
    public string? PhotoBase64 { get; set; }

    /// <summary>
    /// Actual visitor name (can be different from pre-approved name)
    /// </summary>
    [StringLength(150)]
    public string? ActualVisitorName { get; set; }

    /// <summary>
    /// Actual mobile number
    /// </summary>
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Mobile must be 10 digits")]
    public string? ActualMobile { get; set; }

    /// <summary>
    /// Number of actual visitors
    /// </summary>
    [Range(1, 50)]
    public int? ActualVisitorCount { get; set; }

    /// <summary>
    /// Additional visitor names
    /// </summary>
    [StringLength(500)]
    public string? AdditionalVisitorNames { get; set; }

    /// <summary>
    /// Vehicle type if they have vehicle
    /// </summary>
    [RegularExpression("^(Car|Bike|Scooter|Auto|Truck|Van|Other)?$")]
    public string? VehicleType { get; set; }

    /// <summary>
    /// Vehicle registration number
    /// </summary>
    [StringLength(30)]
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// ID proof type
    /// </summary>
    [RegularExpression("^(Aadhaar|PAN|Passport|DrivingLicense|VoterId|Other)?$")]
    public string? IdProofType { get; set; }

    /// <summary>
    /// ID proof number (last 4 digits)
    /// </summary>
    [StringLength(50)]
    public string? IdProofNumber { get; set; }

    /// <summary>
    /// Carrying items (bags, packages, etc.)
    /// </summary>
    public bool CarryingItems { get; set; } = false;

    /// <summary>
    /// Items description
    /// </summary>
    [StringLength(500)]
    public string? ItemsDescription { get; set; }

    /// <summary>
    /// Entry gate name
    /// </summary>
    [StringLength(50)]
    public string? EntryGate { get; set; }

    /// <summary>
    /// Assigned parking slot
    /// </summary>
    [StringLength(30)]
    public string? ParkingSlot { get; set; }

    /// <summary>
    /// Body temperature reading
    /// </summary>
    [Range(95.0, 105.0)]
    public decimal? BodyTemperature { get; set; }

    /// <summary>
    /// Health declaration completed
    /// </summary>
    public bool HealthDeclarationDone { get; set; } = false;

    /// <summary>
    /// Security guard remarks
    /// </summary>
    [StringLength(500)]
    public string? SecurityRemarks { get; set; }

    /// <summary>
    /// Force entry even if auto-approve is off (requires manual approval)
    /// </summary>
    public bool ForceEntry { get; set; } = false;
}

/// <summary>
/// Response DTO for QR scan entry
/// </summary>
public class QrScanEntryResponseDto
{
    /// <summary>
    /// Whether the scan was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Response message
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Validation status of the QR code
    /// </summary>
    public string ValidationStatus { get; set; } = string.Empty;

    /// <summary>
    /// Whether entry was auto-approved
    /// </summary>
    public bool AutoApproved { get; set; }

    /// <summary>
    /// Whether entry requires resident approval
    /// </summary>
    public bool RequiresApproval { get; set; }

    /// <summary>
    /// Created visitor record ID (if entry was made)
    /// </summary>
    public Guid? VisitorId { get; set; }

    /// <summary>
    /// Generated pass number
    /// </summary>
    public string? PassNumber { get; set; }

    /// <summary>
    /// Entry time
    /// </summary>
    public DateTime? EntryTime { get; set; }

    /// <summary>
    /// Entry gate
    /// </summary>
    public string? EntryGate { get; set; }

    /// <summary>
    /// Pre-approval ID used
    /// </summary>
    public Guid? PreApprovalId { get; set; }

    /// <summary>
    /// Pre-approval details (for display)
    /// </summary>
    public PreApprovalSummaryDto? PreApproval { get; set; }

    /// <summary>
    /// Unit being visited
    /// </summary>
    public string? UnitNumber { get; set; }

    /// <summary>
    /// Building name
    /// </summary>
    public string? BuildingName { get; set; }

    /// <summary>
    /// Resident name
    /// </summary>
    public string? ResidentName { get; set; }

    /// <summary>
    /// Resident mobile (for calling)
    /// </summary>
    public string? ResidentMobile { get; set; }

    /// <summary>
    /// Assigned parking slot
    /// </summary>
    public string? ParkingSlot { get; set; }

    /// <summary>
    /// Any warnings (e.g., outside time window)
    /// </summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>
    /// Instructions from pre-approval
    /// </summary>
    public string? Instructions { get; set; }

    /// <summary>
    /// Denial reason if entry denied
    /// </summary>
    public string? DenialReason { get; set; }

    /// <summary>
    /// Blacklist match found
    /// </summary>
    public bool IsBlacklisted { get; set; }

    /// <summary>
    /// Blacklist reason if found
    /// </summary>
    public string? BlacklistReason { get; set; }
}

/// <summary>
/// Summary of pre-approval for scan response
/// </summary>
public class PreApprovalSummaryDto
{
    public Guid PreApprovalId { get; set; }
    public string VisitorName { get; set; } = string.Empty;
    public string? VisitorMobile { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public DateTime ExpectedDate { get; set; }
    public string? ExpectedTimeFrom { get; set; }
    public string? ExpectedTimeTo { get; set; }
    public int ExpectedCount { get; set; }
    public bool ExpectVehicle { get; set; }
    public string? ExpectedVehicleNumber { get; set; }
    public string? Instructions { get; set; }
    public bool AutoApprove { get; set; }
    public string? CreatedByName { get; set; }
    public int RemainingUsage { get; set; }
}

/// <summary>
/// Quick lookup response for QR scan
/// </summary>
public class QrLookupResponseDto
{
    /// <summary>
    /// Whether the QR code is valid
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Validation message
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Validation status code
    /// </summary>
    public string ValidationStatus { get; set; } = string.Empty;

    /// <summary>
    /// Pre-approval summary (if valid)
    /// </summary>
    public PreApprovalSummaryDto? PreApproval { get; set; }

    /// <summary>
    /// Unit number
    /// </summary>
    public string? UnitNumber { get; set; }

    /// <summary>
    /// Building name
    /// </summary>
    public string? BuildingName { get; set; }

    /// <summary>
    /// Resident name
    /// </summary>
    public string? ResidentName { get; set; }

    /// <summary>
    /// Resident mobile
    /// </summary>
    public string? ResidentMobile { get; set; }

    /// <summary>
    /// Can auto-approve entry
    /// </summary>
    public bool CanAutoApprove { get; set; }

    /// <summary>
    /// Warnings (e.g., outside time window)
    /// </summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>
    /// Fields to auto-fill in entry form
    /// </summary>
    public VisitorAutoFillDto? AutoFill { get; set; }
}

/// <summary>
/// Auto-fill data from pre-approval
/// </summary>
public class VisitorAutoFillDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string VisitorName { get; set; } = string.Empty;
    public string? VisitorMobile { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public int ExpectedCount { get; set; }
    public bool ExpectVehicle { get; set; }
    public string? ExpectedVehicleNumber { get; set; }
    public string? Instructions { get; set; }
    public Guid PreApprovalId { get; set; }
}

#endregion

#region Resident Approval Notification DTOs

/// <summary>
/// Approval request sent to resident for notification
/// </summary>
public class VisitorApprovalRequestDto
{
    public Guid RequestId { get; set; }
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string VisitorName { get; set; } = string.Empty;
    public string VisitorMobile { get; set; } = string.Empty;
    public string? VisitorPhotoUrl { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string? PurposeDetails { get; set; }
    public string? CompanyName { get; set; }
    public int NumberOfVisitors { get; set; }
    public bool HasVehicle { get; set; }
    public string? VehicleType { get; set; }
    public string? VehicleNumber { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime EntryTime { get; set; }
    public string? EntryGate { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsExpired { get; set; }
    public string ApprovalToken { get; set; } = string.Empty;
    public string? ApprovalUrl { get; set; }
}

/// <summary>
/// Request for resident to respond to approval
/// </summary>
public class ResidentApprovalResponseDto
{
    /// <summary>
    /// Approval token from notification
    /// </summary>
    [Required]
    public string ApprovalToken { get; set; } = string.Empty;

    /// <summary>
    /// Approve or reject
    /// </summary>
    [Required]
    public bool Approve { get; set; }

    /// <summary>
    /// Denial reason (required if rejecting)
    /// </summary>
    [StringLength(500)]
    public string? DenialReason { get; set; }

    /// <summary>
    /// Instructions for security guard
    /// </summary>
    [StringLength(500)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Assign parking slot
    /// </summary>
    [StringLength(30)]
    public string? ParkingSlot { get; set; }
}

/// <summary>
/// Result of sending approval notification
/// </summary>
public class SendApprovalNotificationResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid RequestId { get; set; }
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public bool SmsSent { get; set; }
    public bool PushSent { get; set; }
    public bool WhatsAppSent { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? ApprovalUrl { get; set; }
}

/// <summary>
/// Result of resident's approval response
/// </summary>
public class ApprovalActionResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid VisitorId { get; set; }
    public string VisitorName { get; set; } = string.Empty;
    public string PassNumber { get; set; } = string.Empty;
    public bool Approved { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? Instructions { get; set; }
    public string? ParkingSlot { get; set; }
    public string VisitorStatus { get; set; } = string.Empty;
}

/// <summary>
/// Pending approval requests for a resident
/// </summary>
public class PendingApprovalListDto
{
    public int TotalPending { get; set; }
    public int ExpiringSoon { get; set; }
    public List<VisitorApprovalRequestDto> Requests { get; set; } = [];
}

/// <summary>
/// Notification preferences for visitor approvals
/// </summary>
public class VisitorNotificationPreferencesDto
{
    /// <summary>
    /// Enable SMS notifications
    /// </summary>
    public bool EnableSms { get; set; } = true;

    /// <summary>
    /// Enable push notifications
    /// </summary>
    public bool EnablePush { get; set; } = true;

    /// <summary>
    /// Enable WhatsApp notifications
    /// </summary>
    public bool EnableWhatsApp { get; set; } = false;

    /// <summary>
    /// Auto-approve frequent visitors
    /// </summary>
    public bool AutoApproveFrequentVisitors { get; set; } = false;

    /// <summary>
    /// Auto-reject after timeout (minutes, 0 = never)
    /// </summary>
    public int AutoRejectTimeoutMinutes { get; set; } = 0;

    /// <summary>
    /// Send reminder after (minutes, 0 = no reminder)
    /// </summary>
    public int ReminderAfterMinutes { get; set; } = 5;
}

/// <summary>
/// Security guard notification when resident responds
/// </summary>
public class SecurityNotificationDto
{
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string VisitorName { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public bool Approved { get; set; }
    public string? DenialReason { get; set; }
    public string? Instructions { get; set; }
    public string? ParkingSlot { get; set; }
    public string ResidentName { get; set; } = string.Empty;
    public DateTime RespondedAt { get; set; }
}

#endregion

#region Entry/Exit Report DTOs

/// <summary>
/// Request DTO for visitor report with filters
/// </summary>
public class VisitorReportRequestDto
{
    /// <summary>
    /// Society ID (required)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Filter by specific building
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Filter by specific unit (flat)
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Start date for report (required)
    /// </summary>
    [Required]
    public DateTime FromDate { get; set; }

    /// <summary>
    /// End date for report (required)
    /// </summary>
    [Required]
    public DateTime ToDate { get; set; }

    /// <summary>
    /// Filter by visitor status: CheckedIn, CheckedOut, Denied, Pending, All
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Filter by purpose: Delivery, Guest, Service, Vendor, Meeting, Other
    /// </summary>
    public string? Purpose { get; set; }

    /// <summary>
    /// Filter visitors with vehicles only
    /// </summary>
    public bool? HasVehicle { get; set; }

    /// <summary>
    /// Filter by vehicle type
    /// </summary>
    public string? VehicleType { get; set; }

    /// <summary>
    /// Filter by vehicle number (partial match)
    /// </summary>
    public string? VehicleNumber { get; set; }

    /// <summary>
    /// Filter by entry gate
    /// </summary>
    public string? EntryGate { get; set; }

    /// <summary>
    /// Filter by exit gate
    /// </summary>
    public string? ExitGate { get; set; }

    /// <summary>
    /// Filter pre-approved visitors only
    /// </summary>
    public bool? IsPreApproved { get; set; }

    /// <summary>
    /// Filter frequent visitors only
    /// </summary>
    public bool? IsFrequentVisitor { get; set; }

    /// <summary>
    /// Search text for name, mobile, company
    /// </summary>
    public string? SearchText { get; set; }

    /// <summary>
    /// Group by: Day, Week, Month, Hour, Purpose, Gate, Unit
    /// </summary>
    public string? GroupBy { get; set; }

    /// <summary>
    /// Include detailed records (for export)
    /// </summary>
    public bool IncludeDetails { get; set; } = true;

    /// <summary>
    /// Sort by field
    /// </summary>
    public string SortBy { get; set; } = "EntryTime";

    /// <summary>
    /// Sort descending
    /// </summary>
    public bool SortDescending { get; set; } = true;

    /// <summary>
    /// Page number for pagination
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size for pagination
    /// </summary>
    [Range(1, 1000)]
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Visitor report response
/// </summary>
public class VisitorReportResponseDto
{
    public DateTime GeneratedAt { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public VisitorReportSummaryDto Summary { get; set; } = new();
    public VisitorReportAnalyticsDto Analytics { get; set; } = new();
    public List<VisitorGroupedDataDto> GroupedData { get; set; } = [];
    public List<VisitorReportRecordDto> Records { get; set; } = [];
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
}

/// <summary>
/// Report summary statistics
/// </summary>
public class VisitorReportSummaryDto
{
    public int TotalVisitors { get; set; }
    public int TotalEntries { get; set; }
    public int TotalExits { get; set; }
    public int CurrentlyInside { get; set; }
    public int PendingApproval { get; set; }
    public int Denied { get; set; }
    public int UniqueVisitors { get; set; }
    public int PreApprovedCount { get; set; }
    public int FrequentVisitorCount { get; set; }
    public int WithVehicleCount { get; set; }
    public double AverageVisitDurationMinutes { get; set; }
    public double AverageVisitorsPerDay { get; set; }
    public int PeakHour { get; set; }
    public int PeakDayVisitors { get; set; }
    public string? BusiestGate { get; set; }
    public string? MostVisitedUnit { get; set; }
}

/// <summary>
/// Report analytics breakdown
/// </summary>
public class VisitorReportAnalyticsDto
{
    public Dictionary<string, int> ByPurpose { get; set; } = new();
    public Dictionary<string, int> ByStatus { get; set; } = new();
    public Dictionary<string, int> ByVehicleType { get; set; } = new();
    public Dictionary<string, int> ByEntryGate { get; set; } = new();
    public Dictionary<string, int> ByExitGate { get; set; } = new();
    public List<HourlyVisitorCount> HourlyDistribution { get; set; } = [];
    public List<DailyVisitorCount> DailyDistribution { get; set; } = [];
    public Dictionary<string, int> ByDayOfWeek { get; set; } = new();
    public List<UnitVisitorCount> TopVisitedUnits { get; set; } = [];
    public List<TopVisitorDto> TopVisitors { get; set; } = [];
    public List<TopCompanyDto> TopCompanies { get; set; } = [];
}

/// <summary>
/// Daily visitor count
/// </summary>
public class DailyVisitorCount
{
    public DateTime Date { get; set; }
    public string DateLabel { get; set; } = string.Empty;
    public int TotalEntries { get; set; }
    public int TotalExits { get; set; }
    public int NetVisitors { get; set; }
}

/// <summary>
/// Top visitor (repeat)
/// </summary>
public class TopVisitorDto
{
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public int VisitCount { get; set; }
    public string? CompanyName { get; set; }
    public DateTime LastVisit { get; set; }
}

/// <summary>
/// Top company
/// </summary>
public class TopCompanyDto
{
    public string CompanyName { get; set; } = string.Empty;
    public int VisitCount { get; set; }
    public string MostCommonPurpose { get; set; } = string.Empty;
}

/// <summary>
/// Grouped data for reports
/// </summary>
public class VisitorGroupedDataDto
{
    public string GroupKey { get; set; } = string.Empty;
    public string GroupLabel { get; set; } = string.Empty;
    public int Count { get; set; }
    public int Entries { get; set; }
    public int Exits { get; set; }
    public double AverageDuration { get; set; }
    public Dictionary<string, int> SubBreakdown { get; set; } = new();
}

/// <summary>
/// Individual visitor record for report
/// </summary>
public class VisitorReportRecordDto
{
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhotoUrl { get; set; }
    public string? IdProofType { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string? PurposeDetails { get; set; }
    public string? CompanyName { get; set; }
    public int NumberOfVisitors { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? ResidentName { get; set; }
    public bool HasVehicle { get; set; }
    public string? VehicleType { get; set; }
    public string? VehicleNumber { get; set; }
    public string? ParkingSlot { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int? DurationMinutes { get; set; }
    public string? DurationFormatted { get; set; }
    public bool IsPreApproved { get; set; }
    public bool IsFrequentVisitor { get; set; }
    public bool? ResidentApproved { get; set; }
    public string? ApprovedByName { get; set; }
    public string? CheckedInByName { get; set; }
    public string? CheckedOutByName { get; set; }
    public string? SecurityRemarks { get; set; }
}

/// <summary>
/// Export request DTO
/// </summary>
public class VisitorReportExportRequestDto : VisitorReportRequestDto
{
    /// <summary>
    /// Export format: CSV, XLSX
    /// </summary>
    [Required]
    [RegularExpression("^(CSV|XLSX)$", ErrorMessage = "Format must be CSV or XLSX")]
    public string Format { get; set; } = "CSV";

    /// <summary>
    /// Include summary sheet (XLSX only)
    /// </summary>
    public bool IncludeSummary { get; set; } = true;

    /// <summary>
    /// Include analytics sheet (XLSX only)
    /// </summary>
    public bool IncludeAnalytics { get; set; } = true;

    /// <summary>
    /// Columns to include in export
    /// </summary>
    public List<string>? Columns { get; set; }
}

/// <summary>
/// Export response DTO
/// </summary>
public class VisitorReportExportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public byte[]? FileContent { get; set; }
    public string? DownloadUrl { get; set; }
    public int RecordCount { get; set; }
    public DateTime GeneratedAt { get; set; }
}

/// <summary>
/// Compliance report for auditing
/// </summary>
public class VisitorComplianceReportDto
{
    public DateTime ReportDate { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int TotalVisits { get; set; }
    public int WithoutIdVerification { get; set; }
    public int LongDurationVisits { get; set; }
    public int AfterHoursEntries { get; set; }
    public int DeniedEntries { get; set; }
    public int BlacklistHits { get; set; }
    public int MissingExitRecords { get; set; }
    public int ApprovalTimeouts { get; set; }
    public int ComplianceScore { get; set; }
    public List<ComplianceFindingDto> Findings { get; set; } = [];
}

/// <summary>
/// Individual compliance finding
/// </summary>
public class ComplianceFindingDto
{
    public string Category { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Count { get; set; }
    public List<Guid> AffectedVisitorIds { get; set; } = [];
}

#endregion
