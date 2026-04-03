using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Building;

public class CreateBuildingDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(10)]
    public string? BuildingNumber { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 200)]
    public int TotalFloors { get; set; } = 1;

    [StringLength(100)]
    public string? BuildingType { get; set; } = "Residential";

    public DateTime? ConstructionYear { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    public List<CreateWingDto>? Wings { get; set; }
}

public class CreateWingDto
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(10)]
    public string? WingCode { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 200)]
    public int TotalFloors { get; set; } = 1;

    [Range(1, 50)]
    public int UnitsPerFloor { get; set; } = 1;

    [Range(0, 10)]
    public int StartingFloor { get; set; } = 1;

    [StringLength(100)]
    public string? WingType { get; set; }
}

public class UpdateBuildingDto
{
    [StringLength(100, MinimumLength = 1)]
    public string? Name { get; set; }

    [StringLength(10)]
    public string? BuildingNumber { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 200)]
    public int? TotalFloors { get; set; }

    [StringLength(100)]
    public string? BuildingType { get; set; }

    public DateTime? ConstructionYear { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    public bool? IsActive { get; set; }
}

public class UpdateWingDto
{
    [StringLength(50, MinimumLength = 1)]
    public string? Name { get; set; }

    [StringLength(10)]
    public string? WingCode { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 200)]
    public int? TotalFloors { get; set; }

    [Range(1, 50)]
    public int? UnitsPerFloor { get; set; }

    [Range(0, 10)]
    public int? StartingFloor { get; set; }

    [StringLength(100)]
    public string? WingType { get; set; }

    public bool? IsActive { get; set; }
}

public class BuildingDto
{
    public Guid BuildingId { get; set; }
    public Guid SocietyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? BuildingNumber { get; set; }
    public string? Description { get; set; }
    public int TotalFloors { get; set; }
    public int TotalWings { get; set; }
    public int TotalUnits { get; set; }
    public string? BuildingType { get; set; }
    public DateTime? ConstructionYear { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public List<WingDto> Wings { get; set; } = new();
}

public class WingDto
{
    public Guid WingId { get; set; }
    public Guid BuildingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? WingCode { get; set; }
    public string? Description { get; set; }
    public int TotalFloors { get; set; }
    public int UnitsPerFloor { get; set; }
    public int TotalUnits { get; set; }
    public int StartingFloor { get; set; }
    public int EndingFloor { get; set; }
    public string? WingType { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public List<FloorInfoDto> Floors { get; set; } = new();
}

public class FloorInfoDto
{
    public int FloorNumber { get; set; }
    public string FloorName { get; set; } = string.Empty;
    public int UnitsOnFloor { get; set; }
    public List<string> UnitNumbers { get; set; } = new();
}

public class BuildingListDto
{
    public Guid BuildingId { get; set; }
    public Guid SocietyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? BuildingNumber { get; set; }
    public string? BuildingType { get; set; }
    public int TotalFloors { get; set; }
    public int TotalWings { get; set; }
    public int TotalUnits { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

public class WingListDto
{
    public Guid WingId { get; set; }
    public Guid BuildingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? WingCode { get; set; }
    public int TotalFloors { get; set; }
    public int UnitsPerFloor { get; set; }
    public int TotalUnits { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

public class BuildingSearchDto
{
    public string? Name { get; set; }
    public string? BuildingNumber { get; set; }
    public string? BuildingType { get; set; }
    public bool? IsActive { get; set; }
    public int? MinFloors { get; set; }
    public int? MaxFloors { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
}

public class WingSearchDto
{
    public string? Name { get; set; }
    public string? WingCode { get; set; }
    public string? WingType { get; set; }
    public bool? IsActive { get; set; }
    public int? MinFloors { get; set; }
    public int? MaxFloors { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
}

public class BuildingResponseDto
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public BuildingDto? Building { get; set; }
    public List<BuildingListDto>? Buildings { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
}

public class WingResponseDto
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public WingDto? Wing { get; set; }
    public List<WingListDto>? Wings { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
}

public class BuildingStatsDto
{
    public int TotalBuildings { get; set; }
    public int ActiveBuildings { get; set; }
    public int InactiveBuildings { get; set; }
    public int TotalWings { get; set; }
    public int TotalUnits { get; set; }
    public int TotalFloors { get; set; }
    public Dictionary<string, int> BuildingsByType { get; set; } = new();
    public Dictionary<string, int> BuildingsByFloorsRange { get; set; } = new();
    public List<BuildingListDto> RecentBuildings { get; set; } = new();
    public List<BuildingListDto> LargestBuildings { get; set; } = new();
    public double AverageFloorsPerBuilding { get; set; }
    public double AverageUnitsPerBuilding { get; set; }
}

public class BulkWingCreateDto
{
    public List<CreateWingDto> Wings { get; set; } = new();
}

public class FloorPlanDto
{
    public Guid BuildingId { get; set; }
    public Guid? WingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string? WingName { get; set; }
    public List<FloorDetailsDto> Floors { get; set; } = new();
}

public class FloorDetailsDto
{
    public int FloorNumber { get; set; }
    public string FloorName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }
    public List<UnitSummaryDto> Units { get; set; } = new();
}

public class UnitSummaryDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string UnitType { get; set; } = string.Empty;
    public bool IsOccupied { get; set; }
    public string? OwnerName { get; set; }
}