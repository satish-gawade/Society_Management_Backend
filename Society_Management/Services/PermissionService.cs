using Society_Management.Models.DTOs.Role;

namespace Society_Management.Services;

public interface IPermissionService
{
    List<PermissionCategoryDto> GetAllPermissions();
    List<PermissionDto> GetPermissionsByCategory(string category);
    bool IsValidPermission(string permission);
    List<string> ValidatePermissions(List<string> permissions);
}

public class PermissionService : IPermissionService
{
    private static readonly Dictionary<string, PermissionCategoryDto> _permissions = new()
    {
        ["user_management"] = new PermissionCategoryDto
        {
            Category = "user_management",
            DisplayName = "User Management",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_users", Name = "View Users", Description = "View user profiles and information", Category = "user_management" },
                new() { Key = "create_users", Name = "Create Users", Description = "Create new user accounts", Category = "user_management" },
                new() { Key = "update_users", Name = "Update Users", Description = "Edit user profiles and information", Category = "user_management" },
                new() { Key = "delete_users", Name = "Delete Users", Description = "Delete user accounts", Category = "user_management" },
                new() { Key = "manage_user_roles", Name = "Manage User Roles", Description = "Assign and remove user roles", Category = "user_management" },
                new() { Key = "reset_user_passwords", Name = "Reset Passwords", Description = "Reset user passwords", Category = "user_management" }
            }
        },
        ["role_management"] = new PermissionCategoryDto
        {
            Category = "role_management",
            DisplayName = "Role Management",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_roles", Name = "View Roles", Description = "View roles and permissions", Category = "role_management" },
                new() { Key = "create_roles", Name = "Create Roles", Description = "Create custom roles", Category = "role_management" },
                new() { Key = "update_roles", Name = "Update Roles", Description = "Edit role permissions", Category = "role_management" },
                new() { Key = "delete_roles", Name = "Delete Roles", Description = "Delete custom roles", Category = "role_management" }
            }
        },
        ["society_management"] = new PermissionCategoryDto
        {
            Category = "society_management",
            DisplayName = "Society Management",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "view_society", Name = "View Society", Description = "View society information", Category = "society_management" },
                new() { Key = "create_society", Name = "Create Society", Description = "Create new societies", Category = "society_management" },
                new() { Key = "update_society", Name = "Update Society", Description = "Edit society details", Category = "society_management" },
                new() { Key = "delete_society", Name = "Delete Society", Description = "Delete societies", Category = "society_management" },
                new() { Key = "manage_society_settings", Name = "Manage Settings", Description = "Configure society settings", Category = "society_management" }
            }
        },
        ["maintenance"] = new PermissionCategoryDto
        {
            Category = "maintenance",
            DisplayName = "Maintenance",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_maintenance", Name = "View Maintenance", Description = "View maintenance requests and records", Category = "maintenance" },
                new() { Key = "create_maintenance", Name = "Create Maintenance", Description = "Create maintenance requests", Category = "maintenance" },
                new() { Key = "update_maintenance", Name = "Update Maintenance", Description = "Update maintenance requests and status", Category = "maintenance" },
                new() { Key = "assign_maintenance", Name = "Assign Maintenance", Description = "Assign maintenance tasks to personnel", Category = "maintenance" }
            }
        },
        ["visitor_management"] = new PermissionCategoryDto
        {
            Category = "visitor_management",
            DisplayName = "Visitor Management",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_visitors", Name = "View Visitors", Description = "View visitor logs and pre-approvals", Category = "visitor_management" },
                new() { Key = "create_visitors", Name = "Create Visitor Entries", Description = "Create visitor pre-approvals", Category = "visitor_management" },
                new() { Key = "update_visitors", Name = "Update Visitor Entries", Description = "Update visitor information", Category = "visitor_management" },
                new() { Key = "manage_visitor_access", Name = "Manage Access", Description = "Grant or deny visitor access", Category = "visitor_management" }
            }
        },
        ["financial"] = new PermissionCategoryDto
        {
            Category = "financial",
            DisplayName = "Financial Management",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_payments", Name = "View Payments", Description = "View payment records and dues", Category = "financial" },
                new() { Key = "create_payments", Name = "Create Payment Entries", Description = "Record payments and dues", Category = "financial" },
                new() { Key = "update_payments", Name = "Update Payments", Description = "Edit payment records", Category = "financial" },
                new() { Key = "manage_dues", Name = "Manage Dues", Description = "Set and manage maintenance dues", Category = "financial" }
            }
        },
        ["communication"] = new PermissionCategoryDto
        {
            Category = "communication",
            DisplayName = "Communication",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_notices", Name = "View Notices", Description = "View notices and announcements", Category = "communication" },
                new() { Key = "create_notices", Name = "Create Notices", Description = "Create notices and announcements", Category = "communication" },
                new() { Key = "update_notices", Name = "Update Notices", Description = "Edit notices and announcements", Category = "communication" },
                new() { Key = "send_notifications", Name = "Send Notifications", Description = "Send notifications to residents", Category = "communication" }
            }
        },
        ["security"] = new PermissionCategoryDto
        {
            Category = "security",
            DisplayName = "Security",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_security_logs", Name = "View Security Logs", Description = "Access security and access logs", Category = "security" },
                new() { Key = "manage_access_control", Name = "Manage Access Control", Description = "Control access permissions and restrictions", Category = "security" },
                new() { Key = "emergency_access", Name = "Emergency Access", Description = "Override access controls in emergencies", Category = "security" }
            }
        },
        ["reporting"] = new PermissionCategoryDto
        {
            Category = "reporting",
            DisplayName = "Reporting",
            Permissions = new List<PermissionDto>
            {
                new() { Key = "read_reports", Name = "View Reports", Description = "Access system reports and analytics", Category = "reporting" },
                new() { Key = "create_reports", Name = "Create Reports", Description = "Generate custom reports", Category = "reporting" },
                new() { Key = "export_data", Name = "Export Data", Description = "Export data and reports", Category = "reporting" }
            }
        }
    };

    public List<PermissionCategoryDto> GetAllPermissions()
    {
        return _permissions.Values.ToList();
    }

    public List<PermissionDto> GetPermissionsByCategory(string category)
    {
        if (_permissions.TryGetValue(category.ToLower(), out var categoryDto))
        {
            return categoryDto.Permissions;
        }
        return new List<PermissionDto>();
    }

    public bool IsValidPermission(string permission)
    {
        return _permissions.Values
            .SelectMany(c => c.Permissions)
            .Any(p => p.Key.Equals(permission, StringComparison.OrdinalIgnoreCase));
    }

    public List<string> ValidatePermissions(List<string> permissions)
    {
        var validPermissions = _permissions.Values
            .SelectMany(c => c.Permissions)
            .Select(p => p.Key.ToLower())
            .ToHashSet();

        return permissions
            .Where(p => !validPermissions.Contains(p.ToLower()))
            .ToList();
    }
}