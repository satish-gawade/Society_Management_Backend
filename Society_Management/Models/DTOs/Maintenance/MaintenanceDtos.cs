using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Maintenance;

// Request DTOs
public class CreateMaintenanceSettingDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Base amount must be greater than 0")]
    public decimal BaseAmount { get; set; }
    
    [Required]
    [RegularExpression("^(Monthly|Quarterly|Yearly)$", ErrorMessage = "Charge frequency must be Monthly, Quarterly, or Yearly")]
    public string ChargeFrequency { get; set; } = "Monthly";
    
    [Required]
    [RegularExpression("^(Fixed|PerSqFt|PerUnit)$", ErrorMessage = "Charge type must be Fixed, PerSqFt, or PerUnit")]
    public string ChargeType { get; set; } = "Fixed";
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Rate per sqft must be greater than 0")]
    public decimal? RatePerSqFt { get; set; }
    
    [Required]
    [Range(1, 31, ErrorMessage = "Due day must be between 1 and 31")]
    public int DueDay { get; set; } = 5;
    
    [Range(0, 30, ErrorMessage = "Grace period must be between 0 and 30 days")]
    public int GracePeriodDays { get; set; } = 7;
    
    public bool EnableLateFee { get; set; } = true;
    
    [RegularExpression("^(Fixed|Percentage)$", ErrorMessage = "Late fee type must be Fixed or Percentage")]
    public string LateFeeType { get; set; } = "Fixed";
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Late fee amount must be greater than 0")]
    public decimal? LateFeeAmount { get; set; }
    
    [Range(0.01, 100, ErrorMessage = "Late fee percentage must be between 0.01 and 100")]
    public decimal? LateFeePercentage { get; set; }
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Max late fee must be greater than 0")]
    public decimal? MaxLateFee { get; set; }
    
    [RegularExpression("^(All|Occupied|Owner)$", ErrorMessage = "Applicable to units must be All, Occupied, or Owner")]
    public string ApplicableToUnits { get; set; } = "All";
    
    public bool AutoGenerateBills { get; set; } = true;
    
    [Range(1, 31, ErrorMessage = "Bill generation day must be between 1 and 31")]
    public int BillGenerationDay { get; set; } = 1;
}

public class UpdateMaintenanceSettingDto
{
    [StringLength(100, MinimumLength = 1)]
    public string? Name { get; set; }
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Base amount must be greater than 0")]
    public decimal? BaseAmount { get; set; }
    
    [RegularExpression("^(Monthly|Quarterly|Yearly)$", ErrorMessage = "Charge frequency must be Monthly, Quarterly, or Yearly")]
    public string? ChargeFrequency { get; set; }
    
    [RegularExpression("^(Fixed|PerSqFt|PerUnit)$", ErrorMessage = "Charge type must be Fixed, PerSqFt, or PerUnit")]
    public string? ChargeType { get; set; }
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Rate per sqft must be greater than 0")]
    public decimal? RatePerSqFt { get; set; }
    
    [Range(1, 31, ErrorMessage = "Due day must be between 1 and 31")]
    public int? DueDay { get; set; }
    
    [Range(0, 30, ErrorMessage = "Grace period must be between 0 and 30 days")]
    public int? GracePeriodDays { get; set; }
    
    public bool? EnableLateFee { get; set; }
    
    [RegularExpression("^(Fixed|Percentage)$", ErrorMessage = "Late fee type must be Fixed or Percentage")]
    public string? LateFeeType { get; set; }
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Late fee amount must be greater than 0")]
    public decimal? LateFeeAmount { get; set; }
    
    [Range(0.01, 100, ErrorMessage = "Late fee percentage must be between 0.01 and 100")]
    public decimal? LateFeePercentage { get; set; }
    
    [Range(0.01, double.MaxValue, ErrorMessage = "Max late fee must be greater than 0")]
    public decimal? MaxLateFee { get; set; }
    
    [RegularExpression("^(All|Occupied|Owner)$", ErrorMessage = "Applicable to units must be All, Occupied, or Owner")]
    public string? ApplicableToUnits { get; set; }
    
    public bool? AutoGenerateBills { get; set; }
    
    [Range(1, 31, ErrorMessage = "Bill generation day must be between 1 and 31")]
    public int? BillGenerationDay { get; set; }
    
    public bool? IsActive { get; set; }
}

public class MaintenanceSettingSearchDto : BaseSearchDto
{
    public string? Name { get; set; }
    
    public string? ChargeFrequency { get; set; }
    
    public string? ChargeType { get; set; }
    
    public bool? IsActive { get; set; }
    
    public bool? EnableLateFee { get; set; }
    
    public decimal? MinAmount { get; set; }
    
    public decimal? MaxAmount { get; set; }
    
    public DateTime? CreatedAfter { get; set; }
    
    public DateTime? CreatedBefore { get; set; }
    
    public string SortBy { get; set; } = "CreatedAt";
    
    public bool SortDescending { get; set; } = true;
}

// Response DTOs
public class MaintenanceSettingDto
{
    public Guid SettingId { get; set; }
    public Guid SocietyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BaseAmount { get; set; }
    public string ChargeFrequency { get; set; } = string.Empty;
    public string ChargeType { get; set; } = string.Empty;
    public decimal? RatePerSqFt { get; set; }
    public int DueDay { get; set; }
    public int GracePeriodDays { get; set; }
    public bool EnableLateFee { get; set; }
    public string LateFeeType { get; set; } = string.Empty;
    public decimal? LateFeeAmount { get; set; }
    public decimal? LateFeePercentage { get; set; }
    public decimal? MaxLateFee { get; set; }
    public string ApplicableToUnits { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool AutoGenerateBills { get; set; }
    public int BillGenerationDay { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    
    // Computed properties
    public decimal EffectiveAmount { get; set; }
    public string NextDueDate { get; set; } = string.Empty;
    public int ApplicableUnitsCount { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
}

public class MaintenanceSettingListDto
{
    public Guid SettingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal BaseAmount { get; set; }
    public string ChargeFrequency { get; set; } = string.Empty;
    public string ChargeType { get; set; } = string.Empty;
    public int DueDay { get; set; }
    public bool EnableLateFee { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal? LateFeePercentage { get; set; }
    public bool IsActive { get; set; }
    public bool AutoGenerateBills { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
    public string StatusDisplay { get; set; } = string.Empty;
    public int ApplicableUnitsCount { get; set; }
}

public class MaintenanceSettingResponseDto : BaseResponseDto
{
    public MaintenanceSettingDto? Setting { get; set; }
    public List<MaintenanceSettingDto> Settings { get; set; } = new();
    public List<MaintenanceSettingListDto> SettingsList { get; set; } = new();
    public int TotalRecords { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

// Statistics and Analytics DTOs
public class MaintenanceStatsDto
{
    public int TotalSettings { get; set; }
    public int ActiveSettings { get; set; }
    public int InactiveSettings { get; set; }
    public int SettingsWithLateFee { get; set; }
    public int AutoBillGenerationCount { get; set; }
    public decimal TotalMonthlyCharges { get; set; }
    public decimal AverageMaintenanceAmount { get; set; }
    public Dictionary<string, int> SettingsByFrequency { get; set; } = new();
    public Dictionary<string, int> SettingsByType { get; set; } = new();
    public Dictionary<string, decimal> ChargesByFrequency { get; set; } = new();
    public List<MaintenanceSettingListDto> RecentSettings { get; set; } = new();
    public List<MaintenanceSettingListDto> HighestCharges { get; set; } = new();
}

// Validation DTOs
public class MaintenanceCalculationDto
{
    public Guid SettingId { get; set; }
    public decimal UnitArea { get; set; }
    public string UnitType { get; set; } = string.Empty;
    public DateTime CalculationDate { get; set; }
}

public class MaintenanceCalculationResultDto
{
    public decimal BaseAmount { get; set; }
    public decimal CalculatedAmount { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? LateFeeApplicableDate { get; set; }
    public string CalculationBreakdown { get; set; } = string.Empty;
    public bool IsLateFeeApplicable { get; set; }
}

// Base classes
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