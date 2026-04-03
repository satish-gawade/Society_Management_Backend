using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.User;

/// <summary>
/// DTO for user profile information
/// </summary>
public class UserProfileDto
{
    public Guid UserId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Username { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public byte Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastPasswordChange { get; set; }
    public bool RequirePasswordChange { get; set; }
    public List<string> Roles { get; set; } = new List<string>();
}

/// <summary>
/// DTO for updating user profile (self-service)
/// </summary>
public class UpdateProfileDto
{
    [StringLength(150, ErrorMessage = "Full name cannot exceed 150 characters")]
    public string? FullName { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(200, ErrorMessage = "Email cannot exceed 200 characters")]
    public string? Email { get; set; }

    public IFormFile? ProfilePhoto { get; set; }
}

/// <summary>
/// DTO for admin user profile updates
/// </summary>
public class AdminUpdateUserDto
{
    [StringLength(150, ErrorMessage = "Full name cannot exceed 150 characters")]
    public string? FullName { get; set; }

    [Phone(ErrorMessage = "Invalid mobile number format")]
    [StringLength(30, ErrorMessage = "Mobile number cannot exceed 30 characters")]
    public string? Mobile { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(200, ErrorMessage = "Email cannot exceed 200 characters")]
    public string? Email { get; set; }

    [StringLength(100, ErrorMessage = "Username cannot exceed 100 characters")]
    public string? Username { get; set; }

    [Range(0, 3, ErrorMessage = "Status must be between 0 and 3")]
    public byte? Status { get; set; }

    public bool? RequirePasswordChange { get; set; }

    public IFormFile? ProfilePhoto { get; set; }
}

/// <summary>
/// DTO for creating new user (admin only)
/// </summary>
public class CreateUserDto
{
    [Required(ErrorMessage = "Society ID is required")]
    public Guid SocietyId { get; set; }

    [Required(ErrorMessage = "Full name is required")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 150 characters")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile number is required")]
    [Phone(ErrorMessage = "Invalid mobile number format")]
    [StringLength(30, ErrorMessage = "Mobile number cannot exceed 30 characters")]
    public string Mobile { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(200, ErrorMessage = "Email cannot exceed 200 characters")]
    public string? Email { get; set; }

    [StringLength(100, ErrorMessage = "Username cannot exceed 100 characters")]
    public string? Username { get; set; }

    [Range(0, 3, ErrorMessage = "Status must be between 0 and 3")]
    public byte Status { get; set; } = 1;

    public bool RequirePasswordChange { get; set; } = false;

    public IFormFile? ProfilePhoto { get; set; }

    [Required(ErrorMessage = "At least one role is required")]
    public List<string> Roles { get; set; } = new List<string>();
}

/// <summary>
/// DTO for user search and filtering
/// </summary>
public class UserSearchDto
{
    public string? SearchTerm { get; set; }
    public Guid? SocietyId { get; set; }
    public byte? Status { get; set; }
    public List<string>? Roles { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string SortBy { get; set; } = "FullName";
    public bool SortDescending { get; set; } = false;
}

/// <summary>
/// DTO for paginated user results
/// </summary>
public class UserListDto
{
    public List<UserProfileDto> Users { get; set; } = new List<UserProfileDto>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}

/// <summary>
/// DTO for user status update
/// </summary>
public class UpdateUserStatusDto
{
    [Required(ErrorMessage = "Status is required")]
    [Range(0, 3, ErrorMessage = "Status must be between 0 and 3")]
    public byte Status { get; set; }

    [StringLength(200, ErrorMessage = "Reason cannot exceed 200 characters")]
    public string? Reason { get; set; }
}

/// <summary>
/// DTO for mobile number update validation
/// </summary>
public class UpdateMobileDto
{
    [Required(ErrorMessage = "Mobile number is required")]
    [Phone(ErrorMessage = "Invalid mobile number format")]
    [StringLength(30, ErrorMessage = "Mobile number cannot exceed 30 characters")]
    public string Mobile { get; set; } = string.Empty;

    [Required(ErrorMessage = "OTP is required for mobile number change")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be 6 digits")]
    public string Otp { get; set; } = string.Empty;
}

/// <summary>
/// Response DTO for profile operations
/// </summary>
public class ProfileOperationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public UserProfileDto? User { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
}

/// <summary>
/// Response DTO for profile photo operations
/// </summary>
public class ProfilePhotoResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
}