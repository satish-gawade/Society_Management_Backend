using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using Society_Management.Data;
using Society_Management.Models.DTOs.User;
using Society_Management.Models.DTOs.Role;
using Society_Management.Models.Entities;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for user profile management and CRUD operations
/// Supports both self-service and admin management
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserProfileService _userProfileService;
    private readonly IRoleService _roleService;
    private readonly IUserImportExportService _importExportService;
    private readonly IImportHistoryService _importHistoryService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        IUserProfileService userProfileService,
        IRoleService roleService,
        IUserImportExportService importExportService,
        IImportHistoryService importHistoryService,
        ISocietyAuthorizationService authService,
        SocietyManagementDbContext context,
        ILogger<UsersController> logger)
    {
        _userProfileService = userProfileService;
        _roleService = roleService;
        _importExportService = importExportService;
        _importHistoryService = importHistoryService;
        _authService = authService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get user profile by ID
    /// Users can access their own profile, admins can access any profile within their society scope
    /// </summary>
    /// <param name="id">User ID</param>
    /// <returns>User profile information</returns>
    [HttpGet("{id:guid}")]
    [ResourceOwnerOrAdmin]
    public async Task<ActionResult<UserProfileDto>> GetUser(Guid id)
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            // Check if user can access this profile
            if (!await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to access this profile");
            }

            var profile = await _userProfileService.GetUserProfileAsync(id);
            if (profile == null)
            {
                return NotFound("User not found");
            }

            // Validate society scope for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyId) || 
                    !Guid.TryParse(userSocietyId, out var societyGuid) ||
                    profile.SocietyId != societyGuid)
                {
                    return Forbid("You can only access profiles within your society");
                }
            }

            return Ok(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user profile for ID: {UserId}", id);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get current user's profile
    /// </summary>
    /// <returns>Current user's profile information</returns>
    [HttpGet("me")]
    [SocietyUser]
    public async Task<ActionResult<UserProfileDto>> GetMyProfile()
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var profile = await _userProfileService.GetUserProfileAsync(currentUserId);
            if (profile == null)
            {
                return NotFound("User profile not found");
            }

            return Ok(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user profile");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Update current user's profile (self-service)
    /// Users can update their own profile information
    /// </summary>
    /// <param name="dto">Profile update data</param>
    /// <returns>Updated profile information</returns>
    [HttpPut("me")]
    [SocietyUser]
    public async Task<ActionResult<ProfileOperationResponseDto>> UpdateMyProfile([FromForm] UpdateProfileDto dto)
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var result = await _userProfileService.UpdateProfileAsync(currentUserId, dto);
            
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
            _logger.LogError(ex, "Error updating current user profile");
            return StatusCode(500, new ProfileOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Admin update user profile
    /// Admins can update any user profile within their society scope
    /// </summary>
    /// <param name="id">User ID to update</param>
    /// <param name="dto">User update data</param>
    /// <returns>Updated user information</returns>
    [HttpPut("{id:guid}")]
    [AdminRoles]
    public async Task<ActionResult<ProfileOperationResponseDto>> UpdateUser(Guid id, [FromForm] AdminUpdateUserDto dto)
    {
        try
        {
            // Check if admin can access this user
            if (!await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to update this user");
            }

            var result = await _userProfileService.AdminUpdateUserAsync(id, dto);
            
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
            _logger.LogError(ex, "Error updating user profile for ID: {UserId}", id);
            return StatusCode(500, new ProfileOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Create new user (admin only)
    /// Admins can create new users within their society scope
    /// </summary>
    /// <param name="dto">New user data</param>
    /// <returns>Created user information</returns>
    [HttpPost]
    [AdminRoles]
    public async Task<ActionResult<ProfileOperationResponseDto>> CreateUser([FromForm] CreateUserDto dto)
    {
        try
        {
            // Validate society scope for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyId) || 
                    !Guid.TryParse(userSocietyId, out var societyGuid) ||
                    dto.SocietyId != societyGuid)
                {
                    return Forbid("You can only create users within your society");
                }
            }

            var result = await _userProfileService.CreateUserAsync(dto);
            
            if (result.Success)
            {
                return CreatedAtAction(
                    nameof(GetUser), 
                    new { id = result.User!.UserId }, 
                    result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            return StatusCode(500, new ProfileOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Search and list users with filtering and pagination
    /// Admins can search users within their society scope
    /// </summary>
    /// <param name="searchDto">Search and filter parameters</param>
    /// <returns>Paginated list of users</returns>
    [HttpGet]
    [AdminRoles]
    public async Task<ActionResult<UserListDto>> SearchUsers([FromQuery] UserSearchDto searchDto)
    {
        try
        {
            // Apply society scope for non-SuperAdmin users
            Guid? societyScope = null;
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyId) && Guid.TryParse(userSocietyId, out var societyGuid))
                {
                    societyScope = societyGuid;
                }
            }

            var result = await _userProfileService.SearchUsersAsync(searchDto, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching users");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Update user status (admin only)
    /// </summary>
    /// <param name="id">User ID</param>
    /// <param name="dto">Status update data</param>
    /// <returns>Operation result</returns>
    [HttpPatch("{id:guid}/status")]
    [AdminRoles]
    public async Task<ActionResult<ProfileOperationResponseDto>> UpdateUserStatus(Guid id, [FromBody] UpdateUserStatusDto dto)
    {
        try
        {
            // Check if admin can access this user
            if (!await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to update this user");
            }

            var result = await _userProfileService.UpdateUserStatusAsync(id, dto);
            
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
            _logger.LogError(ex, "Error updating user status for ID: {UserId}", id);
            return StatusCode(500, new ProfileOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Update mobile number with OTP verification
    /// Users can update their own mobile number after OTP verification
    /// </summary>
    /// <param name="dto">Mobile update data with OTP</param>
    /// <returns>Operation result</returns>
    [HttpPatch("me/mobile")]
    [SocietyUser]
    public async Task<ActionResult<ProfileOperationResponseDto>> UpdateMyMobile([FromBody] UpdateMobileDto dto)
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var result = await _userProfileService.UpdateMobileAsync(currentUserId, dto);
            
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
            _logger.LogError(ex, "Error updating mobile number");
            return StatusCode(500, new ProfileOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Delete user profile (admin only)
    /// Soft delete by setting status to inactive
    /// </summary>
    /// <param name="id">User ID</param>
    /// <returns>Operation result</returns>
    [HttpDelete("{id:guid}")]
    [AdminRoles]
    public async Task<ActionResult<ProfileOperationResponseDto>> DeleteUser(Guid id)
    {
        try
        {
            // Check if admin can access this user
            if (!await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to delete this user");
            }

            // Soft delete by setting status to inactive
            var statusDto = new UpdateUserStatusDto 
            { 
                Status = 0, // Inactive
                Reason = "User deleted by admin" 
            };

            var result = await _userProfileService.UpdateUserStatusAsync(id, statusDto);
            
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
            _logger.LogError(ex, "Error deleting user for ID: {UserId}", id);
            return StatusCode(500, new ProfileOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Check mobile number availability in society
    /// </summary>
    /// <param name="mobile">Mobile number to check</param>
    /// <param name="societyId">Society ID</param>
    /// <returns>Availability status</returns>
    [HttpGet("check-mobile")]
    [AdminRoles]
    public async Task<ActionResult<object>> CheckMobileAvailability([FromQuery] string mobile, [FromQuery] Guid societyId)
    {
        try
        {
            if (string.IsNullOrEmpty(mobile))
            {
                return BadRequest("Mobile number is required");
            }

            // Validate society scope for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyId) || 
                    !Guid.TryParse(userSocietyId, out var societyGuid) ||
                    societyId != societyGuid)
                {
                    return Forbid("You can only check mobile availability within your society");
                }
            }

            var isAvailable = await _userProfileService.IsMobileUniqueInSocietyAsync(mobile, societyId);
            
            return Ok(new
            {
                mobile = mobile,
                societyId = societyId,
                isAvailable = isAvailable,
                message = isAvailable ? "Mobile number is available" : "Mobile number already exists in this society"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking mobile availability");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Check username availability
    /// </summary>
    /// <param name="username">Username to check</param>
    /// <returns>Availability status</returns>
    [HttpGet("check-username")]
    [AdminRoles]
    public async Task<ActionResult<object>> CheckUsernameAvailability([FromQuery] string username)
    {
        try
        {
            if (string.IsNullOrEmpty(username))
            {
                return BadRequest("Username is required");
            }

            var isAvailable = await _userProfileService.IsUsernameUniqueAsync(username);
            
            return Ok(new
            {
                username = username,
                isAvailable = isAvailable,
                message = isAvailable ? "Username is available" : "Username already exists"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking username availability");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Upload profile photo for user
    /// Users can upload their own photo, admins can upload for any user within their society scope
    /// </summary>
    /// <param name="id">User ID</param>
    /// <param name="photoFile">Profile photo file</param>
    /// <returns>Profile photo upload result with secure URL</returns>
    [HttpPost("{id:guid}/photo")]
    [ResourceOwnerOrAdmin]
    public async Task<ActionResult<ProfilePhotoResponseDto>> UploadProfilePhoto(Guid id, IFormFile photoFile)
    {
        try
        {
            if (photoFile == null || photoFile.Length == 0)
            {
                return BadRequest(new ProfilePhotoResponseDto
                {
                    Success = false,
                    Message = "Photo file is required"
                });
            }

            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest(new ProfilePhotoResponseDto
                {
                    Success = false,
                    Message = "Invalid user ID"
                });
            }

            // Verify authorization (the attribute handles this, but we log it)
            if (id != currentUserId)
            {
                var userRoles = _authService.GetUserRoles(User);
                var isAdmin = userRoles.Contains("SuperAdmin") || userRoles.Contains("SocietyAdmin");

                if (!isAdmin)
                {
                    _logger.LogWarning("Unauthorized attempt to upload profile photo: User {UserId} for Target {TargetId}", 
                        currentUserId, id);
                    return Forbid();
                }

                _logger.LogInformation("Admin {AdminId} uploading profile photo for user {UserId}", 
                    currentUserId, id);
            }

            var result = await _userProfileService.UpdateProfilePhotoAsync(id, photoFile);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile photo for user {UserId}", id);
            return StatusCode(500, new ProfilePhotoResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Get user's profile photo with secure SAS URL
    /// Users can access their own photo, admins can access any photo within their society scope
    /// </summary>
    /// <param name="id">User ID</param>
    /// <returns>Secure profile photo URL</returns>
    [HttpGet("{id:guid}/photo")]
    [ResourceOwnerOrAdmin]
    public async Task<ActionResult<object>> GetProfilePhoto(Guid id)
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var photoUrl = await _userProfileService.GetProfilePhotoUrlAsync(id);

            if (string.IsNullOrEmpty(photoUrl))
            {
                return NotFound(new
                {
                    success = false,
                    message = "Profile photo not found"
                });
            }

            return Ok(new
            {
                success = true,
                photoUrl = photoUrl,
                message = "Profile photo retrieved successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile photo for user {UserId}", id);
            return StatusCode(500, new
            {
                success = false,
                message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Assign roles to user
    /// Admins can assign roles to users within their society scope
    /// </summary>
    /// <param name="id">User ID</param>
    /// <param name="dto">Role assignment data</param>
    /// <returns>Role assignment result</returns>
    [HttpPost("{id:guid}/roles")]
    [AdminRoles]
    public async Task<ActionResult<RoleAssignmentResponseDto>> AssignRolesToUser(Guid id, [FromBody] AssignRolesDto dto)
    {
        try
        {
            // Check if admin can access this user
            if (!await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to manage roles for this user");
            }

            // Validate society scope - ensure roles belong to the same society as the admin or are system-wide
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid current user ID");
            }

            // Get admin's society for validation
            var userRoles = _authService.GetUserRoles(User);
            Guid? adminSocietyId = null;
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyIdStr = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyIdStr) && Guid.TryParse(userSocietyIdStr, out var societyGuid))
                {
                    adminSocietyId = societyGuid;
                }
            }

            var result = await _roleService.AssignRolesToUserAsync(id, dto.RoleIds, adminSocietyId, currentUserId);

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
            _logger.LogError(ex, "Error assigning roles to user {UserId}", id);
            return StatusCode(500, new RoleAssignmentResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Get roles assigned to user
    /// Users can view their own roles, admins can view roles of users within their society scope
    /// </summary>
    /// <param name="id">User ID</param>
    /// <returns>List of roles assigned to the user</returns>
    [HttpGet("{id:guid}/roles")]
    [ResourceOwnerOrAdmin]
    public async Task<ActionResult<UserRolesResponseDto>> GetUserRoles(Guid id)
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            // Check if admin can access this user (for non-self requests)
            if (id != currentUserId && !await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to view roles for this user");
            }

            // Get user roles with society scope validation
            var userRoles = _authService.GetUserRoles(User);
            Guid? societyScope = null;
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyIdStr = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyIdStr) && Guid.TryParse(userSocietyIdStr, out var societyGuid))
                {
                    societyScope = societyGuid;
                }
            }

            var result = await _roleService.GetUserRolesAsync(id, societyScope);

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
            _logger.LogError(ex, "Error getting roles for user {UserId}", id);
            return StatusCode(500, new UserRolesResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Remove roles from user
    /// Admins can remove roles from users within their society scope
    /// </summary>
    /// <param name="id">User ID</param>
    /// <param name="dto">Role removal data</param>
    /// <returns>Role removal result</returns>
    [HttpDelete("{id:guid}/roles")]
    [AdminRoles]
    public async Task<ActionResult<RoleAssignmentResponseDto>> RemoveRolesFromUser(Guid id, [FromBody] RemoveRolesDto dto)
    {
        try
        {
            // Check if admin can access this user
            if (!await _authService.CanAccessResourceAsync(User, id))
            {
                return Forbid("You don't have permission to manage roles for this user");
            }

            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid current user ID");
            }

            // Get admin's society for validation
            var userRoles = _authService.GetUserRoles(User);
            Guid? adminSocietyId = null;
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyIdStr = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyIdStr) && Guid.TryParse(userSocietyIdStr, out var societyGuid))
                {
                    adminSocietyId = societyGuid;
                }
            }

            var result = await _roleService.RemoveRolesFromUserAsync(id, dto.RoleIds, adminSocietyId, currentUserId);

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
            _logger.LogError(ex, "Error removing roles from user {UserId}", id);
            return StatusCode(500, new RoleAssignmentResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Get CSV import template
    /// Download a CSV template file with sample data for user import
    /// </summary>
    /// <returns>CSV template file</returns>
    [HttpGet("import/template")]
    [AdminRoles]
    public async Task<IActionResult> GetImportTemplate()
    {
        try
        {
            var template = await _importExportService.GetImportTemplateAsync();
            return File(template.FileContent, "text/csv", template.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting import template");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Validate CSV file structure
    /// Check if the uploaded CSV file has the correct structure before import
    /// </summary>
    /// <param name="csvFile">CSV file to validate</param>
    /// <returns>Validation result</returns>
    [HttpPost("import/validate")]
    [AdminRoles]
    public async Task<ActionResult<object>> ValidateCsvFile(IFormFile csvFile)
    {
        try
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                return BadRequest(new { success = false, message = "CSV file is required" });
            }

            var isValid = await _importExportService.ValidateCsvStructureAsync(csvFile);

            return Ok(new
            {
                success = isValid,
                message = isValid ? "CSV file structure is valid" : "CSV file structure is invalid. Please check the required columns.",
                fileName = csvFile.FileName,
                fileSize = csvFile.Length
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating CSV file");
            return StatusCode(500, new { success = false, message = "Internal server error occurred" });
        }
    }

    /// <summary>
    /// Import users from CSV file
    /// Bulk import users with unit mapping from CSV file
    /// SuperAdmin can import to any society, SocietyAdmin can import only to their society
    /// </summary>
    /// <param name="importDto">Import parameters and CSV file</param>
    /// <returns>Import result with success/failure details</returns>
    [HttpPost("import")]
    [AdminRoles]
    public async Task<ActionResult<UserImportResultDto>> ImportUsers([FromForm] UserImportDto importDto)
    {
        try
        {
            // Validate society scope for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyId) || 
                    !Guid.TryParse(userSocietyId, out var societyGuid) ||
                    importDto.SocietyId != societyGuid)
                {
                    return Forbid("You can only import users to your own society");
                }
            }

            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var result = await _importExportService.ImportUsersAsync(importDto, currentUserId);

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
            _logger.LogError(ex, "Error importing users");
            return StatusCode(500, new UserImportResultDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Get import progress
    /// Track the progress of a bulk import operation
    /// </summary>
    /// <param name="importId">Import operation ID</param>
    /// <returns>Import progress details</returns>
    [HttpGet("import/{importId}/progress")]
    [AdminRoles]
    public async Task<ActionResult<ImportProgressDto>> GetImportProgress(string importId)
    {
        try
        {
            var progress = await _importExportService.GetImportProgressAsync(importId);

            if (progress == null)
            {
                return NotFound(new { success = false, message = "Import operation not found" });
            }

            return Ok(progress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting import progress for {ImportId}", importId);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Export users to CSV file
    /// Bulk export users with filtering options
    /// SuperAdmin can export from any society, SocietyAdmin can export only from their society
    /// </summary>
    /// <param name="exportDto">Export filters and options</param>
    /// <returns>CSV file with user data</returns>
    [HttpPost("export")]
    [AdminRoles]
    public async Task<IActionResult> ExportUsers([FromBody] UserExportDto exportDto)
    {
        try
        {
            // Apply society scope for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyId) && Guid.TryParse(userSocietyId, out var societyGuid))
                {
                    exportDto.SocietyId = societyGuid;
                }
                else
                {
                    return BadRequest("Invalid society information for current user");
                }
            }

            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var result = await _importExportService.ExportUsersAsync(exportDto, currentUserId);

            if (result.Success)
            {
                return File(result.CsvData!, "text/csv", result.FileName!);
            }
            else
            {
                return BadRequest(new { success = false, message = result.Message });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting users");
            return StatusCode(500, new { success = false, message = "Internal server error occurred" });
        }
    }

    /// <summary>
    /// Get export statistics
    /// Preview the number of users that would be exported with current filters
    /// </summary>
    /// <param name="exportDto">Export filters</param>
    /// <returns>Export preview statistics</returns>
    [HttpPost("export/preview")]
    [AdminRoles]
    public async Task<ActionResult<object>> GetExportPreview([FromBody] UserExportDto exportDto)
    {
        try
        {
            // Apply society scope for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyId) && Guid.TryParse(userSocietyId, out var societyGuid))
                {
                    exportDto.SocietyId = societyGuid;
                }
                else
                {
                    return BadRequest("Invalid society information for current user");
                }
            }

            // Build preview query (similar to export but just count)
            var query = _context.Users.AsQueryable();

            if (exportDto.SocietyId.HasValue)
            {
                query = query.Where(u => u.SocietyId == exportDto.SocietyId.Value);
            }

            if (exportDto.WingId.HasValue)
            {
                query = query.Where(u => u.OwnedUnits.Any(unit => unit.WingId == exportDto.WingId.Value));
            }

            if (!exportDto.IncludeInactiveUsers)
            {
                query = query.Where(u => u.Status == 1); // Active status
            }

            var totalCount = await query.CountAsync();

            return Ok(new
            {
                success = true,
                totalUsers = totalCount,
                message = $"{totalCount} users would be exported with current filters",
                exportFilters = new
                {
                    societyId = exportDto.SocietyId,
                    wingId = exportDto.WingId,
                    buildingName = exportDto.BuildingName,
                    includeInactiveUsers = exportDto.IncludeInactiveUsers,
                    roleNames = exportDto.RoleNames,
                    userStatuses = exportDto.UserStatuses
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting export preview");
            return StatusCode(500, new { success = false, message = "Internal server error occurred" });
        }
    }

    /// <summary>
    /// Get import history for current user or society
    /// Users can see their own import history, admins can see their society's import history
    /// </summary>
    /// <param name="take">Number of records to retrieve</param>
    /// <returns>List of import history records</returns>
    [HttpGet("import/history")]
    [AdminRoles]
    public async Task<ActionResult<List<ImportHistory>>> GetImportHistory([FromQuery] int take = 20)
    {
        try
        {
            var currentUserIdStr = _authService.GetUserId(User);
            if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return BadRequest("Invalid user ID");
            }

            var userRoles = _authService.GetUserRoles(User);

            List<ImportHistory> history;

            if (userRoles.Contains("SuperAdmin"))
            {
                // SuperAdmin can see all import history across societies
                history = await _context.ImportHistories
                    .Include(ih => ih.Society)
                    .Include(ih => ih.ImportedByUser)
                    .OrderByDescending(ih => ih.StartedAt)
                    .Take(take)
                    .ToListAsync();
            }
            else
            {
                // SocietyAdmin can see only their society's import history
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyId) || !Guid.TryParse(userSocietyId, out var societyGuid))
                {
                    return BadRequest("Invalid society information");
                }

                history = await _importHistoryService.GetSocietyImportHistoryAsync(societyGuid, take);
            }

            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving import history");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get detailed import history record
    /// Get detailed information about a specific import operation
    /// </summary>
    /// <param name="importId">Import operation ID</param>
    /// <returns>Detailed import history</returns>
    [HttpGet("import/history/{importId}")]
    [AdminRoles]
    public async Task<ActionResult<ImportHistory>> GetImportHistoryDetails(string importId)
    {
        try
        {
            var importHistory = await _importHistoryService.GetImportHistoryAsync(importId);

            if (importHistory == null)
            {
                return NotFound("Import history not found");
            }

            // Check society access for non-SuperAdmin users
            var userRoles = _authService.GetUserRoles(User);
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyId) || 
                    !Guid.TryParse(userSocietyId, out var societyGuid) ||
                    importHistory.SocietyId != societyGuid)
                {
                    return Forbid("You can only view import history for your own society");
                }
            }

            return Ok(importHistory);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving import history details for {ImportId}", importId);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get import statistics
    /// Get statistical information about import operations
    /// </summary>
    /// <param name="fromDate">Start date for statistics (optional)</param>
    /// <param name="toDate">End date for statistics (optional)</param>
    /// <returns>Import statistics</returns>
    [HttpGet("import/stats")]
    [AdminRoles]
    public async Task<ActionResult<ImportHistoryStatsDto>> GetImportStats([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            Guid? societyScope = null;

            // Apply society scope for non-SuperAdmin users
            if (!userRoles.Contains("SuperAdmin"))
            {
                var userSocietyId = _authService.GetUserSocietyId(User);
                if (!string.IsNullOrEmpty(userSocietyId) && Guid.TryParse(userSocietyId, out var societyGuid))
                {
                    societyScope = societyGuid;
                }
                else
                {
                    return BadRequest("Invalid society information");
                }
            }

            var stats = await _importHistoryService.GetImportStatsAsync(societyScope, fromDate, toDate);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving import statistics");
            return StatusCode(500, "Internal server error occurred");
        }
    }
}