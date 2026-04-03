using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Billing;

// Request DTOs
public class BillGenerationRequestDto
{
    public Guid? MaintenanceSettingId { get; set; }
    public Guid? SocietyId { get; set; }
    public DateTime? ForDate { get; set; }
    public List<Guid>? SpecificUnits { get; set; }
    public bool OverrideExistingBills { get; set; } = false;
}

public class ManualBillGenerationDto
{
    [Required]
    public Guid MaintenanceSettingId { get; set; }
    
    [Required]
    public List<Guid> UnitIds { get; set; } = new();
    
    [Required]
    public DateTime DueDate { get; set; }
    
    public string? Reason { get; set; }
    
    public bool SkipExistingChecks { get; set; } = false;
}

// Response DTOs
public class BillGenerationResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int GeneratedCount { get; set; }
    public int SkippedCount { get; set; }
    public int FailedCount { get; set; }
    public decimal TotalAmount { get; set; }
    public List<BillDto> Bills { get; set; } = new();
    public List<BillGenerationResultDto> Details { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class BillDto
{
    public Guid BillId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid UnitId { get; set; }
    public Guid? MaintenanceSettingId { get; set; }
    public decimal Amount { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? LateFeeApplicableDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BillType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string BillNumber { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    // Computed properties
    public string MaintenanceSettingName { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public bool IsOverdue => Status == "Pending" && DueDate < DateTime.UtcNow.Date;
    public bool IsLateFeeApplicable => LateFeeApplicableDate.HasValue && DateTime.UtcNow > LateFeeApplicableDate.Value;
    public int DaysOverdue => IsOverdue ? (DateTime.UtcNow.Date - DueDate).Days : 0;
    public string StatusDisplay => IsOverdue ? $"Overdue ({DaysOverdue} days)" : Status;
}

public class BillSummaryDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public DateTime GeneratedAt { get; set; }
}

// Statistics and Analytics DTOs
public class BillGenerationStatsDto
{
    public int TotalBills { get; set; }
    public int BillsThisMonth { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal OverdueAmount { get; set; }
    public int AutoGenerationSettings { get; set; }
    public List<BillSummaryDto> RecentBills { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}

public class BillGenerationScheduleDto
{
    public Guid MaintenanceSettingId { get; set; }
    public string SettingName { get; set; } = string.Empty;
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public string ChargeFrequency { get; set; } = string.Empty;
    public int EstimatedBillCount { get; set; }
    public decimal EstimatedAmount { get; set; }
    public int DaysUntilGeneration { get; set; }
    public string TimeUntilGeneration => DaysUntilGeneration switch
    {
        0 => "Today",
        1 => "Tomorrow",
        < 0 => $"{Math.Abs(DaysUntilGeneration)} days ago",
        _ => $"In {DaysUntilGeneration} days"
    };
}

// Event DTOs
public class BillGenerationEventDto
{
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty; // BillsGenerated, BillGenerationFailed, etc.
    public Guid SocietyId { get; set; }
    public Guid? MaintenanceSettingId { get; set; }
    public int GeneratedCount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime GenerationDate { get; set; }
    public List<Guid> BillIds { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

// Search and Filter DTOs
public class BillSearchDto : BaseSearchDto
{
    public Guid? SocietyId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? MaintenanceSettingId { get; set; }
    public string? Status { get; set; }
    public string? BillType { get; set; }
    public string? BillNumber { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public DateTime? DueDateFrom { get; set; }
    public DateTime? DueDateTo { get; set; }
    public DateTime? GeneratedAfter { get; set; }
    public DateTime? GeneratedBefore { get; set; }
    public bool? IsOverdue { get; set; }
    public string SortBy { get; set; } = "GeneratedAt";
    public bool SortDescending { get; set; } = true;
}

public class BillResponseDto : BaseResponseDto
{
    public BillDto? Bill { get; set; }
    public List<BillDto> Bills { get; set; } = new();
    public List<BillSummaryDto> BillsSummary { get; set; } = new();
    public int TotalRecords { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

// Notification DTOs
public class BillNotificationDto
{
    public Guid NotificationId { get; set; }
    public string NotificationType { get; set; } = string.Empty; // BillGenerated, DueReminder, OverdueNotice
    public Guid SocietyId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? BillId { get; set; }
    public string RecipientEmail { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, object> TemplateData { get; set; } = new();
    public DateTime ScheduledAt { get; set; }
    public bool IsSent { get; set; }
    public DateTime? SentAt { get; set; }
    public string? ErrorMessage { get; set; }
}

// Base classes (if not already defined elsewhere)
public class BaseSearchDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class BaseResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
}