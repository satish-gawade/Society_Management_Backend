using Microsoft.AspNetCore.Authorization;

namespace Society_Management.Authorization.Attributes;

/// <summary>
/// Authorizes users with SuperAdmin role
/// </summary>
public class SuperAdminOnlyAttribute : AuthorizeAttribute
{
    public SuperAdminOnlyAttribute()
    {
        Policy = "SuperAdminOnly";
    }
}

/// <summary>
/// Authorizes users with SuperAdmin or SocietyAdmin role within their society
/// </summary>
public class SocietyAdminAttribute : AuthorizeAttribute
{
    public SocietyAdminAttribute()
    {
        Policy = "SocietyAdmin";
    }
}

/// <summary>
/// Authorizes users with Admin roles (SuperAdmin or SocietyAdmin)
/// </summary>
public class AdminRolesAttribute : AuthorizeAttribute
{
    public AdminRolesAttribute()
    {
        Policy = "AdminRoles";
    }
}

/// <summary>
/// Authorizes users within society scope
/// </summary>
public class SocietyScopeAttribute : AuthorizeAttribute
{
    public SocietyScopeAttribute()
    {
        Policy = "SocietyScope";
    }
}

/// <summary>
/// Authorizes Resident users within their society
/// </summary>
public class ResidentAttribute : AuthorizeAttribute
{
    public ResidentAttribute()
    {
        Policy = "Resident";
    }
}

/// <summary>
/// Authorizes Security personnel and admins
/// </summary>
public class SecurityPersonnelAttribute : AuthorizeAttribute
{
    public SecurityPersonnelAttribute()
    {
        Policy = "SecurityPersonnel";
    }
}

/// <summary>
/// Authorizes operations that require resource ownership or admin access
/// </summary>
public class ResourceOwnerOrAdminAttribute : AuthorizeAttribute
{
    public ResourceOwnerOrAdminAttribute()
    {
        Policy = "ResourceOwnerOrAdmin";
    }
}

/// <summary>
/// Authorizes cross-society operations (SuperAdmin only)
/// </summary>
public class CrossSocietyAttribute : AuthorizeAttribute
{
    public CrossSocietyAttribute()
    {
        Policy = "CrossSociety";
    }
}

/// <summary>
/// Authorizes all authenticated users within society scope
/// </summary>
public class SocietyUserAttribute : AuthorizeAttribute
{
    public SocietyUserAttribute()
    {
        Policy = "SocietyUser";
    }
}

/// <summary>
/// Flexible role-based authorization attribute
/// </summary>
public class RequireRolesAttribute : AuthorizeAttribute
{
    public RequireRolesAttribute(params string[] roles)
    {
        Roles = string.Join(",", roles);
    }
}

/// <summary>
/// Composite authorization for admin or resource owner with society scope
/// </summary>
public class AdminOrOwnerScopedAttribute : AuthorizeAttribute
{
    public AdminOrOwnerScopedAttribute()
    {
        Policy = "AdminOrOwnerScoped";
    }
}

/// <summary>
/// Permission-based authorization attribute
/// </summary>
public class RequirePermissionAttribute : AuthorizeAttribute
{
    public RequirePermissionAttribute(string permission)
    {
        Policy = $"RequirePermission:{permission}";
    }
}

/// <summary>
/// Society access control attribute with role specifications
/// </summary>
public class RequireSocietyAccessAttribute : AuthorizeAttribute
{
    public RequireSocietyAccessAttribute(params string[] roles)
    {
        Policy = $"RequireSocietyAccess:{string.Join(",", roles)}";
    }
}