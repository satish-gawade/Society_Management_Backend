using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Auth;

public class LoginRequestDto
{
    public string Mobile { get; set; } = string.Empty;
    public Guid? SocietyId { get; set; }
    public string? Otp { get; set; }
}

public class CredentialsLoginRequestDto
{
    [Required(ErrorMessage = "Username is required")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;

    public Guid? SocietyId { get; set; }

    // Device/client information for login history
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceType { get; set; }
}

public class SetPasswordRequestDto
{
    [Required(ErrorMessage = "User ID is required")]
    public Guid UserId { get; set; }

    [Required(ErrorMessage = "Username is required")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password confirmation is required")]
    [Compare("Password", ErrorMessage = "Password and confirmation password do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class RefreshTokenRequestDto
{
    [Required(ErrorMessage = "Refresh token is required")]
    public string RefreshToken { get; set; } = string.Empty;

    // Device/client information
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceType { get; set; }
}

public class RevokeTokenRequestDto
{
    [Required(ErrorMessage = "Refresh token is required")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutRequestDto
{
    /// <summary>
    /// The refresh token to revoke (for single device logout)
    /// Leave empty to perform logout from all devices
    /// </summary>
    public string? RefreshToken { get; set; }

    /// <summary>
    /// If true, revokes all refresh tokens for the user (all devices logout)
    /// If false, only revokes the specific refresh token (single device logout)
    /// </summary>
    public bool LogoutFromAllDevices { get; set; } = false;
}

public class LogoutResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TokensRevoked { get; set; }
    public List<ActiveSessionDto>? ActiveSessions { get; set; }
}

public class ActiveSessionDto
{
    public string DeviceType { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastUsed { get; set; }
    public bool IsCurrent { get; set; }
}

public class RequestOtpDto
{
    [Required(ErrorMessage = "Mobile number or email is required")]
    public string? Mobile { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string? Email { get; set; }

    public Guid? SocietyId { get; set; }

    [Required(ErrorMessage = "Purpose is required")]
    public string Purpose { get; set; } = "LOGIN"; // LOGIN, REGISTRATION, FORGOT_PASSWORD
}

public class SendOtpRequestDto
{
    [Required(ErrorMessage = "Mobile number is required")]
    [Phone(ErrorMessage = "Invalid mobile number format")]
    public string Mobile { get; set; } = string.Empty;

    public Guid? SocietyId { get; set; }
}

public class VerifyOtpRequestDto
{
    [Required(ErrorMessage = "Mobile number is required")]
    public string Mobile { get; set; } = string.Empty;

    public Guid? SocietyId { get; set; }

    [Required(ErrorMessage = "OTP is required")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be 6 digits")]
    public string Otp { get; set; } = string.Empty;

    // Optional user information for registration/profile completion
    public string? FullName { get; set; }
    public string? Email { get; set; }

    // Device/client information for login history
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceType { get; set; } // WEB, MOBILE_ANDROID, MOBILE_IOS
}

public class OtpResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? RemainingAttempts { get; set; }
    public DateTime? CooldownUntil { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public bool IsLockedOut { get; set; }
    public string? RequestId { get; set; }
}

public class AuthResponseDto
{
    public bool Success { get; set; }
    public string? Token { get; set; }
    public string? RefreshToken { get; set; }
    public UserInfoDto? User { get; set; }
    public string? Message { get; set; }
    public int? RemainingAttempts { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public bool IsLockedOut { get; set; }
}

public class UserInfoDto
{
    public Guid UserId { get; set; }
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public List<string> Roles { get; set; } = new List<string>();
}

// Login History DTOs

/// <summary>
/// DTO for login history search and filter parameters
/// </summary>
public class LoginHistorySearchDto
{
    /// <summary>
    /// Page number (1-based)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Number of records per page (max 100)
    /// </summary>
    public int PageSize { get; set; } = 20;

    /// <summary>
    /// Filter by specific user ID
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Filter by society ID (required for SocietyAdmin)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Filter by mobile number (partial match)
    /// </summary>
    public string? Mobile { get; set; }

    /// <summary>
    /// Filter by email (partial match)
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Filter by login status: SUCCESS, FAILED, BLOCKED, TOKEN_REFRESH, LOGOUT, LOGOUT_ALL
    /// </summary>
    public string? LoginStatus { get; set; }

    /// <summary>
    /// Filter by login method: OTP, CREDENTIALS, REFRESH_TOKEN
    /// </summary>
    public string? LoginMethod { get; set; }

    /// <summary>
    /// Filter by device type: WEB, MOBILE_ANDROID, MOBILE_IOS
    /// </summary>
    public string? DeviceType { get; set; }

    /// <summary>
    /// Start date for date range filter (UTC)
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// End date for date range filter (UTC)
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Filter by IP address (exact match)
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Include only failed attempts
    /// </summary>
    public bool FailedAttemptsOnly { get; set; } = false;

    /// <summary>
    /// Include only successful logins
    /// </summary>
    public bool SuccessfulLoginsOnly { get; set; } = false;
}

/// <summary>
/// DTO for individual login history record
/// </summary>
public class LoginHistoryDto
{
    public Guid LoginHistoryId { get; set; }
    public Guid? UserId { get; set; }
    public string? UserFullName { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string LoginStatus { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string LoginMethod { get; set; } = string.Empty;
    public string? DeviceType { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}

/// <summary>
/// DTO for login history response with pagination
/// </summary>
public class LoginHistoryResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public List<LoginHistoryDto> LoginHistories { get; set; } = new List<LoginHistoryDto>();
    public LoginHistoryStatsDto Stats { get; set; } = new LoginHistoryStatsDto();
}

/// <summary>
/// DTO for login history statistics
/// </summary>
public class LoginHistoryStatsDto
{
    public int TotalAttempts { get; set; }
    public int SuccessfulLogins { get; set; }
    public int FailedAttempts { get; set; }
    public int BlockedAttempts { get; set; }
    public int UniqueUsers { get; set; }
    public int UniqueSocieties { get; set; }
    public DateTime? LastSuccessfulLogin { get; set; }
    public DateTime? LastFailedAttempt { get; set; }
    public Dictionary<string, int> LoginMethodBreakdown { get; set; } = new Dictionary<string, int>();
    public Dictionary<string, int> DeviceTypeBreakdown { get; set; } = new Dictionary<string, int>();
    public Dictionary<string, int> LoginStatusBreakdown { get; set; } = new Dictionary<string, int>();
}