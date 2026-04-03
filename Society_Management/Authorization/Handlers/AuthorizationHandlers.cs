using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Society_Management.Authorization.Requirements;

namespace Society_Management.Authorization.Handlers;

/// <summary>
/// Handler for role-based authorization
/// </summary>
public class RoleAuthorizationHandler : AuthorizationHandler<RoleRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, RoleRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var userRoles = context.User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        if (requirement.AllowedRoles.Any(role => userRoles.Contains(role)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handler for society-scoped authorization
/// </summary>
public class SocietyScopeAuthorizationHandler : AuthorizationHandler<SocietyScopeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SocietyScopeRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var userSocietyId = context.User.FindFirst("society_id")?.Value;

        // If requirement doesn't need society, succeed
        if (!requirement.RequireSociety)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // SuperAdmin can access across societies
        var userRoles = context.User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        if (userRoles.Contains("SuperAdmin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Check if user has society ID
        if (!string.IsNullOrEmpty(userSocietyId) && Guid.TryParse(userSocietyId, out _))
        {
            // Additional society scope validation would be done at the resource level
            // For now, having a valid society ID is sufficient
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handler for society admin authorization
/// </summary>
public class SocietyAdminAuthorizationHandler : AuthorizationHandler<SocietyAdminRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SocietyAdminRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var userRoles = context.User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        // Check for SuperAdmin
        if (requirement.AllowSuperAdmin && userRoles.Contains("SuperAdmin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Check for SocietyAdmin
        if (userRoles.Contains("SocietyAdmin"))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handler for resource ownership authorization
/// </summary>
public class ResourceOwnershipAuthorizationHandler : AuthorizationHandler<ResourceOwnershipRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ResourceOwnershipRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var currentUserId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var resourceUserId = context.User.FindFirst(requirement.ResourceUserIdClaimName)?.Value;

        // If admin access is allowed and user is admin
        if (requirement.AllowAdminAccess)
        {
            var userRoles = context.User.Claims
                .Where(c => c.Type == ClaimTypes.Role)
                .Select(c => c.Value)
                .ToList();

            if (userRoles.Contains("SuperAdmin") || userRoles.Contains("SocietyAdmin"))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }
        }

        // Check resource ownership
        if (!string.IsNullOrEmpty(currentUserId) && 
            !string.IsNullOrEmpty(resourceUserId) && 
            currentUserId == resourceUserId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handler for cross-society operations
/// </summary>
public class CrossSocietyAuthorizationHandler : AuthorizationHandler<CrossSocietyRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, CrossSocietyRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var userRoles = context.User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        if (requirement.StrictSuperAdminOnly)
        {
            if (userRoles.Contains("SuperAdmin"))
            {
                context.Succeed(requirement);
            }
        }
        else
        {
            // More lenient cross-society access (could include system admins, etc.)
            if (userRoles.Contains("SuperAdmin"))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handler for security personnel operations
/// </summary>
public class SecurityPersonnelAuthorizationHandler : AuthorizationHandler<SecurityPersonnelRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SecurityPersonnelRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var userRoles = context.User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        // Check for Security role
        if (userRoles.Contains("Security"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Include admins if specified
        if (requirement.IncludeAdmins)
        {
            if (userRoles.Contains("SuperAdmin") || userRoles.Contains("SocietyAdmin"))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}