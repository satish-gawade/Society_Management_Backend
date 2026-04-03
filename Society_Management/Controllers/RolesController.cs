using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using Society_Management.Models.DTOs.Role;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for role management and CRUD operations
/// Supports system-wide roles (SuperAdmin) and society-specific custom roles (SocietyAdmin)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;
    private readonly IPermissionService _permissionService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<RolesController> _logger;

    public RolesController(
        IRoleService roleService,
        IPermissionService permissionService,
        ISocietyAuthorizationService authService,
        ILogger<RolesController> logger)
    {
        _roleService = roleService;
        _permissionService = permissionService;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Get all available permissions grouped by category
    /// </summary>
    /// <returns>List of permission categories with permissions</returns>
    [HttpGet("permissions")]
    [AdminRoles]
    public ActionResult<List<PermissionCategoryDto>> GetPermissions()
    {
        try
        {
            var permissions = _permissionService.GetAllPermissions();
            return Ok(permissions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get permissions by category
    /// </summary>
    /// <param name="category">Permission category</param>
    /// <returns>List of permissions in the category</returns>
    [HttpGet("permissions/{category}")]
    [AdminRoles]
    public ActionResult<List<PermissionDto>> GetPermissionsByCategory(string category)
    {
        try
        {
            var permissions = _permissionService.GetPermissionsByCategory(category);
            return Ok(permissions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions for category {Category}", category);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Search and filter roles
    /// SuperAdmin sees all roles, SocietyAdmin sees system roles + their society's custom roles
    /// </summary>
    /// <param name="searchDto">Search criteria</param>
    /// <returns>Paginated list of roles</returns>
    [HttpGet]
    [AdminRoles]
    public async Task<ActionResult<RoleListDto>> GetRoles([FromQuery] RoleSearchDto searchDto)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");
            
            Guid? societyScope = null;
            if (!isSuperAdmin)
            {
                var societyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(societyIdStr) || !Guid.TryParse(societyIdStr, out var societyId))
                {
                    return BadRequest("Invalid society information");
                }
                societyScope = societyId;
            }

            var result = await _roleService.GetRolesAsync(searchDto, societyScope);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get role by ID
    /// SuperAdmin can access any role, SocietyAdmin can access system roles + their society's roles
    /// </summary>
    /// <param name="id">Role ID</param>
    /// <returns>Role details</returns>
    [HttpGet("{id:int}")]
    [AdminRoles]
    public async Task<ActionResult<RoleDto>> GetRole(int id)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");
            
            Guid? societyScope = null;
            if (!isSuperAdmin)
            {
                var societyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(societyIdStr) || !Guid.TryParse(societyIdStr, out var societyId))
                {
                    return BadRequest("Invalid society information");
                }
                societyScope = societyId;
            }

            var role = await _roleService.GetRoleByIdAsync(id, societyScope);

            if (role == null)
            {
                return NotFound("Role not found");
            }

            return Ok(role);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving role {RoleId}", id);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Create a new role
    /// SuperAdmin can create system-wide roles, SocietyAdmin can create custom roles for their society
    /// </summary>
    /// <param name="dto">Role creation data</param>
    /// <returns>Created role information</returns>
    [HttpPost]
    [AdminRoles]
    public async Task<ActionResult<RoleOperationResponseDto>> CreateRole(CreateRoleDto dto)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");

            // Validate society scope
            if (dto.SocietyId.HasValue)
            {
                if (!isSuperAdmin)
                {
                    // Society admin can only create roles for their own society
                    var userSocietyIdStr = _authService.GetUserSocietyId(User);
                    if (string.IsNullOrEmpty(userSocietyIdStr) || 
                        !Guid.TryParse(userSocietyIdStr, out var userSocietyId) ||
                        dto.SocietyId.Value != userSocietyId)
                    {
                        return Forbid("You can only create roles for your own society");
                    }
                }
            }
            else
            {
                // Only SuperAdmin can create system-wide roles (SocietyId = null)
                if (!isSuperAdmin)
                {
                    return Forbid("Only SuperAdmin can create system-wide roles");
                }
            }

            var result = await _roleService.CreateRoleAsync(dto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return CreatedAtAction(nameof(GetRole), new { id = result.Role!.RoleId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating role");
            return StatusCode(500, new RoleOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Update an existing role
    /// Cannot modify system roles. Society scope is enforced.
    /// </summary>
    /// <param name="id">Role ID</param>
    /// <param name="dto">Role update data</param>
    /// <returns>Updated role information</returns>
    [HttpPut("{id:int}")]
    [AdminRoles]
    public async Task<ActionResult<RoleOperationResponseDto>> UpdateRole(int id, UpdateRoleDto dto)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");
            
            Guid? societyScope = null;
            if (!isSuperAdmin)
            {
                var societyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(societyIdStr) || !Guid.TryParse(societyIdStr, out var societyId))
                {
                    return BadRequest("Invalid society information");
                }
                societyScope = societyId;
            }

            var result = await _roleService.UpdateRoleAsync(id, dto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating role {RoleId}", id);
            return StatusCode(500, new RoleOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Delete a role
    /// Cannot delete system roles or roles assigned to users. Society scope is enforced.
    /// </summary>
    /// <param name="id">Role ID</param>
    /// <returns>Deletion result</returns>
    [HttpDelete("{id:int}")]
    [AdminRoles]
    public async Task<ActionResult<RoleOperationResponseDto>> DeleteRole(int id)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");
            
            Guid? societyScope = null;
            if (!isSuperAdmin)
            {
                var societyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(societyIdStr) || !Guid.TryParse(societyIdStr, out var societyId))
                {
                    return BadRequest("Invalid society information");
                }
                societyScope = societyId;
            }

            var result = await _roleService.DeleteRoleAsync(id, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting role {RoleId}", id);
            return StatusCode(500, new RoleOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Assign a role to a user
    /// </summary>
    /// <param name="dto">Role assignment data</param>
    /// <returns>Assignment result</returns>
    [HttpPost("assign")]
    [AdminRoles]
    public async Task<ActionResult<RoleOperationResponseDto>> AssignRole(AssignRoleDto dto)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");

            // Validate society scope for role assignment
            if (dto.SocietyId.HasValue && !isSuperAdmin)
            {
                var userSocietyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyIdStr) || 
                    !Guid.TryParse(userSocietyIdStr, out var userSocietyId) ||
                    dto.SocietyId.Value != userSocietyId)
                {
                    return Forbid("You can only assign roles within your own society");
                }
            }

            var result = await _roleService.AssignRoleToUserAsync(dto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning role {RoleId} to user {UserId}", dto.RoleId, dto.UserId);
            return StatusCode(500, new RoleOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Remove a role from a user
    /// </summary>
    /// <param name="dto">Role removal data</param>
    /// <returns>Removal result</returns>
    [HttpPost("remove")]
    [AdminRoles]
    public async Task<ActionResult<RoleOperationResponseDto>> RemoveRole(RemoveRoleDto dto)
    {
        try
        {
            var result = await _roleService.RemoveRoleFromUserAsync(dto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing role {RoleId} from user {UserId}", dto.RoleId, dto.UserId);
            return StatusCode(500, new RoleOperationResponseDto
            {
                Success = false,
                Message = "Internal server error occurred"
            });
        }
    }

    /// <summary>
    /// Get roles assigned to a specific user
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <returns>List of user roles</returns>
    [HttpGet("user/{userId:guid}")]
    [AdminRoles]
    public async Task<ActionResult<List<RoleDto>>> GetUserRoles(Guid userId)
    {
        try
        {
            var roles = await _roleService.GetUserRolesAsync(userId);
            return Ok(roles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles for user {UserId}", userId);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get all system roles
    /// </summary>
    /// <returns>List of system roles</returns>
    [HttpGet("system")]
    [SuperAdminOnly]
    public async Task<ActionResult<List<RoleDto>>> GetSystemRoles()
    {
        try
        {
            var roles = await _roleService.GetSystemRolesAsync();
            return Ok(roles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving system roles");
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Get custom roles for a specific society
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>List of society-specific roles</returns>
    [HttpGet("society/{societyId:guid}")]
    [SocietyScope]
    public async Task<ActionResult<List<RoleDto>>> GetSocietyRoles(Guid societyId)
    {
        try
        {
            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");

            if (!isSuperAdmin)
            {
                // Validate society access
                var userSocietyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyIdStr) || 
                    !Guid.TryParse(userSocietyIdStr, out var userSocietyId) ||
                    societyId != userSocietyId)
                {
                    return Forbid("You can only access roles for your own society");
                }
            }

            var roles = await _roleService.GetSocietyRolesAsync(societyId);
            return Ok(roles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles for society {SocietyId}", societyId);
            return StatusCode(500, "Internal server error occurred");
        }
    }

    /// <summary>
    /// Check if a role name is available
    /// </summary>
    /// <param name="name">Role name to check</param>
    /// <param name="societyId">Society ID (optional, for society-specific roles)</param>
    /// <returns>Availability status</returns>
    [HttpGet("check-name")]
    [AdminRoles]
    public async Task<ActionResult<object>> CheckRoleNameAvailability([FromQuery] string name, [FromQuery] Guid? societyId)
    {
        try
        {
            if (string.IsNullOrEmpty(name))
            {
                return BadRequest("Role name is required");
            }

            var userRoles = _authService.GetUserRoles(User);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");

            // Validate society scope
            if (societyId.HasValue && !isSuperAdmin)
            {
                var userSocietyIdStr = _authService.GetUserSocietyId(User);
                if (string.IsNullOrEmpty(userSocietyIdStr) || 
                    !Guid.TryParse(userSocietyIdStr, out var userSocietyId) ||
                    societyId.Value != userSocietyId)
                {
                    return Forbid("You can only check role names within your own society");
                }
            }

            var isAvailable = await _roleService.IsRoleNameUniqueAsync(name, societyId);
            
            return Ok(new
            {
                name = name,
                societyId = societyId,
                isAvailable = isAvailable,
                message = isAvailable ? "Role name is available" : "Role name already exists in the specified scope"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking role name availability");
            return StatusCode(500, "Internal server error occurred");
        }
    }
}