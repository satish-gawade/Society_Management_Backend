using Microsoft.AspNetCore.Authorization;

namespace Society_Management.Authorization.Requirements;

/// <summary>
/// Requirement for role-based authorization
/// </summary>
public class RoleRequirement : IAuthorizationRequirement
{
    public string[] AllowedRoles { get; }

    public RoleRequirement(params string[] allowedRoles)
    {
        AllowedRoles = allowedRoles ?? throw new ArgumentNullException(nameof(allowedRoles));
    }
}

/// <summary>
/// Requirement for society-scoped authorization
/// Ensures user can only access resources within their society
/// </summary>
public class SocietyScopeRequirement : IAuthorizationRequirement
{
    public bool RequireSociety { get; }

    public SocietyScopeRequirement(bool requireSociety = true)
    {
        RequireSociety = requireSociety;
    }
}

/// <summary>
/// Requirement for admin-level operations within a society
/// </summary>
public class SocietyAdminRequirement : IAuthorizationRequirement
{
    public bool AllowSuperAdmin { get; }

    public SocietyAdminRequirement(bool allowSuperAdmin = true)
    {
        AllowSuperAdmin = allowSuperAdmin;
    }
}

/// <summary>
/// Requirement for resource ownership
/// Ensures user can only access their own resources or admin can access any
/// </summary>
public class ResourceOwnershipRequirement : IAuthorizationRequirement
{
    public string ResourceUserIdClaimName { get; }
    public bool AllowAdminAccess { get; }

    public ResourceOwnershipRequirement(string resourceUserIdClaimName = "resource_user_id", bool allowAdminAccess = true)
    {
        ResourceUserIdClaimName = resourceUserIdClaimName;
        AllowAdminAccess = allowAdminAccess;
    }
}

/// <summary>
/// Requirement for cross-society operations (SuperAdmin only)
/// </summary>
public class CrossSocietyRequirement : IAuthorizationRequirement
{
    public bool StrictSuperAdminOnly { get; }

    public CrossSocietyRequirement(bool strictSuperAdminOnly = true)
    {
        StrictSuperAdminOnly = strictSuperAdminOnly;
    }
}

/// <summary>
/// Requirement for security personnel operations
/// </summary>
public class SecurityPersonnelRequirement : IAuthorizationRequirement
{
    public bool IncludeAdmins { get; }

    public SecurityPersonnelRequirement(bool includeAdmins = true)
    {
        IncludeAdmins = includeAdmins;
    }
}