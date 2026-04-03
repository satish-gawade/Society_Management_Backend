using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Unit;

public class CreateUnitDto
{
    [Required]
    [StringLength(20, MinimumLength = 1)]
    public string UnitNumber { get; set; } = string.Empty;

    [Range(0, 200)]
    public int Floor { get; set; } = 1;

    [StringLength(100)]
    public string? UnitType { get; set; }

    [Range(0, 10000)]
    public decimal? CarpetArea { get; set; }

    [Range(0, 10000)]
    public decimal? BuiltUpArea { get; set; }

    [StringLength(50)]
    public string OccupancyStatus { get; set; } = "Vacant";

    public Guid? PrimaryOwnerId { get; set; }

    public Guid? CurrentTenantId { get; set; }

    public DateTime? OccupiedSince { get; set; }

    [Range(0, 1000000)]
    public decimal? MonthlyRent { get; set; }

    [Range(1, 10)]
    public int? Bedrooms { get; set; }

    [Range(1, 10)]
    public int? Bathrooms { get; set; }

    public bool? HasBalcony { get; set; }

    public bool? HasParking { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public Guid? BuildingId { get; set; }

    public Guid? WingId { get; set; }
}

public class UpdateUnitDto
{
    [StringLength(20, MinimumLength = 1)]
    public string? UnitNumber { get; set; }

    [Range(0, 200)]
    public int? Floor { get; set; }

    [StringLength(100)]
    public string? UnitType { get; set; }

    [Range(0, 10000)]
    public decimal? CarpetArea { get; set; }

    [Range(0, 10000)]
    public decimal? BuiltUpArea { get; set; }

    [StringLength(50)]
    public string? OccupancyStatus { get; set; }

    public Guid? PrimaryOwnerId { get; set; }

    public Guid? CurrentTenantId { get; set; }

    public DateTime? OccupiedSince { get; set; }

    [Range(0, 1000000)]
    public decimal? MonthlyRent { get; set; }

    [Range(1, 10)]
    public int? Bedrooms { get; set; }

    [Range(1, 10)]
    public int? Bathrooms { get; set; }

    public bool? HasBalcony { get; set; }

    public bool? HasParking { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
}

public class UnitDto
{
    public Guid UnitId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid? BuildingId { get; set; }
    public Guid? WingId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string? UnitType { get; set; }
    public decimal? CarpetArea { get; set; }
    public decimal? BuiltUpArea { get; set; }
    public string OccupancyStatus { get; set; } = string.Empty;
    public Guid? PrimaryOwnerId { get; set; }
    public Guid? CurrentTenantId { get; set; }
    public DateTime? OccupiedSince { get; set; }
    public decimal? MonthlyRent { get; set; }
    public int? Bedrooms { get; set; }
    public int? Bathrooms { get; set; }
    public bool? HasBalcony { get; set; }
    public bool? HasParking { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public string SocietyName { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? PrimaryOwnerName { get; set; }
    public string? CurrentTenantName { get; set; }
    public string FormattedAddress { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int? OccupancyDuration { get; set; } // in months
    public List<UserSummaryDto> Residents { get; set; } = new();
}

public class UnitListDto
{
    public Guid UnitId { get; set; }
    public Guid SocietyId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string? UnitType { get; set; }
    public string OccupancyStatus { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? PrimaryOwnerName { get; set; }
    public string? CurrentTenantName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string FormattedAddress { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int ResidentCount { get; set; }
}

public class UnitSearchDto
{
    public string? UnitNumber { get; set; }
    public int? Floor { get; set; }
    public string? UnitType { get; set; }
    public string? OccupancyStatus { get; set; }
    public Guid? BuildingId { get; set; }
    public Guid? WingId { get; set; }
    public Guid? PrimaryOwnerId { get; set; }
    public bool? IsActive { get; set; }
    public bool? HasParking { get; set; }
    public bool? HasBalcony { get; set; }
    public int? MinBedrooms { get; set; }
    public int? MaxBedrooms { get; set; }
    public decimal? MinCarpetArea { get; set; }
    public decimal? MaxCarpetArea { get; set; }
    public decimal? MinRent { get; set; }
    public decimal? MaxRent { get; set; }
    public DateTime? OccupiedAfter { get; set; }
    public DateTime? OccupiedBefore { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
}

public class UnitResponseDto
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public UnitDto? Unit { get; set; }
    public List<UnitListDto>? Units { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
}

public class UnitStatsDto
{
    public int TotalUnits { get; set; }
    public int OccupiedUnits { get; set; }
    public int VacantUnits { get; set; }
    public int UnderMaintenanceUnits { get; set; }
    public int ActiveUnits { get; set; }
    public int InactiveUnits { get; set; }
    public Dictionary<string, int> UnitsByType { get; set; } = new();
    public Dictionary<string, int> UnitsByOccupancyStatus { get; set; } = new();
    public Dictionary<int, int> UnitsByFloor { get; set; } = new();
    public Dictionary<string, int> UnitsByBuilding { get; set; } = new();
    public Dictionary<string, int> UnitsByWing { get; set; } = new();
    public decimal? AverageCarpetArea { get; set; }
    public decimal? AverageBuiltUpArea { get; set; }
    public decimal? AverageMonthlyRent { get; set; }
    public int TotalResidents { get; set; }
    public double OccupancyRate { get; set; }
    public List<UnitListDto> RecentUnits { get; set; } = new();
    public List<UnitListDto> LargestUnits { get; set; } = new();
    public List<UnitListDto> HighestRentUnits { get; set; } = new();
}

public class AssignOwnerDto
{
    [Required]
    public Guid UserId { get; set; }
    
    public bool IsPrimaryOwner { get; set; } = true;
    
    public DateTime? AssignmentDate { get; set; }
    
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class ChangeOccupancyDto
{
    [Required]
    [StringLength(50)]
    public string OccupancyStatus { get; set; } = string.Empty;
    
    public Guid? CurrentTenantId { get; set; }
    
    public DateTime? OccupiedSince { get; set; }
    
    public decimal? MonthlyRent { get; set; }
    
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class BulkUnitCreateDto
{
    [Required]
    [StringLength(100)]
    public string UnitNumberPrefix { get; set; } = string.Empty;
    
    [Range(1, 200)]
    public int StartFloor { get; set; } = 1;
    
    [Range(1, 200)]
    public int EndFloor { get; set; } = 1;
    
    [Range(1, 50)]
    public int UnitsPerFloor { get; set; } = 1;
    
    [StringLength(100)]
    public string? UnitType { get; set; }
    
    public decimal? CarpetArea { get; set; }
    
    public decimal? BuiltUpArea { get; set; }
    
    public int? Bedrooms { get; set; }
    
    public int? Bathrooms { get; set; }
    
    public bool? HasBalcony { get; set; }
    
    public bool? HasParking { get; set; }
    
    public Guid? BuildingId { get; set; }
    
    public Guid? WingId { get; set; }
    
    [StringLength(500)]
    public string? Description { get; set; }
}

public class UnitTransferDto
{
    [Required]
    public Guid NewOwnerId { get; set; }
    
    public DateTime? TransferDate { get; set; }
    
    public decimal? TransferAmount { get; set; }
    
    [StringLength(1000)]
    public string? TransferNotes { get; set; }
    
    public bool ClearCurrentTenant { get; set; } = false;
}

public class UserSummaryDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string RelationshipType { get; set; } = string.Empty; // Owner, Tenant, Family Member
    public bool IsPrimary { get; set; }
    public DateTime? MovedInDate { get; set; }
}

public class UnitOccupancyHistoryDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public List<OccupancyPeriodDto> OccupancyHistory { get; set; } = new();
}

public class OccupancyPeriodDto
{
    public Guid? OccupantId { get; set; }
    public string? OccupantName { get; set; }
    public string OccupancyType { get; set; } = string.Empty; // Owner, Tenant
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal? MonthlyRent { get; set; }
    public string Status { get; set; } = string.Empty; // Active, Ended
    public int DurationInMonths { get; set; }
}