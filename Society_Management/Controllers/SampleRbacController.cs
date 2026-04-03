using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using Society_Management.Models.DTOs.Auth;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Sample controller demonstrating RBAC policies and authorization
/// This controller shows various authorization patterns used throughout the system
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SampleRbacController : ControllerBase
{
    private readonly ISocietyAuthorizationService _authService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<SampleRbacController> _logger;

    public SampleRbacController(
        ISocietyAuthorizationService authService,
        IAuthorizationService authorizationService,
        ILogger<SampleRbacController> logger)
    {
        _authService = authService;
        _authorizationService = authorizationService;
        _logger = logger;
    }

    /// <summary>
    /// SuperAdmin only endpoint - system-wide operations
    /// </summary>
    [HttpGet("system-config")]
    [SuperAdminOnly]
    public IActionResult GetSystemConfiguration()
    {
        return Ok(new { 
            message = "System configuration accessed by SuperAdmin",
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            roles = _authService.GetUserRoles(User)
        });
    }

    /// <summary>
    /// Society admin endpoint - society management
    /// </summary>
    [HttpGet("society-settings")]
    [SocietyAdmin]
    public IActionResult GetSocietySettings()
    {
        var societyId = _authService.GetUserSocietyId(User);
        return Ok(new { 
            message = "Society settings accessed",
            societyId = societyId,
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            roles = _authService.GetUserRoles(User)
        });
    }

    /// <summary>
    /// Admin roles endpoint - general administrative operations
    /// </summary>
    [HttpGet("admin-dashboard")]
    [AdminRoles]
    public IActionResult GetAdminDashboard()
    {
        return Ok(new { 
            message = "Admin dashboard accessed",
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            societyId = _authService.GetUserSocietyId(User),
            roles = _authService.GetUserRoles(User)
        });
    }

    /// <summary>
    /// Security personnel endpoint - security operations
    /// </summary>
    [HttpGet("security-panel")]
    [SecurityPersonnel]
    public IActionResult GetSecurityPanel()
    {
        return Ok(new { 
            message = "Security panel accessed",
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            societyId = _authService.GetUserSocietyId(User),
            roles = _authService.GetUserRoles(User)
        });
    }

    /// <summary>
    /// Resident endpoint - resident-specific operations
    /// </summary>
    [HttpGet("resident-portal")]
    [Resident]
    public IActionResult GetResidentPortal()
    {
        return Ok(new { 
            message = "Resident portal accessed",
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            societyId = _authService.GetUserSocietyId(User),
            roles = _authService.GetUserRoles(User)
        });
    }

    /// <summary>
    /// Society user endpoint - any authenticated society user
    /// </summary>
    [HttpGet("society-info")]
    [SocietyUser]
    public IActionResult GetSocietyInfo()
    {
        return Ok(new { 
            message = "Society information accessed",
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            societyId = _authService.GetUserSocietyId(User),
            roles = _authService.GetUserRoles(User)
        });
    }

    /// <summary>
    /// Cross-society endpoint - operations across multiple societies
    /// </summary>
    [HttpGet("cross-society-report")]
    [CrossSociety]
    public IActionResult GetCrossSocietyReport()
    {
        return Ok(new { 
            message = "Cross-society report accessed",
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            roles = _authService.GetUserRoles(User),
            note = "Only SuperAdmin can access this endpoint"
        });
    }

    /// <summary>
    /// Resource ownership example - user can access own data or admin can access any
    /// </summary>
    [HttpGet("profile/{userId:guid}")]
    [ResourceOwnerOrAdmin]
    public async Task<IActionResult> GetUserProfile(Guid userId)
    {
        // Additional authorization check at service level
        var currentUserIdStr = _authService.GetUserId(User);
        if (!Guid.TryParse(currentUserIdStr, out var currentUserId))
        {
            return BadRequest("Invalid user ID");
        }

        // Check if current user can access the requested profile
        if (!await _authService.CanAccessResourceAsync(User, userId))
        {
            return Forbid("You don't have permission to access this profile");
        }

        return Ok(new { 
            message = "User profile accessed",
            requestedUserId = userId,
            currentUserId = currentUserId,
            societyId = _authService.GetUserSocietyId(User),
            roles = _authService.GetUserRoles(User),
            isOwner = currentUserId == userId
        });
    }

    /// <summary>
    /// Manual authorization example using policy checks
    /// </summary>
    [HttpPost("manual-auth-check")]
    [SocietyScope]
    public async Task<IActionResult> ManualAuthorizationCheck([FromBody] object request)
    {
        // Manual policy check
        var authResult = await _authorizationService.AuthorizeAsync(User, "SocietyAdmin");
        
        if (authResult.Succeeded)
        {
            return Ok(new { 
                message = "Manual authorization succeeded - you are a Society Admin",
                userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                roles = _authService.GetUserRoles(User)
            });
        }
        else
        {
            return Ok(new { 
                message = "Manual authorization failed - you are not a Society Admin",
                userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                roles = _authService.GetUserRoles(User),
                reason = string.Join(", ", authResult.Failure?.FailureReasons.Select(r => r.Message) ?? new[] { "Unknown" })
            });
        }
    }

    /// <summary>
    /// Role and permission information endpoint
    /// </summary>
    [HttpGet("auth-info")]
    [SocietyUser]
    public IActionResult GetAuthorizationInfo()
    {
        var userId = _authService.GetUserId(User);
        var societyId = _authService.GetUserSocietyId(User);
        var roles = _authService.GetUserRoles(User);
        
        var permissions = User.Claims
            .Where(c => c.Type == "permission")
            .Select(c => c.Value)
            .ToList();

        var scope = User.FindFirst("scope")?.Value;

        return Ok(new
        {
            userId = userId,
            societyId = societyId,
            roles = roles,
            permissions = permissions,
            scope = scope,
            claims = User.Claims.Select(c => new { type = c.Type, value = c.Value }).ToList()
        });
    }

    /// <summary>
    /// Society validation example
    /// </summary>
    [HttpGet("validate-society/{societyId:guid}")]
    [SocietyUser]
    public async Task<IActionResult> ValidateSocietyAccess(Guid societyId)
    {
        var canAccess = await _authService.ValidateSocietyScopeAsync(User, societyId);
        var userSocietyId = _authService.GetUserSocietyId(User);

        return Ok(new
        {
            canAccess = canAccess,
            requestedSocietyId = societyId,
            userSocietyId = userSocietyId,
            roles = _authService.GetUserRoles(User),
            message = canAccess 
                ? "You can access resources from this society"
                : "You cannot access resources from this society"
        });
    }

    /// <summary>
    /// Flexible role authorization example
    /// </summary>
    [HttpGet("flexible-roles")]
    [RequireRoles("SuperAdmin", "SocietyAdmin", "Security")]
    public IActionResult FlexibleRoleAuthorization()
    {
        return Ok(new
        {
            message = "Accessed with flexible role authorization",
            userId = _authService.GetUserId(User),
            roles = _authService.GetUserRoles(User),
            allowedRoles = new[] { "SuperAdmin", "SocietyAdmin", "Security" }
        });
    }
}