using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Society_Management.Data;

namespace Society_Management.Authorization.Services;

public interface ISocietyAuthorizationService
{
    Task<bool> UserBelongsToSocietyAsync(Guid userId, Guid societyId);
    Task<bool> ValidateSocietyScopeAsync(ClaimsPrincipal user, Guid? resourceSocietyId);
    Task<bool> CanAccessResourceAsync(ClaimsPrincipal user, Guid resourceUserId, Guid? resourceSocietyId = null);
    Task<bool> IsUserAdminAsync(Guid userId);
    Task<bool> IsUserSuperAdminAsync(Guid userId);
    Task<Guid?> GetUserSocietyScopeAsync(Guid userId);
    string? GetUserSocietyId(ClaimsPrincipal user);
    string? GetUserId(ClaimsPrincipal user);
    List<string> GetUserRoles(ClaimsPrincipal user);
}

public class SocietyAuthorizationService : ISocietyAuthorizationService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<SocietyAuthorizationService> _logger;

    public SocietyAuthorizationService(
        SocietyManagementDbContext context,
        ILogger<SocietyAuthorizationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> UserBelongsToSocietyAsync(Guid userId, Guid societyId)
    {
        try
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == userId);

            return user?.SocietyId == societyId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user {UserId} belongs to society {SocietyId}", userId, societyId);
            return false;
        }
    }

    public async Task<bool> ValidateSocietyScopeAsync(ClaimsPrincipal user, Guid? resourceSocietyId)
    {
        try
        {
            var userRoles = GetUserRoles(user);

            // SuperAdmin can access any society
            if (userRoles.Contains("SuperAdmin"))
            {
                return true;
            }

            // If no resource society specified, check if user has a society
            if (!resourceSocietyId.HasValue)
            {
                var userSocietyIdStr = GetUserSocietyId(user);
                return !string.IsNullOrEmpty(userSocietyIdStr);
            }

            // Check if user's society matches resource society
            var userSocietyIdString = GetUserSocietyId(user);
            if (string.IsNullOrEmpty(userSocietyIdString) || !Guid.TryParse(userSocietyIdString, out var parsedUserSocietyId))
            {
                return false;
            }

            return parsedUserSocietyId == resourceSocietyId.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating society scope");
            return false;
        }
    }

    public async Task<bool> CanAccessResourceAsync(ClaimsPrincipal user, Guid resourceUserId, Guid? resourceSocietyId = null)
    {
        try
        {
            var currentUserIdStr = GetUserId(user);
            var userRoles = GetUserRoles(user);

            if (string.IsNullOrEmpty(currentUserIdStr) || !Guid.TryParse(currentUserIdStr, out var currentUserId))
            {
                return false;
            }

            // SuperAdmin can access any resource
            if (userRoles.Contains("SuperAdmin"))
            {
                return true;
            }

            // Resource owner can access their own resource
            if (currentUserId == resourceUserId)
            {
                return true;
            }

            // Society admin can access resources within their society
            if (userRoles.Contains("SocietyAdmin") && resourceSocietyId.HasValue)
            {
                return await ValidateSocietyScopeAsync(user, resourceSocietyId.Value);
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking resource access for user {UserId}", resourceUserId);
            return false;
        }
    }

    public async Task<bool> IsUserAdminAsync(Guid userId)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null) return false;

            var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
            return roles.Contains("SuperAdmin") || roles.Contains("SocietyAdmin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user {UserId} is admin", userId);
            return false;
        }
    }

    public async Task<bool> IsUserSuperAdminAsync(Guid userId)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null) return false;

            var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
            return roles.Contains("SuperAdmin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user {UserId} is super admin", userId);
            return false;
        }
    }

    public async Task<Guid?> GetUserSocietyScopeAsync(Guid userId)
    {
        try
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == userId);

            return user?.SocietyId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society scope for user {UserId}", userId);
            return null;
        }
    }

    public string? GetUserSocietyId(ClaimsPrincipal user)
    {
        return user.FindFirst("society_id")?.Value ?? user.FindFirst("society_scope")?.Value;
    }

    public string? GetUserId(ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst("user_id")?.Value;
    }

    public List<string> GetUserRoles(ClaimsPrincipal user)
    {
        return user.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => c.Value)
            .Distinct()
            .ToList();
    }
}