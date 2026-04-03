using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Unit;

/// <summary>
/// DTO for posting occupancy changes
/// </summary>
public class OccupancyChangeDto
{
    [Required(ErrorMessage = "Occupancy status is required")]
    [StringLength(50, ErrorMessage = "Occupancy status cannot exceed 50 characters")]
    public string OccupancyStatus { get; set; } = string.Empty; // Vacant, OwnerOccupied, TenantOccupied, UnderMaintenance

    public Guid? NewOwnerId { get; set; }

    public Guid? NewTenantId { get; set; }

    public DateTime? OccupiedSince { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Monthly rent must be a positive value")]
    public decimal? MonthlyRent { get; set; }

    [StringLength(50, ErrorMessage = "Change type cannot exceed 50 characters")]
    public string? ChangeType { get; set; } // OwnerChange, TenantChange, StatusChange, NewOccupancy, Vacancy

    [StringLength(500, ErrorMessage = "Change reason cannot exceed 500 characters")]
    public string? ChangeReason { get; set; }

    [StringLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
    public string? Notes { get; set; }

    public bool SendNotification { get; set; } = true;
}

/// <summary>
/// DTO for occupancy change response
/// </summary>
public class OccupancyChangeResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public UnitDto? Unit { get; set; }
    public OccupancyHistoryDto? HistoryEntry { get; set; }
}

/// <summary>
/// DTO for occupancy history entry
/// </summary>
public class OccupancyHistoryDto
{
    public Guid OccupancyHistoryId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public Guid? PreviousOwnerId { get; set; }
    public string? PreviousOwnerName { get; set; }
    public Guid? NewOwnerId { get; set; }
    public string? NewOwnerName { get; set; }
    public Guid? PreviousTenantId { get; set; }
    public string? PreviousTenantName { get; set; }
    public Guid? NewTenantId { get; set; }
    public string? NewTenantName { get; set; }
    public string PreviousOccupancyStatus { get; set; } = string.Empty;
    public string NewOccupancyStatus { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public DateTime? PreviousOccupiedSince { get; set; }
    public DateTime? NewOccupiedSince { get; set; }
    public decimal? PreviousMonthlyRent { get; set; }
    public decimal? NewMonthlyRent { get; set; }
    public string? ChangeReason { get; set; }
    public string? Notes { get; set; }
    public DateTime ChangeDate { get; set; }
    public Guid? ChangedBy { get; set; }
    public string? ChangedByName { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}

/// <summary>
/// DTO for occupancy history search and filtering
/// </summary>
public class OccupancyHistorySearchDto
{
    public Guid? UnitId { get; set; }
    public Guid? UserId { get; set; } // Search for specific user involvement (as owner or tenant)
    public string? OccupancyStatus { get; set; }
    public string? ChangeType { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public Guid? ChangedBy { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "ChangeDate";
    public bool SortDescending { get; set; } = true;
}

/// <summary>
/// DTO for occupancy history response
/// </summary>
public class OccupancyHistoryResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<OccupancyHistoryDto> History { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public OccupancyStatsDto? Stats { get; set; }
}

/// <summary>
/// DTO for occupancy statistics
/// </summary>
public class OccupancyStatsDto
{
    public int TotalOccupancyChanges { get; set; }
    public Dictionary<string, int> ChangesByType { get; set; } = new();
    public Dictionary<string, int> ChangesByStatus { get; set; } = new();
    public Dictionary<string, int> ChangesThisMonth { get; set; } = new();
    public Dictionary<string, int> ChangesThisYear { get; set; } = new();
    public decimal AverageRentChange { get; set; }
    public int UnitsWithOwnerChanges { get; set; }
    public int UnitsWithTenantChanges { get; set; }
    public int UnitsVacatedThisMonth { get; set; }
    public int UnitsOccupiedThisMonth { get; set; }
    public List<OccupancyHistoryDto> RecentChanges { get; set; } = new();
}

/// <summary>
/// DTO for available occupancy statuses
/// </summary>
public class OccupancyStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool RequiresOwner { get; set; }
    public bool RequiresTenant { get; set; }
    public bool AllowsRent { get; set; }
}

/// <summary>
/// DTO for bulk occupancy changes
/// </summary>
public class BulkOccupancyChangeDto
{
    public List<Guid> UnitIds { get; set; } = new();
    public string OccupancyStatus { get; set; } = string.Empty;
    public string? ChangeReason { get; set; }
    public string? Notes { get; set; }
    public DateTime? EffectiveDate { get; set; }
}

/// <summary>
/// DTO for occupancy change validation
/// </summary>
public class OccupancyChangeValidationDto
{
    public Guid UnitId { get; set; }
    public string NewOccupancyStatus { get; set; } = string.Empty;
    public Guid? NewOwnerId { get; set; }
    public Guid? NewTenantId { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public bool IsValid => !ValidationErrors.Any();
}