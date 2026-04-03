using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Society;

public class CreateSocietyDto
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? RegistrationNumber { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [StringLength(10)]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Pin code must be 6 digits")]
    public string? PinCode { get; set; }

    [StringLength(100)]
    public string? Country { get; set; } = "India";

    [StringLength(200)]
    [EmailAddress]
    public string? ContactEmail { get; set; }

    [StringLength(30)]
    [Phone]
    public string? ContactPhone { get; set; }

    [StringLength(100)]
    public string? ContactPersonName { get; set; }

    [StringLength(100)]
    public string? ContactPersonDesignation { get; set; }

    // Tax Details
    [StringLength(50)]
    [RegularExpression(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$", 
        ErrorMessage = "Invalid GST number format")]
    public string? GstNumber { get; set; }

    [StringLength(50)]
    [RegularExpression(@"^[A-Z]{5}[0-9]{4}[A-Z]{1}$", 
        ErrorMessage = "Invalid PAN number format")]
    public string? PanNumber { get; set; }

    [StringLength(50)]
    [RegularExpression(@"^[A-Z]{4}[0-9]{5}[A-Z]{1}$", 
        ErrorMessage = "Invalid TAN number format")]
    public string? TanNumber { get; set; }

    // Additional Information
    [Range(1, 100)]
    public int? TotalBuildings { get; set; }

    [Range(1, 10000)]
    public int? TotalUnits { get; set; }

    public DateTime? EstablishedDate { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }
}

public class UpdateSocietyDto
{
    [StringLength(200, MinimumLength = 2)]
    public string? Name { get; set; }

    [StringLength(100)]
    public string? RegistrationNumber { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [StringLength(10)]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Pin code must be 6 digits")]
    public string? PinCode { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }

    [StringLength(200)]
    [EmailAddress]
    public string? ContactEmail { get; set; }

    [StringLength(30)]
    [Phone]
    public string? ContactPhone { get; set; }

    [StringLength(100)]
    public string? ContactPersonName { get; set; }

    [StringLength(100)]
    public string? ContactPersonDesignation { get; set; }

    // Tax Details
    [StringLength(50)]
    [RegularExpression(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$", 
        ErrorMessage = "Invalid GST number format")]
    public string? GstNumber { get; set; }

    [StringLength(50)]
    [RegularExpression(@"^[A-Z]{5}[0-9]{4}[A-Z]{1}$", 
        ErrorMessage = "Invalid PAN number format")]
    public string? PanNumber { get; set; }

    [StringLength(50)]
    [RegularExpression(@"^[A-Z]{4}[0-9]{5}[A-Z]{1}$", 
        ErrorMessage = "Invalid TAN number format")]
    public string? TanNumber { get; set; }

    // Additional Information
    [Range(1, 100)]
    public int? TotalBuildings { get; set; }

    [Range(1, 10000)]
    public int? TotalUnits { get; set; }

    public DateTime? EstablishedDate { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
}

public class SocietyDto
{
    public Guid SocietyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public string? Country { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactPersonName { get; set; }
    public string? ContactPersonDesignation { get; set; }
    public string? GstNumber { get; set; }
    public string? PanNumber { get; set; }
    public string? TanNumber { get; set; }
    public int? TotalBuildings { get; set; }
    public int? TotalUnits { get; set; }
    public DateTime? EstablishedDate { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string FormattedAddress { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

public class SocietyListDto
{
    public Guid SocietyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public int? TotalBuildings { get; set; }
    public int? TotalUnits { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string FormattedAddress { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

public class SocietySearchDto
{
    public string? Name { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
}

public class SocietyResponseDto
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public SocietyDto? Society { get; set; }
    public List<SocietyListDto>? Societies { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
}

public class SocietyStatsDto
{
    public int TotalSocieties { get; set; }
    public int ActiveSocieties { get; set; }
    public int InactiveSocieties { get; set; }
    public int TotalBuildings { get; set; }
    public int TotalUnits { get; set; }
    public Dictionary<string, int> SocietiesByState { get; set; } = new();
    public Dictionary<string, int> SocietiesByCity { get; set; } = new();
    public List<SocietyListDto> RecentSocieties { get; set; } = new();
    public List<SocietyListDto> LargestSocieties { get; set; } = new();
}