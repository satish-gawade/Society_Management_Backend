using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Auth;
using Society_Management.Services;
using Society_Management.Authorization.Attributes;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Request OTP for authentication/registration
    /// Rate limited to prevent abuse
    /// </summary>
    /// <param name="request">Request OTP containing mobile/email and purpose</param>
    /// <returns>Response indicating OTP send status with rate limit information</returns>
    [HttpPost("request-otp")]
    public async Task<ActionResult<OtpResponseDto>> RequestOtp([FromBody] RequestOtpDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _authService.RequestOtpAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RequestOtp endpoint");
            return StatusCode(500, new OtpResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Send OTP to mobile number for authentication (Legacy endpoint)
    /// </summary>
    /// <param name="request">Send OTP request containing mobile number and optional society ID</param>
    /// <returns>Response indicating OTP send status</returns>
    [HttpPost("send-otp")]
    public async Task<ActionResult<OtpResponseDto>> SendOtp([FromBody] SendOtpRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _authService.SendOtpAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SendOtp endpoint");
            return StatusCode(500, new OtpResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Verify OTP and authenticate user
    /// </summary>
    /// <param name="request">Verify OTP request containing mobile, society ID, and OTP</param>
    /// <returns>JWT token and user information if successful</returns>
    [HttpPost("verify-otp")]
    public async Task<ActionResult<AuthResponseDto>> VerifyOtp([FromBody] VerifyOtpRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            // Extract client information
            request.IpAddress ??= GetClientIpAddress();
            request.UserAgent ??= Request.Headers.UserAgent.ToString();
            request.DeviceType ??= DetermineDeviceType(request.UserAgent);

            var result = await _authService.VerifyOtpAndLoginAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in VerifyOtp endpoint");
            return StatusCode(500, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Refresh JWT token using refresh token (Token Rotation)
    /// Implements secure token rotation by invalidating the used refresh token and issuing new tokens
    /// </summary>
    /// <param name="request">Refresh token request containing token and device information</param>
    /// <returns>New access token and refresh token if successful</returns>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            // Extract client information
            request.IpAddress ??= GetClientIpAddress();
            request.UserAgent ??= Request.Headers.UserAgent.ToString();
            request.DeviceType ??= DetermineDeviceType(request.UserAgent);

            var result = await _authService.RefreshTokenAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RefreshToken endpoint");
            return StatusCode(500, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Revoke a refresh token (Logout from specific device)
    /// Immediately invalidates the provided refresh token
    /// </summary>
    /// <param name="request">Revoke token request containing the refresh token</param>
    /// <returns>Success status</returns>
    [HttpPost("revoke-token")]
    public async Task<ActionResult<AuthResponseDto>> RevokeToken([FromBody] RevokeTokenRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _authService.RevokeTokenAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RevokeToken endpoint");
            return StatusCode(500, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Get current user information
    /// </summary>
    /// <returns>Current user information</returns>
    [HttpGet("me")]
    [SocietyUser] // Using custom authorization attribute for any authenticated society user
    public async Task<ActionResult<UserInfoDto>> GetCurrentUser()
    {
        try
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return BadRequest("Invalid user ID");
            }

            var userInfo = await _authService.GetUserInfoAsync(userId);

            if (userInfo == null)
            {
                return NotFound("User not found");
            }

            return Ok(userInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCurrentUser endpoint");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Basic logout (client-side token invalidation only)
    /// WARNING: This only invalidates tokens on client-side. 
    /// Use POST /auth/logout-secure for server-side token revocation.
    /// </summary>
    /// <returns>Success message</returns>
    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        try
        {
            // Basic logout - client should discard JWT token
            // Refresh tokens remain valid until they expire or are explicitly revoked
            _logger.LogInformation("Basic logout performed by user: {UserId}", User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);

            return Ok(new { 
                success = true, 
                message = "Logged out successfully", 
                warning = "For enhanced security, use POST /auth/logout-secure to revoke refresh tokens" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in basic Logout endpoint");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Comprehensive logout with refresh token revocation
    /// Supports both single device and all devices logout
    /// </summary>
    /// <param name="request">Logout request specifying logout scope and refresh token</param>
    /// <returns>Logout status and information about revoked sessions</returns>
    [HttpPost("logout-secure")]
    public async Task<ActionResult<LogoutResponseDto>> SecureLogout([FromBody] LogoutRequestDto request)
    {
        try
        {
            // Get current user ID from token for all devices logout
            Guid? currentUserId = null;
            if (request.LogoutFromAllDevices)
            {
                var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (Guid.TryParse(userIdClaim, out var userId))
                {
                    currentUserId = userId;
                }
                else if (request.LogoutFromAllDevices)
                {
                    return BadRequest(new LogoutResponseDto
                    {
                        Success = false,
                        Message = "Authorization required for all devices logout",
                        TokensRevoked = 0
                    });
                }
            }

            var result = await _authService.LogoutAsync(request, currentUserId);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SecureLogout endpoint");
            return StatusCode(500, new LogoutResponseDto
            {
                Success = false,
                Message = "Internal server error occurred",
                TokensRevoked = 0
            });
        }
    }

    /// <summary>
    /// Get active sessions for the current user
    /// </summary>
    /// <returns>List of active sessions/devices</returns>
    [HttpGet("active-sessions")]
    [SocietyUser] // Any authenticated society user can view their own sessions
    public async Task<ActionResult<LogoutResponseDto>> GetActiveSessions()
    {
        try
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return BadRequest(new LogoutResponseDto
                {
                    Success = false,
                    Message = "Invalid user ID",
                    TokensRevoked = 0
                });
            }

            var result = await _authService.GetActiveSessionsAsync(userId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetActiveSessions endpoint");
            return StatusCode(500, new LogoutResponseDto
            {
                Success = false,
                Message = "Internal server error occurred",
                TokensRevoked = 0
            });
        }
    }

    /// <summary>
    /// Health check endpoint for the authentication service
    /// </summary>
    /// <returns>Service health status</returns>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new 
        { 
            status = "healthy", 
            timestamp = DateTime.UtcNow,
            service = "Society Management Auth API"
        });
    }

    /// <summary>
    /// Get login history for the current user
    /// </summary>
    /// <param name="take">Number of records to retrieve (default: 10)</param>
    /// <returns>List of login history entries</returns>
    [HttpGet("login-history")]
    [ResourceOwnerOrAdmin] // Using custom authorization attribute
    public async Task<ActionResult<List<Society_Management.Models.Entities.LoginHistory>>> GetLoginHistory([FromQuery] int take = 10)
    {
        try
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return BadRequest("Invalid user ID");
            }

            var history = await _authService.GetUserLoginHistoryAsync(userId, take);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetLoginHistory endpoint");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Check lockout status for a mobile number
    /// </summary>
    /// <param name="mobile">Mobile number to check</param>
    /// <param name="societyId">Society ID (optional)</param>
    /// <returns>Lockout status information</returns>
    [HttpGet("lockout-status")]
    [AdminRoles] // Only admins can check lockout status of users
    public async Task<ActionResult<object>> CheckLockoutStatus([FromQuery] string mobile, [FromQuery] Guid? societyId = null)
    {
        if (string.IsNullOrEmpty(mobile))
        {
            return BadRequest("Mobile number is required");
        }

        try
        {
            var (isLocked, remainingAttempts, lockoutUntil) = await _authService.CheckUserLockoutAsync(mobile, societyId);

            return Ok(new
            {
                isLocked,
                remainingAttempts,
                lockoutUntil,
                message = isLocked 
                    ? $"Account is locked until {lockoutUntil:HH:mm} UTC due to multiple failed attempts"
                    : $"Account is not locked. {remainingAttempts} attempts remaining."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CheckLockoutStatus endpoint");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Credential login with username and password (admin backdoor if enabled)
    /// </summary>
    /// <param name="request">Credentials login request containing username and password</param>
    /// <returns>JWT token and user information if successful</returns>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> CredentialLogin([FromBody] CredentialsLoginRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            // Extract client information
            request.IpAddress ??= GetClientIpAddress();
            request.UserAgent ??= Request.Headers.UserAgent.ToString();
            request.DeviceType ??= DetermineDeviceType(request.UserAgent);

            var result = await _authService.CredentialLoginAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CredentialLogin endpoint");
            return StatusCode(500, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Set username and password for a user (admin function)
    /// </summary>
    /// <param name="request">Set password request containing user ID, username, and password</param>
    /// <returns>Success status</returns>
    [HttpPost("set-password")]
    [SocietyAdmin] // Using custom authorization attribute
    public async Task<ActionResult<AuthResponseDto>> SetUserPassword([FromBody] SetPasswordRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _authService.SetUserPasswordAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SetUserPassword endpoint");
            return StatusCode(500, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Internal server error occurred" 
            });
        }
    }

    /// <summary>
    /// Get comprehensive login history for audit and troubleshooting (Admin only)
    /// SuperAdmin can view all login history, SocietyAdmin can view only their society's history
    /// </summary>
    /// <param name="searchDto">Search and filter parameters</param>
    /// <returns>Paginated login history with statistics</returns>
    [HttpGet("logins")]
    [AdminRoles] // Only admins can access login history
    public async Task<ActionResult<LoginHistoryResponseDto>> GetLogins([FromQuery] LoginHistorySearchDto searchDto)
    {
        try
        {
            // Get current user's role and society for access control
            var userRoles = User.Claims
                .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
                .Select(c => c.Value)
                .ToList();

            Guid? societyScope = null;

            // If user is not SuperAdmin, restrict to their society only
            if (!userRoles.Contains("SuperAdmin"))
            {
                var societyClaim = User.Claims
                    .FirstOrDefault(c => c.Type == "SocietyId")?.Value;

                if (string.IsNullOrEmpty(societyClaim) || !Guid.TryParse(societyClaim, out var societyId))
                {
                    return BadRequest(new LoginHistoryResponseDto
                    {
                        Success = false,
                        Message = "Invalid society information for current user"
                    });
                }

                societyScope = societyId;

                // If society filter is provided, ensure it matches admin's society
                if (searchDto.SocietyId.HasValue && searchDto.SocietyId != societyScope)
                {
                    return Forbid("You can only view login history for your own society");
                }

                // Force society scope for non-SuperAdmin
                searchDto.SocietyId = societyScope;
            }

            var result = await _authService.GetLoginHistoryAsync(searchDto, societyScope);

            if (result.Success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetLogins endpoint");
            return StatusCode(500, new LoginHistoryResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Get login history statistics for audit dashboards (Admin only)
    /// SuperAdmin can view all statistics, SocietyAdmin can view only their society's statistics
    /// </summary>
    /// <param name="fromDate">Start date for statistics (optional)</param>
    /// <param name="toDate">End date for statistics (optional)</param>
    /// <returns>Login history statistics</returns>
    [HttpGet("logins/stats")]
    [AdminRoles] // Only admins can access login statistics
    public async Task<ActionResult<LoginHistoryStatsDto>> GetLoginStats([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
    {
        try
        {
            // Get current user's role and society for access control
            var userRoles = User.Claims
                .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
                .Select(c => c.Value)
                .ToList();

            Guid? societyScope = null;

            // If user is not SuperAdmin, restrict to their society only
            if (!userRoles.Contains("SuperAdmin"))
            {
                var societyClaim = User.Claims
                    .FirstOrDefault(c => c.Type == "SocietyId")?.Value;

                if (string.IsNullOrEmpty(societyClaim) || !Guid.TryParse(societyClaim, out var societyId))
                {
                    return BadRequest("Invalid society information for current user");
                }

                societyScope = societyId;
            }

            var result = await _authService.GetLoginHistoryStatsAsync(fromDate, toDate, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetLoginStats endpoint");
            return StatusCode(500, new LoginHistoryStatsDto());
        }
    }

    #region Helper Methods

    private string GetClientIpAddress()
    {
        // Try to get IP from forwarded headers (for load balancers/proxies)
        var forwardedFor = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            return forwardedFor.Split(',').FirstOrDefault()?.Trim() ?? "Unknown";
        }

        var realIp = Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp;
        }

        // Fall back to connection remote IP
        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
    }

    private static string DetermineDeviceType(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
            return "UNKNOWN";

        userAgent = userAgent.ToLower();

        if (userAgent.Contains("android"))
            return "MOBILE_ANDROID";

        if (userAgent.Contains("iphone") || userAgent.Contains("ipad"))
            return "MOBILE_IOS";

        if (userAgent.Contains("mobile"))
            return "MOBILE_OTHER";

        return "WEB";
    }

    #endregion
}