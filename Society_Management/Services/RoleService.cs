using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Role;
using Society_Management.Models.Entities;
using Society_Management.Authorization.Services;

namespace Society_Management.Services;

public interface IRoleService
{
    Task<RoleListDto> GetRolesAsync(RoleSearchDto searchDto, Guid? societyScope = null);
    Task<RoleDto?> GetRoleByIdAsync(int roleId, Guid? societyScope = null);
    Task<RoleOperationResponseDto> CreateRoleAsync(CreateRoleDto dto);
    Task<RoleOperationResponseDto> UpdateRoleAsync(int roleId, UpdateRoleDto dto, Guid? societyScope = null);
    Task<RoleOperationResponseDto> DeleteRoleAsync(int roleId, Guid? societyScope = null);
    Task<RoleOperationResponseDto> AssignRoleToUserAsync(AssignRoleDto dto);
    Task<RoleOperationResponseDto> RemoveRoleFromUserAsync(RemoveRoleDto dto);
    Task<List<RoleDto>> GetUserRolesAsync(Guid userId);
    Task<List<RoleDto>> GetSystemRolesAsync();
    Task<List<RoleDto>> GetSocietyRolesAsync(Guid societyId);
    Task<bool> IsRoleNameUniqueAsync(string name, Guid? societyId, int? excludeRoleId = null);
    Task<bool> HasPermissionAsync(Guid userId, string permission);
    Task SeedDefaultRolesAsync();

    // New methods for bulk role assignment
    Task<RoleAssignmentResponseDto> AssignRolesToUserAsync(Guid userId, List<int> roleIds, Guid? adminSocietyId, Guid adminUserId);
    Task<UserRolesResponseDto> GetUserRolesAsync(Guid userId, Guid? societyScope);
    Task<RoleAssignmentResponseDto> RemoveRolesFromUserAsync(Guid userId, List<int> roleIds, Guid? adminSocietyId, Guid adminUserId);
}

public class RoleService : IRoleService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IPermissionService _permissionService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<RoleService> _logger;

    public RoleService(
        SocietyManagementDbContext context,
        IPermissionService permissionService,
        ISocietyAuthorizationService authService,
        ILogger<RoleService> logger)
    {
        _context = context;
        _permissionService = permissionService;
        _authService = authService;
        _logger = logger;
    }

    public async Task<RoleListDto> GetRolesAsync(RoleSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Roles
                .Include(r => r.Society)
                .AsQueryable();

            // Apply society scope filter
            if (societyScope.HasValue)
            {
                // Society admins see system roles + their society's custom roles
                query = query.Where(r => r.SocietyId == null || r.SocietyId == societyScope.Value);
            }

            // Apply search filters
            if (!string.IsNullOrEmpty(searchDto.Name))
            {
                query = query.Where(r => r.Name.Contains(searchDto.Name));
            }

            if (searchDto.SocietyId.HasValue)
            {
                query = query.Where(r => r.SocietyId == searchDto.SocietyId);
            }

            if (searchDto.IsSystemRole.HasValue)
            {
                query = query.Where(r => r.IsSystemRole == searchDto.IsSystemRole.Value);
            }

            if (!string.IsNullOrEmpty(searchDto.Permission))
            {
                query = query.Where(r => r.Permissions != null && r.Permissions.Contains(searchDto.Permission));
            }

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "name" => searchDto.SortDirection.ToLower() == "desc" 
                    ? query.OrderByDescending(r => r.Name) 
                    : query.OrderBy(r => r.Name),
                "createdat" => searchDto.SortDirection.ToLower() == "desc" 
                    ? query.OrderByDescending(r => r.CreatedAt) 
                    : query.OrderBy(r => r.CreatedAt),
                _ => query.OrderBy(r => r.Name)
            };

            // Get total count
            var totalCount = await query.CountAsync();

            // Apply pagination
            var roles = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            // Get user counts for each role
            var roleIds = roles.Select(r => r.RoleId).ToList();
            var userCounts = await _context.UserRoles
                .Where(ur => roleIds.Contains(ur.RoleId))
                .GroupBy(ur => ur.RoleId)
                .Select(g => new { RoleId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RoleId, x => x.Count);

            var roleDtos = roles.Select(r => MapToRoleDto(r, userCounts.GetValueOrDefault(r.RoleId, 0))).ToList();

            return new RoleListDto
            {
                Roles = roleDtos,
                TotalCount = totalCount,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles");
            return new RoleListDto();
        }
    }

    public async Task<RoleDto?> GetRoleByIdAsync(int roleId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Roles
                .Include(r => r.Society)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == null || r.SocietyId == societyScope.Value);
            }

            var role = await query.FirstOrDefaultAsync(r => r.RoleId == roleId);

            if (role == null) return null;

            // Get user count
            var userCount = await _context.UserRoles.CountAsync(ur => ur.RoleId == roleId);

            return MapToRoleDto(role, userCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving role {RoleId}", roleId);
            return null;
        }
    }

    public async Task<RoleOperationResponseDto> CreateRoleAsync(CreateRoleDto dto)
    {
        try
        {
            var errors = new List<string>();

            // Validate role name uniqueness
            if (!await IsRoleNameUniqueAsync(dto.Name, dto.SocietyId))
            {
                var scope = dto.SocietyId.HasValue ? "society" : "system";
                errors.Add($"Role name '{dto.Name}' already exists in {scope} scope");
            }

            // Validate permissions
            var invalidPermissions = _permissionService.ValidatePermissions(dto.Permissions);
            if (invalidPermissions.Any())
            {
                errors.Add($"Invalid permissions: {string.Join(", ", invalidPermissions)}");
            }

            if (errors.Any())
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Validation failed",
                    Errors = errors
                };
            }

            var role = new Role
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                SocietyId = dto.SocietyId,
                IsSystemRole = false, // Custom roles are never system roles
                Permissions = string.Join(",", dto.Permissions.Distinct()),
                CreatedAt = DateTime.UtcNow
            };

            _context.Roles.Add(role);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Role created: {RoleId} - {RoleName} for society {SocietyId}", 
                role.RoleId, role.Name, role.SocietyId);

            var roleDto = MapToRoleDto(role, 0);

            return new RoleOperationResponseDto
            {
                Success = true,
                Message = "Role created successfully",
                Role = roleDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating role");
            return new RoleOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while creating the role"
            };
        }
    }

    public async Task<RoleOperationResponseDto> UpdateRoleAsync(int roleId, UpdateRoleDto dto, Guid? societyScope = null)
    {
        try
        {
            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleId == roleId);

            if (role == null)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Role not found"
                };
            }

            // Check society scope
            if (societyScope.HasValue && role.SocietyId != null && role.SocietyId != societyScope.Value)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Access denied to this role"
                };
            }

            // Cannot modify system roles
            if (role.IsSystemRole)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "System roles cannot be modified"
                };
            }

            var errors = new List<string>();

            // Validate role name uniqueness
            if (!await IsRoleNameUniqueAsync(dto.Name, role.SocietyId, roleId))
            {
                var scope = role.SocietyId.HasValue ? "society" : "system";
                errors.Add($"Role name '{dto.Name}' already exists in {scope} scope");
            }

            // Validate permissions
            var invalidPermissions = _permissionService.ValidatePermissions(dto.Permissions);
            if (invalidPermissions.Any())
            {
                errors.Add($"Invalid permissions: {string.Join(", ", invalidPermissions)}");
            }

            if (errors.Any())
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Validation failed",
                    Errors = errors
                };
            }

            role.Name = dto.Name.Trim();
            role.Description = dto.Description?.Trim();
            role.Permissions = string.Join(",", dto.Permissions.Distinct());
            role.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Role updated: {RoleId} - {RoleName}", role.RoleId, role.Name);

            // Get user count
            var userCount = await _context.UserRoles.CountAsync(ur => ur.RoleId == roleId);
            var roleDto = MapToRoleDto(role, userCount);

            return new RoleOperationResponseDto
            {
                Success = true,
                Message = "Role updated successfully",
                Role = roleDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating role {RoleId}", roleId);
            return new RoleOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while updating the role"
            };
        }
    }

    public async Task<RoleOperationResponseDto> DeleteRoleAsync(int roleId, Guid? societyScope = null)
    {
        try
        {
            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleId == roleId);

            if (role == null)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Role not found"
                };
            }

            // Check society scope
            if (societyScope.HasValue && role.SocietyId != null && role.SocietyId != societyScope.Value)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Access denied to this role"
                };
            }

            // Cannot delete system roles
            if (role.IsSystemRole)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "System roles cannot be deleted"
                };
            }

            // Check if role is assigned to users
            var userCount = await _context.UserRoles.CountAsync(ur => ur.RoleId == roleId);
            if (userCount > 0)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = $"Cannot delete role. It is assigned to {userCount} user(s)"
                };
            }

            _context.Roles.Remove(role);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Role deleted: {RoleId} - {RoleName}", role.RoleId, role.Name);

            return new RoleOperationResponseDto
            {
                Success = true,
                Message = "Role deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting role {RoleId}", roleId);
            return new RoleOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while deleting the role"
            };
        }
    }

    public async Task<RoleOperationResponseDto> AssignRoleToUserAsync(AssignRoleDto dto)
    {
        try
        {
            // Check if user exists
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == dto.UserId);
            if (user == null)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Check if role exists
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleId == dto.RoleId);
            if (role == null)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "Role not found"
                };
            }

            // For society-specific roles, ensure proper scope
            if (role.SocietyId.HasValue)
            {
                if (dto.SocietyId != role.SocietyId)
                {
                    return new RoleOperationResponseDto
                    {
                        Success = false,
                        Message = "Society scope mismatch for role assignment"
                    };
                }

                if (user.SocietyId != role.SocietyId)
                {
                    return new RoleOperationResponseDto
                    {
                        Success = false,
                        Message = "Cannot assign society-specific role to user from different society"
                    };
                }
            }

            // Check if already assigned
            var existingAssignment = await _context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == dto.UserId && ur.RoleId == dto.RoleId);

            if (existingAssignment != null)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "User already has this role assigned"
                };
            }

            var userRole = new UserRole
            {
                UserRoleId = Guid.NewGuid(),
                UserId = dto.UserId,
                RoleId = dto.RoleId,
                SocietyId = dto.SocietyId ?? user.SocietyId
            };

            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Role {RoleId} assigned to user {UserId}", dto.RoleId, dto.UserId);

            return new RoleOperationResponseDto
            {
                Success = true,
                Message = $"Role '{role.Name}' assigned successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning role {RoleId} to user {UserId}", dto.RoleId, dto.UserId);
            return new RoleOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while assigning the role"
            };
        }
    }

    public async Task<RoleOperationResponseDto> RemoveRoleFromUserAsync(RemoveRoleDto dto)
    {
        try
        {
            var userRole = await _context.UserRoles
                .Include(ur => ur.Role)
                .FirstOrDefaultAsync(ur => ur.UserId == dto.UserId && ur.RoleId == dto.RoleId);

            if (userRole == null)
            {
                return new RoleOperationResponseDto
                {
                    Success = false,
                    Message = "User does not have this role assigned"
                };
            }

            _context.UserRoles.Remove(userRole);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Role {RoleId} removed from user {UserId}", dto.RoleId, dto.UserId);

            return new RoleOperationResponseDto
            {
                Success = true,
                Message = $"Role '{userRole.Role.Name}' removed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing role {RoleId} from user {UserId}", dto.RoleId, dto.UserId);
            return new RoleOperationResponseDto
            {
                Success = false,
                Message = "An error occurred while removing the role"
            };
        }
    }

    public async Task<List<RoleDto>> GetUserRolesAsync(Guid userId)
    {
        try
        {
            var userRoles = await _context.UserRoles
                .Include(ur => ur.Role)
                .ThenInclude(r => r.Society)
                .Where(ur => ur.UserId == userId)
                .Select(ur => ur.Role)
                .ToListAsync();

            return userRoles.Select(r => MapToRoleDto(r, 0)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles for user {UserId}", userId);
            return new List<RoleDto>();
        }
    }

    public async Task<List<RoleDto>> GetSystemRolesAsync()
    {
        try
        {
            var roles = await _context.Roles
                .Where(r => r.SocietyId == null)
                .ToListAsync();

            return roles.Select(r => MapToRoleDto(r, 0)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving system roles");
            return new List<RoleDto>();
        }
    }

    public async Task<List<RoleDto>> GetSocietyRolesAsync(Guid societyId)
    {
        try
        {
            var roles = await _context.Roles
                .Include(r => r.Society)
                .Where(r => r.SocietyId == societyId)
                .ToListAsync();

            return roles.Select(r => MapToRoleDto(r, 0)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles for society {SocietyId}", societyId);
            return new List<RoleDto>();
        }
    }

    public async Task<bool> IsRoleNameUniqueAsync(string name, Guid? societyId, int? excludeRoleId = null)
    {
        try
        {
            var query = _context.Roles.Where(r => r.Name == name && r.SocietyId == societyId);

            if (excludeRoleId.HasValue)
            {
                query = query.Where(r => r.RoleId != excludeRoleId.Value);
            }

            return !await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking role name uniqueness");
            return false;
        }
    }

    public async Task<bool> HasPermissionAsync(Guid userId, string permission)
    {
        try
        {
            var userRoles = await _context.UserRoles
                .Include(ur => ur.Role)
                .Where(ur => ur.UserId == userId)
                .ToListAsync();

            return userRoles.Any(ur => 
                !string.IsNullOrEmpty(ur.Role.Permissions) && 
                ur.Role.Permissions.Split(',').Contains(permission, StringComparer.OrdinalIgnoreCase));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking permission {Permission} for user {UserId}", permission, userId);
            return false;
        }
    }

    public async Task SeedDefaultRolesAsync()
    {
        try
        {
            var defaultRoles = new[]
            {
                new Role
                {
                    Name = "SuperAdmin",
                    Description = "Super administrator with full system access",
                    IsSystemRole = true,
                    SocietyId = null,
                    Permissions = string.Join(",", _permissionService.GetAllPermissions().SelectMany(c => c.Permissions).Select(p => p.Key)),
                    CreatedAt = DateTime.UtcNow
                },
                new Role
                {
                    Name = "SocietyAdmin",
                    Description = "Society administrator with full access within their society",
                    IsSystemRole = true,
                    SocietyId = null,
                    Permissions = string.Join(",", new[]
                    {
                        "read_users", "create_users", "update_users", "manage_user_roles", "reset_user_passwords",
                        "read_roles", "create_roles", "update_roles", "delete_roles",
                        "read_society", "update_society", "manage_society_settings",
                        "read_maintenance", "create_maintenance", "update_maintenance", "assign_maintenance",
                        "read_visitors", "create_visitors", "update_visitors", "manage_visitor_access",
                        "read_payments", "create_payments", "update_payments", "manage_dues",
                        "read_notices", "create_notices", "update_notices", "send_notifications",
                        "read_reports", "create_reports", "export_data"
                    }),
                    CreatedAt = DateTime.UtcNow
                },
                new Role
                {
                    Name = "Resident",
                    Description = "Standard resident with basic access",
                    IsSystemRole = true,
                    SocietyId = null,
                    Permissions = string.Join(",", new[]
                    {
                        "read_users", "create_maintenance", "read_maintenance",
                        "create_visitors", "read_visitors", "read_payments", "read_notices"
                    }),
                    CreatedAt = DateTime.UtcNow
                },
                new Role
                {
                    Name = "Security",
                    Description = "Security personnel with visitor and access management",
                    IsSystemRole = true,
                    SocietyId = null,
                    Permissions = string.Join(",", new[]
                    {
                        "read_users", "read_visitors", "update_visitors", "manage_visitor_access",
                        "read_security_logs", "manage_access_control"
                    }),
                    CreatedAt = DateTime.UtcNow
                }
            };

            foreach (var defaultRole in defaultRoles)
            {
                var existingRole = await _context.Roles
                    .FirstOrDefaultAsync(r => r.Name == defaultRole.Name && r.SocietyId == null);

                if (existingRole == null)
                {
                    _context.Roles.Add(defaultRole);
                    _logger.LogInformation("Added default role: {RoleName}", defaultRole.Name);
                }
                else if (!existingRole.IsSystemRole)
                {
                    // Update existing role to mark as system role and update permissions
                    existingRole.IsSystemRole = true;
                    existingRole.Description = defaultRole.Description;
                    existingRole.Permissions = defaultRole.Permissions;
                    existingRole.UpdatedAt = DateTime.UtcNow;
                    _logger.LogInformation("Updated role to system role: {RoleName}", defaultRole.Name);
                }
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Default roles seeding completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding default roles");
        }
    }

    private static RoleDto MapToRoleDto(Role role, int userCount)
    {
        return new RoleDto
        {
            RoleId = role.RoleId,
            Name = role.Name,
            Description = role.Description,
            IsSystemRole = role.IsSystemRole,
            SocietyId = role.SocietyId,
            SocietyName = role.Society?.Name,
            Permissions = string.IsNullOrEmpty(role.Permissions) 
                ? new List<string>() 
                : role.Permissions.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
            CreatedAt = role.CreatedAt,
            UpdatedAt = role.UpdatedAt,
            UserCount = userCount
        };
    }

    public async Task<RoleAssignmentResponseDto> AssignRolesToUserAsync(Guid userId, List<int> roleIds, Guid? adminSocietyId, Guid adminUserId)
    {
        try
        {
            var response = new RoleAssignmentResponseDto { Success = true };

            // Verify user exists
            var user = await _context.Users
                .Include(u => u.Society)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return new RoleAssignmentResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Validate society scope if admin is not SuperAdmin
            if (adminSocietyId.HasValue && user.SocietyId != adminSocietyId)
            {
                return new RoleAssignmentResponseDto
                {
                    Success = false,
                    Message = "You can only assign roles to users within your society"
                };
            }

            // Get roles to assign and validate permissions
            var rolesToAssign = await _context.Roles
                .Include(r => r.Society)
                .Where(r => roleIds.Contains(r.RoleId))
                .ToListAsync();

            // Check if all requested roles exist
            var foundRoleIds = rolesToAssign.Select(r => r.RoleId).ToList();
            var missingRoleIds = roleIds.Except(foundRoleIds).ToList();

            if (missingRoleIds.Any())
            {
                response.Errors.Add($"Roles not found: {string.Join(", ", missingRoleIds)}");
            }

            // Validate admin can assign these roles (society scope)
            foreach (var role in rolesToAssign)
            {
                if (role.SocietyId.HasValue && adminSocietyId.HasValue && role.SocietyId != adminSocietyId)
                {
                    response.Errors.Add($"You cannot assign role '{role.Name}' - it belongs to a different society");
                    continue;
                }

                // Check if user already has this role
                var existingAssignment = await _context.UserRoles
                    .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == role.RoleId);

                if (existingAssignment != null)
                {
                    response.AssignedRoles.Add(new RoleAssignmentResult
                    {
                        RoleId = role.RoleId,
                        RoleName = role.Name,
                        Success = false,
                        ErrorMessage = "User already has this role"
                    });
                    continue;
                }

                // Create new assignment
                var userRole = new UserRole
                {
                    UserRoleId = Guid.NewGuid(),
                    UserId = userId,
                    RoleId = role.RoleId,
                    SocietyId = user.SocietyId
                };

                _context.UserRoles.Add(userRole);

                response.AssignedRoles.Add(new RoleAssignmentResult
                {
                    RoleId = role.RoleId,
                    RoleName = role.Name,
                    Success = true
                });

                _logger.LogInformation("Role {RoleName} assigned to user {UserId} by admin {AdminId}", 
                    role.Name, userId, adminUserId);
            }

            if (response.AssignedRoles.Any(r => r.Success))
            {
                await _context.SaveChangesAsync();
            }

            var successCount = response.AssignedRoles.Count(r => r.Success);
            var totalCount = roleIds.Count;

            if (successCount == totalCount && !response.Errors.Any())
            {
                response.Message = $"All {successCount} roles assigned successfully";
            }
            else if (successCount > 0)
            {
                response.Message = $"{successCount} of {totalCount} roles assigned successfully";
                response.Success = false;
            }
            else
            {
                response.Success = false;
                response.Message = "No roles were assigned";
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning roles to user {UserId}", userId);
            return new RoleAssignmentResponseDto
            {
                Success = false,
                Message = "An error occurred while assigning roles"
            };
        }
    }

    public async Task<UserRolesResponseDto> GetUserRolesAsync(Guid userId, Guid? societyScope)
    {
        try
        {
            // Get user with basic info
            var user = await _context.Users
                .Include(u => u.Society)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return new UserRolesResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Validate society scope
            if (societyScope.HasValue && user.SocietyId != societyScope)
            {
                return new UserRolesResponseDto
                {
                    Success = false,
                    Message = "You don't have permission to view this user's roles"
                };
            }

            // Get user roles with detailed information
            var userRoles = await _context.UserRoles
                .Include(ur => ur.Role)
                .ThenInclude(r => r.Society)
                .Where(ur => ur.UserId == userId)
                .ToListAsync();

            var roleInfos = userRoles.Select(ur => new UserRoleInfo
            {
                RoleId = ur.Role.RoleId,
                RoleName = ur.Role.Name,
                Description = ur.Role.Description,
                IsSystemRole = ur.Role.IsSystemRole,
                RoleSocietyId = ur.Role.SocietyId,
                RoleSocietyName = ur.Role.Society?.Name,
                Permissions = string.IsNullOrEmpty(ur.Role.Permissions)
                    ? new List<string>()
                    : ur.Role.Permissions.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                AssignedAt = DateTime.MinValue, // Default value since we don't track this
                AssignedBy = null,
                AssignedByName = null
            }).ToList();

            return new UserRolesResponseDto
            {
                Success = true,
                Message = $"Retrieved {roleInfos.Count} roles for user",
                UserId = user.UserId,
                UserName = user.Mobile ?? user.Email ?? "Unknown",
                FullName = user.FullName,
                SocietyId = user.SocietyId,
                SocietyName = user.Society?.Name,
                Roles = roleInfos
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles for user {UserId}", userId);
            return new UserRolesResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving user roles"
            };
        }
    }

    public async Task<RoleAssignmentResponseDto> RemoveRolesFromUserAsync(Guid userId, List<int> roleIds, Guid? adminSocietyId, Guid adminUserId)
    {
        try
        {
            var response = new RoleAssignmentResponseDto { Success = true };

            // Verify user exists
            var user = await _context.Users
                .Include(u => u.Society)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return new RoleAssignmentResponseDto
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Validate society scope if admin is not SuperAdmin
            if (adminSocietyId.HasValue && user.SocietyId != adminSocietyId)
            {
                return new RoleAssignmentResponseDto
                {
                    Success = false,
                    Message = "You can only remove roles from users within your society"
                };
            }

            // Get existing role assignments
            var userRoles = await _context.UserRoles
                .Include(ur => ur.Role)
                .Where(ur => ur.UserId == userId && roleIds.Contains(ur.RoleId))
                .ToListAsync();

            // Check if all requested roles are assigned to user
            var assignedRoleIds = userRoles.Select(ur => ur.RoleId).ToList();
            var nonAssignedRoleIds = roleIds.Except(assignedRoleIds).ToList();

            if (nonAssignedRoleIds.Any())
            {
                response.Errors.Add($"Roles not assigned to user: {string.Join(", ", nonAssignedRoleIds)}");
            }

            // Remove role assignments
            foreach (var userRole in userRoles)
            {
                // Validate admin can remove this role (society scope)
                if (userRole.Role.SocietyId.HasValue && adminSocietyId.HasValue && userRole.Role.SocietyId != adminSocietyId)
                {
                    response.AssignedRoles.Add(new RoleAssignmentResult
                    {
                        RoleId = userRole.RoleId,
                        RoleName = userRole.Role.Name,
                        Success = false,
                        ErrorMessage = "You cannot remove this role - it belongs to a different society"
                    });
                    continue;
                }

                _context.UserRoles.Remove(userRole);

                response.AssignedRoles.Add(new RoleAssignmentResult
                {
                    RoleId = userRole.RoleId,
                    RoleName = userRole.Role.Name,
                    Success = true
                });

                _logger.LogInformation("Role {RoleName} removed from user {UserId} by admin {AdminId}", 
                    userRole.Role.Name, userId, adminUserId);
            }

            if (response.AssignedRoles.Any(r => r.Success))
            {
                await _context.SaveChangesAsync();
            }

            var successCount = response.AssignedRoles.Count(r => r.Success);
            var totalCount = roleIds.Count;

            if (successCount == totalCount && !response.Errors.Any())
            {
                response.Message = $"All {successCount} roles removed successfully";
            }
            else if (successCount > 0)
            {
                response.Message = $"{successCount} of {totalCount} roles removed successfully";
                response.Success = false;
            }
            else
            {
                response.Success = false;
                response.Message = "No roles were removed";
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing roles from user {UserId}", userId);
            return new RoleAssignmentResponseDto
            {
                Success = false,
                Message = "An error occurred while removing roles"
            };
        }
    }
}