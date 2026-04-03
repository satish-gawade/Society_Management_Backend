using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Import;

/// <summary>
/// DTO for bulk property import request
/// </summary>
public class BulkPropertyImportDto
{
    [Required]
    public IFormFile CsvFile { get; set; } = null!;

    public bool SkipDuplicates { get; set; } = true;

    public bool UpdateExisting { get; set; } = false;

    public bool ValidateOnly { get; set; } = false;

    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>
/// CSV record structure for property import
/// </summary>
public class PropertyImportCsvRecord
{
    public string? BuildingName { get; set; }
    public string? BuildingCode { get; set; }
    public string? BuildingDescription { get; set; }
    public string? BuildingAddress { get; set; }
    public int? BuildingFloors { get; set; }
    public string? WingName { get; set; }
    public string? WingCode { get; set; }
    public string? WingDescription { get; set; }
    public string? UnitNumber { get; set; }
    public int? Floor { get; set; }
    public string? UnitType { get; set; } // 1BHK, 2BHK, 3BHK, etc.
    public decimal? CarpetArea { get; set; }
    public decimal? BuiltUpArea { get; set; }
    public int? Bedrooms { get; set; }
    public int? Bathrooms { get; set; }
    public string? HasBalcony { get; set; } // Yes/No
    public string? HasParking { get; set; } // Yes/No
    public string? OccupancyStatus { get; set; } // Vacant, Occupied, UnderMaintenance
    public decimal? MonthlyRent { get; set; }
    public string? OwnerMobile { get; set; }
    public string? OwnerEmail { get; set; }
    public string? TenantMobile { get; set; }
    public string? TenantEmail { get; set; }
    public string? Description { get; set; }
    public string? IsActive { get; set; } // Yes/No
}

/// <summary>
/// DTO for property import result
/// </summary>
public class PropertyImportDto
{
    public Guid? BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string? BuildingCode { get; set; }
    public Guid? WingId { get; set; }
    public string? WingName { get; set; }
    public string? WingCode { get; set; }
    public Guid? UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string? UnitType { get; set; }
    public decimal? CarpetArea { get; set; }
    public decimal? BuiltUpArea { get; set; }
    public string ImportStatus { get; set; } = string.Empty; // Success, Warning, Error, Skipped
    public List<string> Messages { get; set; } = new();
}

/// <summary>
/// DTO for property import response
/// </summary>
public class PropertyImportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? ImportHistoryId { get; set; }
    public int TotalRecords { get; set; }
    public int ProcessedRecords { get; set; }
    public int SuccessfulImports { get; set; }
    public int Warnings { get; set; }
    public int Errors { get; set; }
    public int Skipped { get; set; }
    public PropertyImportStatsDto Stats { get; set; } = new();
    public List<PropertyImportDto> Results { get; set; } = new();
    public List<string> ValidationErrors { get; set; } = new();
    public string? CsvDownloadUrl { get; set; }
}

/// <summary>
/// DTO for property import statistics
/// </summary>
public class PropertyImportStatsDto
{
    public int BuildingsCreated { get; set; }
    public int BuildingsUpdated { get; set; }
    public int WingsCreated { get; set; }
    public int WingsUpdated { get; set; }
    public int UnitsCreated { get; set; }
    public int UnitsUpdated { get; set; }
    public int DuplicatesFound { get; set; }
    public int ValidationFailures { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public Dictionary<string, int> ErrorsByType { get; set; } = new();
    public Dictionary<string, int> UnitsByType { get; set; } = new();
    public Dictionary<int, int> UnitsByFloor { get; set; } = new();
}

/// <summary>
/// DTO for property import validation
/// </summary>
public class PropertyImportValidationDto
{
    public int LineNumber { get; set; }
    public PropertyImportCsvRecord Record { get; set; } = new();
    public List<string> ValidationErrors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public bool IsValid => !ValidationErrors.Any();
}

/// <summary>
/// DTO for property import template download
/// </summary>
public class PropertyImportTemplateDto
{
    public string FileName { get; set; } = "PropertyImportTemplate.csv";
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = "text/csv";
}

/// <summary>
/// DTO for property import history search
/// </summary>
public class PropertyImportHistorySearchDto
{
    public Guid? SocietyId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? ImportStatus { get; set; }
    public Guid? ImportedBy { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "ImportDate";
    public bool SortDescending { get; set; } = true;
}

/// <summary>
/// DTO for property import history response
/// </summary>
public class PropertyImportHistoryResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<PropertyImportHistoryDto> ImportHistory { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>
/// DTO for property import history entry
/// </summary>
public class PropertyImportHistoryDto
{
    public Guid ImportHistoryId { get; set; }
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public int TotalRecords { get; set; }
    public int SuccessfulImports { get; set; }
    public int Warnings { get; set; }
    public int Errors { get; set; }
    public int Skipped { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ImportDate { get; set; }
    public Guid? ImportedBy { get; set; }
    public string? ImportedByName { get; set; }
    public string? Notes { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}