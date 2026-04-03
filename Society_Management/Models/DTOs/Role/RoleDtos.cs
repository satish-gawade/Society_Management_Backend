using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Role;

/// <summary>
/// DTO for role information
/// </summary>
public class RoleDto
{
    public int RoleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public List<string> Permissions { get; set; } = new List<string>();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int UserCount { get; set; }
}

/// <summary>
/// DTO for creating a new role
/// </summary>
public class CreateRoleDto
{
    [Required(ErrorMessage = "Role name is required")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Role name must be between 2 and 50 characters")]
    public string Name { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// If null, creates a system-wide role (SuperAdmin only). 
    /// If set, creates a society-specific custom role (SocietyAdmin can create for their society)
    /// </summary>
    public Guid? SocietyId { get; set; }

    [Required(ErrorMessage = "At least one permission is required")]
    public List<string> Permissions { get; set; } = new List<string>();
}

/// <summary>
/// DTO for updating an existing role
/// </summary>
public class UpdateRoleDto
{
    [Required(ErrorMessage = "Role name is required")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Role name must be between 2 and 50 characters")]
    public string Name { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "At least one permission is required")]
    public List<string> Permissions { get; set; } = new List<string>();
}

/// <summary>
/// DTO for role search and filtering
/// </summary>
public class RoleSearchDto
{
    public string? Name { get; set; }
    public Guid? SocietyId { get; set; }
    public bool? IsSystemRole { get; set; }
    public string? Permission { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "Name";
    public string SortDirection { get; set; } = "asc";
}

/// <summary>
/// DTO for role list response
/// </summary>
public class RoleListDto
{
    public List<RoleDto> Roles { get; set; } = new List<RoleDto>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>
/// Response DTO for role operations
/// </summary>
public class RoleOperationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public RoleDto? Role { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
}

/// <summary>
/// DTO for available permissions
/// </summary>
public class PermissionDto
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

/// <summary>
/// DTO for permissions grouped by category
/// </summary>
public class PermissionCategoryDto
{
    public string Category { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public List<PermissionDto> Permissions { get; set; } = new List<PermissionDto>();
}

/// <summary>
/// DTO for role assignment
/// </summary>
public class AssignRoleDto
{
    [Required(ErrorMessage = "User ID is required")]
    public Guid UserId { get; set; }

    [Required(ErrorMessage = "Role ID is required")]
    public int RoleId { get; set; }

    /// <summary>
    /// Required for society-specific roles to ensure proper scope
    /// </summary>
    public Guid? SocietyId { get; set; }
}

/// <summary>
/// DTO for removing role assignment
/// </summary>
public class RemoveRoleDto
{
    [Required(ErrorMessage = "User ID is required")]
    public Guid UserId { get; set; }

    [Required(ErrorMessage = "Role ID is required")]
    public int RoleId { get; set; }
}

/// <summary>
/// DTO for bulk role operations
/// </summary>
public class BulkRoleOperationDto
{
    [Required(ErrorMessage = "At least one role ID is required")]
    public List<int> RoleIds { get; set; } = new List<int>();

    [Required(ErrorMessage = "Operation type is required")]
    [AllowedValues("delete", "activate", "deactivate", ErrorMessage = "Invalid operation type")]
    public string Operation { get; set; } = string.Empty;
}

public class AllowedValuesAttribute : ValidationAttribute
{
    private readonly string[] _allowedValues;

    public AllowedValuesAttribute(params string[] allowedValues)
    {
        _allowedValues = allowedValues;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || !_allowedValues.Contains(value.ToString()))
        {
            return new ValidationResult(ErrorMessage);
        }
        return ValidationResult.Success;
    }
}

/// <summary>
/// DTO for assigning multiple roles to a user
/// </summary>
public class AssignRolesDto
{
    [Required(ErrorMessage = "At least one role ID is required")]
    [MinLength(1, ErrorMessage = "At least one role ID is required")]
    public List<int> RoleIds { get; set; } = new List<int>();
}

/// <summary>
/// DTO for removing multiple roles from a user
/// </summary>
public class RemoveRolesDto
{
    [Required(ErrorMessage = "At least one role ID is required")]
    [MinLength(1, ErrorMessage = "At least one role ID is required")]
    public List<int> RoleIds { get; set; } = new List<int>();
}

/// <summary>
/// DTO for role assignment operation response
/// </summary>
public class RoleAssignmentResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<RoleAssignmentResult> AssignedRoles { get; set; } = new List<RoleAssignmentResult>();
    public List<string> Errors { get; set; } = new List<string>();
}

/// <summary>
/// DTO for individual role assignment result
/// </summary>
public class RoleAssignmentResult
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// DTO for user roles response
/// </summary>
public class UserRolesResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public List<UserRoleInfo> Roles { get; set; } = new List<UserRoleInfo>();
}

/// <summary>
/// DTO for individual user role information
/// </summary>
public class UserRoleInfo
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
    public Guid? RoleSocietyId { get; set; }
    public string? RoleSocietyName { get; set; }
    public List<string> Permissions { get; set; } = new List<string>();
    public DateTime AssignedAt { get; set; }
    public Guid? AssignedBy { get; set; }
    public string? AssignedByName { get; set; }
}