using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.DTOs.Auth;
using Society_Management.Models.Entities;
using Society_Management.Models.Enums;

namespace Society_Management.Services;

public interface IAuthService
{
    Task<OtpResponseDto> RequestOtpAsync(RequestOtpDto request);
    Task<OtpResponseDto> SendOtpAsync(SendOtpRequestDto request);
    Task<AuthResponseDto> VerifyOtpAndLoginAsync(VerifyOtpRequestDto request);
    Task<AuthResponseDto> CredentialLoginAsync(CredentialsLoginRequestDto request);
    Task<AuthResponseDto> SetUserPasswordAsync(SetPasswordRequestDto request);
    Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request);
    Task<AuthResponseDto> RevokeTokenAsync(RevokeTokenRequestDto request);
    Task<LogoutResponseDto> LogoutAsync(LogoutRequestDto request, Guid? currentUserId = null);
    Task<LogoutResponseDto> GetActiveSessionsAsync(Guid userId);
    Task<UserInfoDto?> GetUserInfoAsync(Guid userId);
    Task<List<LoginHistory>> GetUserLoginHistoryAsync(Guid userId, int take = 10);
    Task<(bool IsLocked, int RemainingAttempts, DateTime? LockoutUntil)> CheckUserLockoutAsync(string mobile, Guid? societyId);

    // New admin method for login history
    Task<LoginHistoryResponseDto> GetLoginHistoryAsync(LoginHistorySearchDto searchDto, Guid? societyScope = null);
    Task<LoginHistoryStatsDto> GetLoginHistoryStatsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null);
}

public class AuthService : IAuthService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IOtpService _otpService;
    private readonly IJwtService _jwtService;
    private readonly IPasswordService _passwordService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ILoginHistoryService _loginHistoryService;
    private readonly IFailedAttemptLockoutService _lockoutService;
    private readonly CredentialLoginSettings _credentialSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        SocietyManagementDbContext context,
        IOtpService otpService,
        IJwtService jwtService,
        IPasswordService passwordService,
        IRefreshTokenService refreshTokenService,
        ILoginHistoryService loginHistoryService,
        IFailedAttemptLockoutService lockoutService,
        IOptions<CredentialLoginSettings> credentialSettings,
        ILogger<AuthService> logger)
    {
        _context = context;
        _otpService = otpService;
        _jwtService = jwtService;
        _passwordService = passwordService;
        _refreshTokenService = refreshTokenService;
        _loginHistoryService = loginHistoryService;
        _lockoutService = lockoutService;
        _credentialSettings = credentialSettings.Value;
        _logger = logger;
    }

    public async Task<OtpResponseDto> RequestOtpAsync(RequestOtpDto request)
    {
        try
        {
            // Validate request
            if (string.IsNullOrEmpty(request.Mobile) && string.IsNullOrEmpty(request.Email))
            {
                return new OtpResponseDto
                {
                    Success = false,
                    Message = "Either mobile number or email is required"
                };
            }

            // For now, focus on mobile OTP
            if (!string.IsNullOrEmpty(request.Mobile))
            {
                // Check if user is locked out due to failed attempts
                var (isLocked, remainingAttempts, lockoutUntil) = await _lockoutService.CheckLockoutStatusAsync(request.Mobile, request.SocietyId);

                if (isLocked)
                {
                    _logger.LogWarning("OTP request blocked due to lockout: Mobile={Mobile}, LockoutUntil={LockoutUntil}", 
                        request.Mobile, lockoutUntil);

                    return new OtpResponseDto
                    {
                        Success = false,
                        Message = $"Account is locked due to multiple failed attempts. Try again after {lockoutUntil:HH:mm} UTC",
                        IsLockedOut = true,
                        LockoutUntil = lockoutUntil,
                        RemainingAttempts = 0
                    };
                }

                // Validate mobile number format (basic validation)
                if (request.Mobile.Length < 10)
                {
                    return new OtpResponseDto
                    {
                        Success = false,
                        Message = "Invalid mobile number format"
                    };
                }

                // Check if user exists or needs to be created based on purpose
                if (request.Purpose.ToUpper() == "REGISTRATION")
                {
                    var existingUser = await _context.Users
                        .FirstOrDefaultAsync(u => u.Mobile == request.Mobile && u.SocietyId == request.SocietyId);

                    if (existingUser != null)
                    {
                        return new OtpResponseDto
                        {
                            Success = false,
                            Message = "User already exists with this mobile number"
                        };
                    }
                }

                var result = await _otpService.SendOtpAsync(request);

                // Include lockout information in response
                if (result.Success)
                {
                    result.RemainingAttempts = remainingAttempts;
                }

                return result;
            }

            // Email OTP - TODO: Implement email OTP functionality
            return new OtpResponseDto
            {
                Success = false,
                Message = "Email OTP is not implemented yet"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RequestOtpAsync");
            return new OtpResponseDto
            {
                Success = false,
                Message = "An error occurred while processing OTP request"
            };
        }
    }

    public async Task<OtpResponseDto> SendOtpAsync(SendOtpRequestDto request)
    {
        try
        {
            // Validate mobile number format (basic validation)
            if (string.IsNullOrEmpty(request.Mobile) || request.Mobile.Length < 10)
            {
                return new OtpResponseDto
                {
                    Success = false,
                    Message = "Invalid mobile number"
                };
            }

            // Check if user exists or create new user
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Mobile == request.Mobile && u.SocietyId == request.SocietyId);

            if (user == null && request.SocietyId.HasValue)
            {
                // Create new user for existing society
                user = new User
                {
                    UserId = Guid.NewGuid(),
                    Mobile = request.Mobile,
                    SocietyId = request.SocietyId,
                    Status = (byte)UserStatus.Active,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }

            var result = await _otpService.SendOtpAsync(request.Mobile, request.SocietyId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending OTP for mobile: {Mobile}", request.Mobile);
            return new OtpResponseDto
            {
                Success = false,
                Message = "An error occurred while sending OTP"
            };
        }
    }

    public async Task<AuthResponseDto> VerifyOtpAndLoginAsync(VerifyOtpRequestDto request)
    {
        string? failureReason = null;
        User? user = null;

        try
        {
            // Step 0: Check if user is locked out due to failed attempts
            var (isLocked, remainingAttempts, lockoutUntil) = await _lockoutService.CheckLockoutStatusAsync(request.Mobile, request.SocietyId);

            if (isLocked)
            {
                _logger.LogWarning("Login attempt blocked due to lockout: Mobile={Mobile}, LockoutUntil={LockoutUntil}", 
                    request.Mobile, lockoutUntil);

                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    SocietyId = request.SocietyId,
                    Mobile = request.Mobile,
                    LoginStatus = "BLOCKED",
                    FailureReason = "Account locked due to multiple failed attempts",
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "OTP",
                    DeviceType = request.DeviceType
                });

                return new AuthResponseDto
                {
                    Success = false,
                    Message = $"Account is locked due to multiple failed attempts. Try again after {lockoutUntil:HH:mm} UTC",
                    IsLockedOut = true,
                    LockoutUntil = lockoutUntil,
                    RemainingAttempts = 0
                };
            }

            // Step 1: Verify the OTP
            var (isValid, remainingOtpAttempts) = await _otpService.VerifyOtpAsync(request.Mobile, request.SocietyId, request.Otp);

            if (!isValid)
            {
                failureReason = remainingOtpAttempts > 0 ? "Invalid OTP" : "OTP attempts exceeded";

                // Record failed login attempt
                await _lockoutService.RecordFailedAttemptAsync(request.Mobile, request.SocietyId, failureReason, request.IpAddress);

                // Log failed attempt
                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    SocietyId = request.SocietyId,
                    Mobile = request.Mobile,
                    LoginStatus = "FAILED",
                    FailureReason = failureReason,
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "OTP",
                    DeviceType = request.DeviceType
                });

                // Check if this attempt caused a lockout
                var (newLockStatus, newRemainingAttempts, newLockoutUntil) = await _lockoutService.CheckLockoutStatusAsync(request.Mobile, request.SocietyId);

                return new AuthResponseDto
                {
                    Success = false,
                    Message = newLockStatus 
                        ? $"Invalid OTP. Account locked until {newLockoutUntil:HH:mm} UTC due to multiple failed attempts"
                        : remainingOtpAttempts > 0 ? "Invalid OTP" : "Invalid OTP. No attempts remaining.",
                    RemainingAttempts = newLockStatus ? 0 : newRemainingAttempts,
                    IsLockedOut = newLockStatus,
                    LockoutUntil = newLockoutUntil
                };
            }

            // Step 2: Get or create user
            user = await GetOrCreateUserAsync(request);

            if (user == null)
            {
                failureReason = "Failed to create or retrieve user";
                await _lockoutService.RecordFailedAttemptAsync(request.Mobile, request.SocietyId, failureReason, request.IpAddress);
                await LogFailedLoginAsync(request, failureReason);

                return new AuthResponseDto
                {
                    Success = false,
                    Message = "User creation failed"
                };
            }

            // Step 3: Check user status
            if (user.Status != (byte)UserStatus.Active)
            {
                failureReason = "User account is not active";
                await _lockoutService.RecordFailedAttemptAsync(request.Mobile, request.SocietyId, failureReason, request.IpAddress);
                await LogFailedLoginAsync(request, failureReason, user.UserId);

                return new AuthResponseDto
                {
                    Success = false,
                    Message = "User account is not active"
                };
            }

            // Step 4: Update user profile if additional info provided
            if (await UpdateUserProfileAsync(user, request))
            {
                await _context.SaveChangesAsync();
            }

            // Step 5: Load user with relations for token generation
            user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == user.UserId);

            // Step 6: Create user info DTO
            var userInfo = new UserInfoDto
            {
                UserId = user!.UserId,
                FullName = user.FullName,
                Mobile = user.Mobile,
                Email = user.Email,
                SocietyId = user.SocietyId,
                SocietyName = user.Society?.Name,
                Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
            };

            // Step 7: Generate tokens
            var token = _jwtService.GenerateToken(userInfo);
            var refreshToken = await _refreshTokenService.GenerateRefreshTokenAsync(
                user.UserId, 
                request.IpAddress, 
                request.UserAgent, 
                request.DeviceType);

            // Step 8: Reset failed attempts on successful login
            await _lockoutService.ResetFailedAttemptsAsync(request.Mobile, request.SocietyId);

            // Step 9: Log successful login
            await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
            {
                UserId = user.UserId,
                SocietyId = request.SocietyId,
                Mobile = request.Mobile,
                Email = request.Email,
                LoginStatus = "SUCCESS",
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent,
                LoginMethod = "OTP",
                DeviceType = request.DeviceType
            });

            // Step 10: Reset any user-level attempt counters (if applicable)
            await ResetUserAttemptCountersAsync(user.UserId);

            _logger.LogInformation("User {UserId} logged in successfully via OTP", user.UserId);

            return new AuthResponseDto
            {
                Success = true,
                Token = token,
                RefreshToken = refreshToken,
                User = userInfo,
                Message = "Login successful",
                IsLockedOut = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during OTP verification for mobile: {Mobile}", request.Mobile);

            // Record system error as failed attempt
            await _lockoutService.RecordFailedAttemptAsync(request.Mobile, request.SocietyId, "System error", request.IpAddress);

            // Log failed attempt due to system error
            await LogFailedLoginAsync(request, "System error", user?.UserId);

            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred during login"
            };
        }
    }

    private async Task<User?> GetOrCreateUserAsync(VerifyOtpRequestDto request)
    {
        try
        {
            // Try to find existing user
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Mobile == request.Mobile && u.SocietyId == request.SocietyId);

            if (user != null)
            {
                return user;
            }

            // Create new user if not found
            if (request.SocietyId.HasValue)
            {
                user = new User
                {
                    UserId = Guid.NewGuid(),
                    Mobile = request.Mobile,
                    FullName = request.FullName,
                    Email = request.Email,
                    SocietyId = request.SocietyId,
                    Status = (byte)UserStatus.Active,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);

                // Assign default resident role for new users
                await AssignDefaultRoleAsync(user);

                await _context.SaveChangesAsync();

                _logger.LogInformation("New user created: {UserId} for mobile: {Mobile}", 
                    user.UserId, request.Mobile);

                return user;
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting or creating user for mobile: {Mobile}", request.Mobile);
            return null;
        }
    }

    private async Task<bool> UpdateUserProfileAsync(User user, VerifyOtpRequestDto request)
    {
        bool updated = false;

        try
        {
            // Update full name if provided and not already set
            if (!string.IsNullOrEmpty(request.FullName) && string.IsNullOrEmpty(user.FullName))
            {
                user.FullName = request.FullName.Trim();
                updated = true;
            }

            // Update email if provided and not already set
            if (!string.IsNullOrEmpty(request.Email) && string.IsNullOrEmpty(user.Email))
            {
                user.Email = request.Email.Trim();
                updated = true;
            }

            if (updated)
            {
                _logger.LogInformation("Updated profile for user: {UserId}", user.UserId);
            }

            return updated;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user profile for user: {UserId}", user.UserId);
            return false;
        }
    }

    private async Task AssignDefaultRoleAsync(User user)
    {
        try
        {
            // Assign default "Resident" role to new users
            var residentRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == "Resident");

            if (residentRole != null)
            {
                var userRole = new UserRole
                {
                    UserRoleId = Guid.NewGuid(),
                    UserId = user.UserId,
                    RoleId = residentRole.RoleId,
                    SocietyId = user.SocietyId
                };

                _context.UserRoles.Add(userRole);
                _logger.LogInformation("Assigned Resident role to user: {UserId}", user.UserId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning default role to user: {UserId}", user.UserId);
        }
    }

    private async Task ResetUserAttemptCountersAsync(Guid userId)
    {
        try
        {
            // Here you can reset any user-level attempt counters
            // For example, failed login attempts, password reset attempts, etc.
            // The OTP attempt counter is already handled by the OtpService

            _logger.LogDebug("Reset attempt counters for user: {UserId}", userId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting attempt counters for user: {UserId}", userId);
        }
    }

    private async Task LogFailedLoginAsync(VerifyOtpRequestDto request, string reason, Guid? userId = null)
    {
        try
        {
            await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
            {
                UserId = userId,
                SocietyId = request.SocietyId,
                Mobile = request.Mobile,
                Email = request.Email,
                LoginStatus = "FAILED",
                FailureReason = reason,
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent,
                LoginMethod = "OTP",
                DeviceType = request.DeviceType
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging failed login attempt");
        }
    }

    public async Task<UserInfoDto?> GetUserInfoAsync(Guid userId)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null) return null;

            return new UserInfoDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Mobile = user.Mobile,
                Email = user.Email,
                SocietyId = user.SocietyId,
                SocietyName = user.Society?.Name,
                Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user info for userId: {UserId}", userId);
            return null;
        }
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
        try
        {
            // Step 1: Validate the refresh token
            var refreshToken = await _refreshTokenService.ValidateRefreshTokenAsync(request.RefreshToken);

            if (refreshToken == null)
            {
                _logger.LogWarning("Invalid or expired refresh token provided");
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid or expired refresh token"
                };
            }

            // Step 2: Get user information with roles
            var user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == refreshToken.UserId);

            if (user == null)
            {
                _logger.LogError("User not found for refresh token, UserId: {UserId}", refreshToken.UserId);
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Step 3: Check user status
            if (user.Status != (byte)UserStatus.Active)
            {
                _logger.LogWarning("Inactive user attempted token refresh, UserId: {UserId}", user.UserId);

                // Revoke the refresh token
                await _refreshTokenService.RevokeRefreshTokenAsync(request.RefreshToken);

                return new AuthResponseDto
                {
                    Success = false,
                    Message = "User account is not active"
                };
            }

            // Step 4: Mark current refresh token as used
            refreshToken.IsUsed = true;
            refreshToken.UsedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Step 5: Create user info DTO
            var userInfo = new UserInfoDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Mobile = user.Mobile,
                Email = user.Email,
                SocietyId = user.SocietyId,
                SocietyName = user.Society?.Name,
                Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
            };

            // Step 6: Generate new tokens (token rotation)
            var newAccessToken = _jwtService.GenerateToken(userInfo);
            var newRefreshToken = await _refreshTokenService.GenerateRefreshTokenAsync(
                user.UserId,
                request.IpAddress,
                request.UserAgent,
                request.DeviceType);

            // Step 7: Log token refresh activity
            await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
            {
                UserId = user.UserId,
                SocietyId = user.SocietyId,
                Mobile = user.Mobile,
                Email = user.Email,
                LoginStatus = "TOKEN_REFRESH",
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent,
                LoginMethod = "REFRESH_TOKEN",
                DeviceType = request.DeviceType
            });

            _logger.LogInformation("Successfully refreshed tokens for user: {UserId}", user.UserId);

            return new AuthResponseDto
            {
                Success = true,
                Token = newAccessToken,
                RefreshToken = newRefreshToken,
                User = userInfo,
                Message = "Tokens refreshed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing token");
            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred while refreshing token"
            };
        }
    }

    public async Task<AuthResponseDto> RevokeTokenAsync(RevokeTokenRequestDto request)
    {
        try
        {
            var success = await _refreshTokenService.RevokeRefreshTokenAsync(request.RefreshToken);

            if (success)
            {
                _logger.LogInformation("Refresh token revoked successfully");
                return new AuthResponseDto
                {
                    Success = true,
                    Message = "Token revoked successfully"
                };
            }
            else
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid refresh token or token not found"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking token");
            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred while revoking token"
            };
        }
    }

    public async Task<List<LoginHistory>> GetUserLoginHistoryAsync(Guid userId, int take = 10)
    {
        return await _loginHistoryService.GetUserLoginHistoryAsync(userId, take);
    }

    public async Task<(bool IsLocked, int RemainingAttempts, DateTime? LockoutUntil)> CheckUserLockoutAsync(string mobile, Guid? societyId)
    {
        return await _lockoutService.CheckLockoutStatusAsync(mobile, societyId);
    }

    public async Task<AuthResponseDto> CredentialLoginAsync(CredentialsLoginRequestDto request)
    {
        try
        {
            // Check if credential login is enabled
            if (!_credentialSettings.EnableCredentialLogin)
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Credential login is not enabled"
                };
            }

            // Step 1: Check if user is locked out due to failed attempts
            var (isLocked, remainingAttempts, lockoutUntil) = await _lockoutService.CheckLockoutStatusAsync(request.Username, request.SocietyId);

            if (isLocked)
            {
                _logger.LogWarning("Credential login attempt blocked due to lockout: Username={Username}, LockoutUntil={LockoutUntil}", 
                    request.Username, lockoutUntil);

                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    SocietyId = request.SocietyId,
                    Mobile = request.Username, // Using Username field for consistency with lockout tracking
                    LoginStatus = "BLOCKED",
                    FailureReason = "Account locked due to multiple failed attempts",
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "CREDENTIALS",
                    DeviceType = request.DeviceType
                });

                return new AuthResponseDto
                {
                    Success = false,
                    Message = $"Account is locked due to multiple failed attempts. Try again after {lockoutUntil:HH:mm} UTC",
                    IsLockedOut = true,
                    LockoutUntil = lockoutUntil,
                    RemainingAttempts = 0
                };
            }

            // Step 2: Find user by username
            var user = await _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Username == request.Username && 
                                        (request.SocietyId == null || u.SocietyId == request.SocietyId));

            if (user == null)
            {
                // Record failed attempt - user not found
                await _lockoutService.RecordFailedAttemptAsync(request.Username, request.SocietyId, "Invalid username", request.IpAddress);

                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    SocietyId = request.SocietyId,
                    Mobile = request.Username,
                    LoginStatus = "FAILED",
                    FailureReason = "Invalid username",
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "CREDENTIALS",
                    DeviceType = request.DeviceType
                });

                // Use generic message to prevent username enumeration
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid username or password"
                };
            }

            // Step 3: Check if user has password set
            if (user.PasswordHash == null || user.PasswordSalt == null)
            {
                await _lockoutService.RecordFailedAttemptAsync(request.Username, request.SocietyId, "Password not set", request.IpAddress);

                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    UserId = user.UserId,
                    SocietyId = request.SocietyId,
                    Mobile = request.Username,
                    LoginStatus = "FAILED",
                    FailureReason = "Password not set",
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "CREDENTIALS",
                    DeviceType = request.DeviceType
                });

                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Password authentication not configured for this user"
                };
            }

            // Step 4: Verify password
            if (!_passwordService.VerifyPassword(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                // Record failed attempt - invalid password
                await _lockoutService.RecordFailedAttemptAsync(request.Username, request.SocietyId, "Invalid password", request.IpAddress);

                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    UserId = user.UserId,
                    SocietyId = request.SocietyId,
                    Mobile = request.Username,
                    LoginStatus = "FAILED",
                    FailureReason = "Invalid password",
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "CREDENTIALS",
                    DeviceType = request.DeviceType
                });

                // Check if this attempt caused a lockout
                var (newLockStatus, newRemainingAttempts, newLockoutUntil) = await _lockoutService.CheckLockoutStatusAsync(request.Username, request.SocietyId);

                return new AuthResponseDto
                {
                    Success = false,
                    Message = newLockStatus 
                        ? $"Invalid username or password. Account locked until {newLockoutUntil:HH:mm} UTC due to multiple failed attempts"
                        : "Invalid username or password",
                    RemainingAttempts = newLockStatus ? 0 : newRemainingAttempts,
                    IsLockedOut = newLockStatus,
                    LockoutUntil = newLockoutUntil
                };
            }

            // Step 5: Check user status
            if (user.Status != (byte)UserStatus.Active)
            {
                await _lockoutService.RecordFailedAttemptAsync(request.Username, request.SocietyId, "User account is not active", request.IpAddress);

                await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                {
                    UserId = user.UserId,
                    SocietyId = request.SocietyId,
                    Mobile = request.Username,
                    LoginStatus = "FAILED",
                    FailureReason = "User account is not active",
                    IpAddress = request.IpAddress,
                    UserAgent = request.UserAgent,
                    LoginMethod = "CREDENTIALS",
                    DeviceType = request.DeviceType
                });

                return new AuthResponseDto
                {
                    Success = false,
                    Message = "User account is not active"
                };
            }

            // Step 6: Check if admin-only restriction applies
            if (_credentialSettings.AdminOnlyCredentialLogin)
            {
                var isAdmin = user.UserRoles.Any(ur => ur.Role.Name == "SuperAdmin" || ur.Role.Name == "SocietyAdmin");

                if (!isAdmin)
                {
                    await _lockoutService.RecordFailedAttemptAsync(request.Username, request.SocietyId, "Credential login not allowed for non-admin users", request.IpAddress);

                    await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                    {
                        UserId = user.UserId,
                        SocietyId = request.SocietyId,
                        Mobile = request.Username,
                        LoginStatus = "FAILED",
                        FailureReason = "Credential login not allowed for non-admin users",
                        IpAddress = request.IpAddress,
                        UserAgent = request.UserAgent,
                        LoginMethod = "CREDENTIALS",
                        DeviceType = request.DeviceType
                    });

                    return new AuthResponseDto
                    {
                        Success = false,
                        Message = "Credential login is restricted to admin users"
                    };
                }
            }

            // Step 7: Check if password change is required
            bool requirePasswordChange = user.RequirePasswordChange;
            if (user.LastPasswordChange.HasValue && _credentialSettings.PasswordExpiryDays > 0)
            {
                var passwordAge = DateTime.UtcNow - user.LastPasswordChange.Value;
                if (passwordAge.TotalDays > _credentialSettings.PasswordExpiryDays)
                {
                    requirePasswordChange = true;
                }
            }

            // Step 8: Create user info DTO
            var userInfo = new UserInfoDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Mobile = user.Mobile,
                Email = user.Email,
                SocietyId = user.SocietyId,
                SocietyName = user.Society?.Name,
                Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
            };

            // Step 9: Generate tokens
            var token = _jwtService.GenerateToken(userInfo);
            var refreshToken = await _refreshTokenService.GenerateRefreshTokenAsync(
                user.UserId, 
                request.IpAddress, 
                request.UserAgent, 
                request.DeviceType);

            // Step 10: Reset failed attempts on successful login
            await _lockoutService.ResetFailedAttemptsAsync(request.Username, request.SocietyId);

            // Step 11: Log successful login
            await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
            {
                UserId = user.UserId,
                SocietyId = request.SocietyId,
                Mobile = request.Username,
                Email = user.Email,
                LoginStatus = "SUCCESS",
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent,
                LoginMethod = "CREDENTIALS",
                DeviceType = request.DeviceType
            });

            _logger.LogInformation("User {UserId} logged in successfully via credentials", user.UserId);

            var message = "Login successful";
            if (requirePasswordChange)
            {
                message = "Login successful. Password change required.";
            }

            return new AuthResponseDto
            {
                Success = true,
                Token = token,
                RefreshToken = refreshToken,
                User = userInfo,
                Message = message,
                IsLockedOut = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during credential login for username: {Username}", request.Username);

            // Record system error as failed attempt
            await _lockoutService.RecordFailedAttemptAsync(request.Username, request.SocietyId, "System error", request.IpAddress);

            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred during login"
            };
        }
    }

    public async Task<AuthResponseDto> SetUserPasswordAsync(SetPasswordRequestDto request)
    {
        try
        {
            // Check if credential login is enabled
            if (!_credentialSettings.EnableCredentialLogin)
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Credential login is not enabled"
                };
            }

            // Find user
            var user = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == request.UserId);

            if (user == null)
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Check if admin-only restriction applies
            if (_credentialSettings.AdminOnlyCredentialLogin)
            {
                var isAdmin = user.UserRoles.Any(ur => ur.Role.Name == "SuperAdmin" || ur.Role.Name == "SocietyAdmin");

                if (!isAdmin)
                {
                    return new AuthResponseDto
                    {
                        Success = false,
                        Message = "Credential login is restricted to admin users"
                    };
                }
            }

            // Validate password strength
            if (!_passwordService.ValidatePasswordStrength(request.Password, out var errors))
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = $"Password validation failed: {string.Join(", ", errors)}"
                };
            }

            // Check if username is already taken
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == request.Username && u.UserId != request.UserId);

            if (existingUser != null)
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Username is already taken"
                };
            }

            // Hash the password
            var (hash, salt) = _passwordService.HashPassword(request.Password);

            // Update user
            user.Username = request.Username;
            user.PasswordHash = hash;
            user.PasswordSalt = salt;
            user.LastPasswordChange = DateTime.UtcNow;
            user.RequirePasswordChange = false;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Password set successfully for user: {UserId}", user.UserId);

            return new AuthResponseDto
            {
                Success = true,
                Message = "Password set successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting password for user: {UserId}", request.UserId);
            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred while setting password"
            };
        }
    }

    public async Task<LogoutResponseDto> LogoutAsync(LogoutRequestDto request, Guid? currentUserId = null)
    {
        try
        {
            Guid userId = currentUserId ?? Guid.Empty;
            int tokensRevoked = 0;
            List<ActiveSessionDto> activeSessions = new List<ActiveSessionDto>();

            if (!request.LogoutFromAllDevices && !string.IsNullOrEmpty(request.RefreshToken))
            {
                // Single device logout - revoke specific refresh token
                var refreshToken = await _refreshTokenService.ValidateRefreshTokenAsync(request.RefreshToken);

                if (refreshToken != null)
                {
                    userId = refreshToken.UserId;
                    var success = await _refreshTokenService.RevokeRefreshTokenAsync(request.RefreshToken);

                    if (success)
                    {
                        tokensRevoked = 1;

                        // Log logout activity
                        await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                        {
                            UserId = userId,
                            SocietyId = refreshToken.User?.SocietyId,
                            Mobile = refreshToken.User?.Mobile,
                            Email = refreshToken.User?.Email,
                            LoginStatus = "LOGOUT",
                            FailureReason = "Single device logout",
                            IpAddress = refreshToken.IpAddress,
                            UserAgent = refreshToken.UserAgent,
                            LoginMethod = "LOGOUT",
                            DeviceType = refreshToken.DeviceType
                        });

                        _logger.LogInformation("Single device logout successful for user: {UserId}", userId);
                    }
                }

                if (tokensRevoked == 0)
                {
                    return new LogoutResponseDto
                    {
                        Success = false,
                        Message = "Invalid or expired refresh token",
                        TokensRevoked = 0
                    };
                }
            }
            else if (request.LogoutFromAllDevices && currentUserId.HasValue)
            {
                // All devices logout - revoke all refresh tokens for user
                userId = currentUserId.Value;

                // Get active sessions before revoking
                var activeTokens = await _refreshTokenService.GetUserActiveTokensAsync(userId);
                activeSessions = activeTokens.Select(t => new ActiveSessionDto
                {
                    DeviceType = t.DeviceType ?? "UNKNOWN",
                    IpAddress = t.IpAddress,
                    UserAgent = t.UserAgent,
                    CreatedAt = t.CreatedAt,
                    LastUsed = t.UsedAt ?? t.CreatedAt,
                    IsCurrent = false // We don't know which one is current without additional context
                }).ToList();

                var success = await _refreshTokenService.RevokeAllUserTokensAsync(userId);

                if (success)
                {
                    tokensRevoked = activeTokens.Count;

                    // Get user info for logging
                    var user = await _context.Users
                        .FirstOrDefaultAsync(u => u.UserId == userId);

                    // Log logout activity
                    await _loginHistoryService.LogLoginAttemptAsync(new LoginHistoryEntry
                    {
                        UserId = userId,
                        SocietyId = user?.SocietyId,
                        Mobile = user?.Mobile,
                        Email = user?.Email,
                        LoginStatus = "LOGOUT_ALL",
                        FailureReason = $"All devices logout - {tokensRevoked} tokens revoked",
                        LoginMethod = "LOGOUT_ALL",
                        DeviceType = "ALL"
                    });

                    _logger.LogInformation("All devices logout successful for user: {UserId}, tokens revoked: {Count}", userId, tokensRevoked);
                }
            }
            else
            {
                return new LogoutResponseDto
                {
                    Success = false,
                    Message = "Invalid logout request. Specify either a refresh token for single device logout or use logout from all devices.",
                    TokensRevoked = 0
                };
            }

            var message = request.LogoutFromAllDevices
                ? $"Successfully logged out from all devices. {tokensRevoked} sessions terminated."
                : "Successfully logged out from this device.";

            return new LogoutResponseDto
            {
                Success = true,
                Message = message,
                TokensRevoked = tokensRevoked,
                ActiveSessions = request.LogoutFromAllDevices ? activeSessions : null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout process");
            return new LogoutResponseDto
            {
                Success = false,
                Message = "An error occurred during logout",
                TokensRevoked = 0
            };
        }
    }

    public async Task<LogoutResponseDto> GetActiveSessionsAsync(Guid userId)
    {
        try
        {
            var activeTokens = await _refreshTokenService.GetUserActiveTokensAsync(userId);

            var activeSessions = activeTokens.Select(t => new ActiveSessionDto
            {
                DeviceType = t.DeviceType ?? "UNKNOWN",
                IpAddress = t.IpAddress,
                UserAgent = t.UserAgent,
                CreatedAt = t.CreatedAt,
                LastUsed = t.UsedAt ?? t.CreatedAt,
                IsCurrent = false // Would need additional context to determine current session
            }).ToList();

            return new LogoutResponseDto
            {
                Success = true,
                Message = $"Found {activeSessions.Count} active sessions",
                TokensRevoked = 0,
                ActiveSessions = activeSessions
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active sessions for user: {UserId}", userId);
            return new LogoutResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving active sessions",
                TokensRevoked = 0
            };
        }
    }

    public async Task<LoginHistoryResponseDto> GetLoginHistoryAsync(LoginHistorySearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            return await _loginHistoryService.GetLoginHistoryAsync(searchDto, societyScope);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting login history");
            return new LoginHistoryResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving login history"
            };
        }
    }

    public async Task<LoginHistoryStatsDto> GetLoginHistoryStatsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null)
    {
        try
        {
            return await _loginHistoryService.GetLoginHistoryStatsAsync(fromDate, toDate, societyScope);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting login history statistics");
            return new LoginHistoryStatsDto();
        }
    }
}