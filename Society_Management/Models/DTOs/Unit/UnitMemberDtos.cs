using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Unit;

/// <summary>
/// DTO for adding a new member to a unit
/// </summary>
public class AddUnitMemberDto
{
    [Required(ErrorMessage = "User ID is required")]
    public Guid UserId { get; set; }

    [Required(ErrorMessage = "Relationship type is required")]
    [StringLength(50, ErrorMessage = "Relationship type cannot exceed 50 characters")]
    public string RelationshipType { get; set; } = string.Empty; // Owner, Tenant, Spouse, Child, Parent, Relative, Guest

    public bool IsPrimary { get; set; } = false;

    public DateTime? MoveInDate { get; set; }

    [StringLength(200, ErrorMessage = "Notes cannot exceed 200 characters")]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO for updating an existing unit member
/// </summary>
public class UpdateUnitMemberDto
{
    [StringLength(50, ErrorMessage = "Relationship type cannot exceed 50 characters")]
    public string? RelationshipType { get; set; }

    public bool? IsPrimary { get; set; }

    public DateTime? MoveInDate { get; set; }

    public DateTime? MoveOutDate { get; set; }

    public bool? IsActive { get; set; }

    [StringLength(200, ErrorMessage = "Notes cannot exceed 200 characters")]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO for unit member information
/// </summary>
public class UnitMemberDto
{
    public Guid UnitMemberId { get; set; }
    public Guid UnitId { get; set; }
    public Guid UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string? UserMobile { get; set; }
    public string? UserEmail { get; set; }
    public string? UserProfilePhotoUrl { get; set; }
    public string RelationshipType { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public DateTime MoveInDate { get; set; }
    public DateTime? MoveOutDate { get; set; }
    public bool IsActive { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
    public int? ResidencyDuration { get; set; } // Duration in months
}

/// <summary>
/// DTO for bulk adding multiple members to a unit
/// </summary>
public class BulkAddUnitMembersDto
{
    [Required(ErrorMessage = "At least one member is required")]
    [MinLength(1, ErrorMessage = "At least one member must be provided")]
    public List<AddUnitMemberDto> Members { get; set; } = new List<AddUnitMemberDto>();

    public bool OverwriteExisting { get; set; } = false; // Whether to overwrite existing members
}

/// <summary>
/// DTO for unit member search and filtering
/// </summary>
public class UnitMemberSearchDto
{
    public Guid? UserId { get; set; }
    public string? RelationshipType { get; set; }
    public bool? IsPrimary { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? MoveInAfter { get; set; }
    public DateTime? MoveInBefore { get; set; }
    public DateTime? MoveOutAfter { get; set; }
    public DateTime? MoveOutBefore { get; set; }
    public bool IncludeInactive { get; set; } = false;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Response DTO for unit member operations
/// </summary>
public class UnitMemberResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public UnitMemberDto? Member { get; set; }
    public List<UnitMemberDto>? Members { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public UnitMemberStatsDto? Stats { get; set; }
}

/// <summary>
/// DTO for unit member statistics
/// </summary>
public class UnitMemberStatsDto
{
    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int InactiveMembers { get; set; }
    public int PrimaryMembers { get; set; }
    public Dictionary<string, int> MembersByRelationshipType { get; set; } = new Dictionary<string, int>();
    public int AverageResidencyDurationMonths { get; set; }
    public DateTime? OldestMoveInDate { get; set; }
    public DateTime? MostRecentMoveInDate { get; set; }
    public int MembersMovedInThisMonth { get; set; }
    public int MembersMovedOutThisMonth { get; set; }
    public List<UnitMemberDto> RecentMembers { get; set; } = new List<UnitMemberDto>();
}

/// <summary>
/// DTO for transferring members between units
/// </summary>
public class TransferUnitMemberDto
{
    [Required(ErrorMessage = "Target unit ID is required")]
    public Guid TargetUnitId { get; set; }

    public DateTime? TransferDate { get; set; }

    [StringLength(200, ErrorMessage = "Transfer notes cannot exceed 200 characters")]
    public string? TransferNotes { get; set; }

    public bool UpdateMoveOutDate { get; set; } = true; // Whether to set move out date for current unit
}

/// <summary>
/// DTO for unit member history
/// </summary>
public class UnitMemberHistoryDto
{
    public Guid UnitMemberId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string RelationshipType { get; set; } = string.Empty;
    public DateTime MoveInDate { get; set; }
    public DateTime? MoveOutDate { get; set; }
    public bool IsActive { get; set; }
    public int ResidencyDurationMonths { get; set; }
    public string Status { get; set; } = string.Empty; // Current, Moved Out, etc.
}

/// <summary>
/// DTO for available relationship types
/// </summary>
public class RelationshipTypeDto
{
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsPrimaryEligible { get; set; } // Whether this type can be marked as primary
}