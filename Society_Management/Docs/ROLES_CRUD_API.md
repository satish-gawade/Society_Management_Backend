# Roles CRUD (Admin) API Documentation

## Overview
The Roles CRUD system provides comprehensive role management functionality for the Society Management system. It supports both system-wide roles and society-specific custom roles with configurable permissions.

## Features
- **System Roles**: SuperAdmin, SocietyAdmin, Resident, Security (auto-seeded)
- **Custom Roles**: Society administrators can create custom roles with specific permissions
- **Permission-Based Access**: Granular permissions across 9 categories
- **RBAC Authorization**: Proper authorization for all operations
- **Society Scoping**: Society admins can only manage roles within their society
- **Audit Trail**: Complete logging of all role operations

## Default System Roles

### SuperAdmin
- **Description**: Super administrator with full system access
- **Scope**: System-wide
- **Permissions**: All available permissions
- **Cannot be**: Modified or deleted

### SocietyAdmin  
- **Description**: Society administrator with full access within their society
- **Scope**: System-wide (but society-scoped access)
- **Permissions**: Comprehensive permissions for society management
- **Cannot be**: Modified or deleted

### Resident
- **Description**: Standard resident with basic access
- **Scope**: System-wide
- **Permissions**: Read access and basic self-service operations
- **Cannot be**: Modified or deleted

### Security
- **Description**: Security personnel with visitor and access management
- **Scope**: System-wide  
- **Permissions**: Visitor management and security-related operations
- **Cannot be**: Modified or deleted

## Permission Categories

### User Management
- `read_users` - View user profiles and information
- `create_users` - Create new user accounts
- `update_users` - Edit user profiles and information
- `delete_users` - Delete user accounts
- `manage_user_roles` - Assign and remove user roles
- `reset_user_passwords` - Reset user passwords

### Role Management
- `read_roles` - View roles and permissions
- `create_roles` - Create custom roles
- `update_roles` - Edit role permissions
- `delete_roles` - Delete custom roles

### Society Management
- `read_society` - View society information
- `update_society` - Edit society details
- `manage_society_settings` - Configure society settings

### Maintenance
- `read_maintenance` - View maintenance requests and records
- `create_maintenance` - Create maintenance requests
- `update_maintenance` - Update maintenance requests and status
- `assign_maintenance` - Assign maintenance tasks to personnel

### Visitor Management
- `read_visitors` - View visitor logs and pre-approvals
- `create_visitors` - Create visitor pre-approvals
- `update_visitors` - Update visitor information
- `manage_visitor_access` - Grant or deny visitor access

### Financial Management
- `read_payments` - View payment records and dues
- `create_payments` - Record payments and dues
- `update_payments` - Edit payment records
- `manage_dues` - Set and manage maintenance dues

### Communication
- `read_notices` - View notices and announcements
- `create_notices` - Create notices and announcements
- `update_notices` - Edit notices and announcements
- `send_notifications` - Send notifications to residents

### Security
- `read_security_logs` - Access security and access logs
- `manage_access_control` - Control access permissions and restrictions
- `emergency_access` - Override access controls in emergencies

### Reporting
- `read_reports` - Access system reports and analytics
- `create_reports` - Generate custom reports
- `export_data` - Export data and reports

## API Endpoints

### 1. Get All Permissions
Retrieve all available permissions grouped by category.

**Endpoint**: `GET /api/roles/permissions`

**Authorization**: `[AdminRoles]` - SuperAdmin or SocietyAdmin

**Response**:
```json
[
  {
    "category": "user_management",
    "displayName": "User Management", 
    "permissions": [
      {
        "key": "read_users",
        "name": "View Users",
        "description": "View user profiles and information",
        "category": "user_management"
      }
    ]
  }
]
```

### 2. Get Permissions by Category
Retrieve permissions for a specific category.

**Endpoint**: `GET /api/roles/permissions/{category}`

**Authorization**: `[AdminRoles]`

**Parameters**:
- `category` (path, required): Permission category

**Response**:
```json
[
  {
    "key": "read_users",
    "name": "View Users", 
    "description": "View user profiles and information",
    "category": "user_management"
  }
]
```

### 3. Search Roles
Search and filter roles with pagination.

**Endpoint**: `GET /api/roles`

**Authorization**: `[AdminRoles]` - SuperAdmin sees all roles, SocietyAdmin sees system + their society roles

**Query Parameters**:
- `name` (optional): Filter by role name
- `societyId` (optional): Filter by society ID
- `isSystemRole` (optional): Filter by system role status
- `permission` (optional): Filter by permission
- `page` (optional, default: 1): Page number
- `pageSize` (optional, default: 20): Items per page
- `sortBy` (optional, default: "name"): Sort field (name, createdAt)
- `sortDirection` (optional, default: "asc"): Sort direction (asc, desc)

**Response**:
```json
{
  "roles": [
    {
      "roleId": 1,
      "name": "SuperAdmin",
      "description": "Super administrator with full system access",
      "isSystemRole": true,
      "societyId": null,
      "societyName": null,
      "permissions": ["read_users", "create_users", "..."],
      "createdAt": "2024-01-01T00:00:00Z",
      "updatedAt": null,
      "userCount": 2
    }
  ],
  "totalCount": 50,
  "page": 1,
  "pageSize": 20,
  "totalPages": 3
}
```

### 4. Get Role by ID
Retrieve a specific role by its ID.

**Endpoint**: `GET /api/roles/{id}`

**Authorization**: `[AdminRoles]` - Society scope enforced

**Parameters**:
- `id` (path, required): Role ID

**Response**:
```json
{
  "roleId": 1,
  "name": "SuperAdmin",
  "description": "Super administrator with full system access",
  "isSystemRole": true,
  "societyId": null,
  "societyName": null,
  "permissions": ["read_users", "create_users", "..."],
  "createdAt": "2024-01-01T00:00:00Z",
  "updatedAt": null,
  "userCount": 2
}
```

### 5. Create Role
Create a new custom role.

**Endpoint**: `POST /api/roles`

**Authorization**: `[AdminRoles]` - SuperAdmin can create system roles, SocietyAdmin can create society roles

**Request Body**:
```json
{
  "name": "Custom Manager",
  "description": "Custom role for managers with specific permissions",
  "societyId": "123e4567-e89b-12d3-a456-426614174000",
  "permissions": ["read_users", "update_users", "read_maintenance"]
}
```

**Response**:
```json
{
  "success": true,
  "message": "Role created successfully",
  "role": {
    "roleId": 5,
    "name": "Custom Manager",
    "description": "Custom role for managers with specific permissions",
    "isSystemRole": false,
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "societyName": "Green Valley Society",
    "permissions": ["read_users", "update_users", "read_maintenance"],
    "createdAt": "2024-03-15T10:00:00Z",
    "updatedAt": null,
    "userCount": 0
  },
  "errors": []
}
```

### 6. Update Role
Update an existing custom role.

**Endpoint**: `PUT /api/roles/{id}`

**Authorization**: `[AdminRoles]` - Cannot modify system roles, society scope enforced

**Parameters**:
- `id` (path, required): Role ID

**Request Body**:
```json
{
  "name": "Updated Manager",
  "description": "Updated role description",
  "permissions": ["read_users", "update_users", "create_maintenance"]
}
```

**Response**:
```json
{
  "success": true,
  "message": "Role updated successfully", 
  "role": {
    "roleId": 5,
    "name": "Updated Manager",
    "description": "Updated role description",
    "isSystemRole": false,
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "permissions": ["read_users", "update_users", "create_maintenance"],
    "updatedAt": "2024-03-15T11:00:00Z",
    "userCount": 3
  },
  "errors": []
}
```

### 7. Delete Role
Delete a custom role.

**Endpoint**: `DELETE /api/roles/{id}`

**Authorization**: `[AdminRoles]` - Cannot delete system roles or roles with users

**Parameters**:
- `id` (path, required): Role ID

**Response**:
```json
{
  "success": true,
  "message": "Role deleted successfully",
  "role": null,
  "errors": []
}
```

### 8. Assign Role to User
Assign a role to a user.

**Endpoint**: `POST /api/roles/assign`

**Authorization**: `[AdminRoles]` - Society scope enforced

**Request Body**:
```json
{
  "userId": "123e4567-e89b-12d3-a456-426614174000",
  "roleId": 5,
  "societyId": "123e4567-e89b-12d3-a456-426614174000"
}
```

**Response**:
```json
{
  "success": true,
  "message": "Role 'Custom Manager' assigned successfully",
  "role": null,
  "errors": []
}
```

### 9. Remove Role from User
Remove a role from a user.

**Endpoint**: `POST /api/roles/remove`

**Authorization**: `[AdminRoles]`

**Request Body**:
```json
{
  "userId": "123e4567-e89b-12d3-a456-426614174000",
  "roleId": 5
}
```

**Response**:
```json
{
  "success": true,
  "message": "Role 'Custom Manager' removed successfully",
  "role": null,
  "errors": []
}
```

### 10. Get User Roles
Retrieve all roles assigned to a specific user.

**Endpoint**: `GET /api/roles/user/{userId}`

**Authorization**: `[AdminRoles]`

**Parameters**:
- `userId` (path, required): User ID

**Response**:
```json
[
  {
    "roleId": 3,
    "name": "Resident",
    "description": "Standard resident with basic access",
    "isSystemRole": true,
    "societyId": null,
    "permissions": ["read_users", "create_maintenance", "read_maintenance"]
  }
]
```

### 11. Get System Roles
Retrieve all system-wide roles.

**Endpoint**: `GET /api/roles/system`

**Authorization**: `[SuperAdminOnly]`

**Response**:
```json
[
  {
    "roleId": 1,
    "name": "SuperAdmin",
    "description": "Super administrator with full system access",
    "isSystemRole": true,
    "societyId": null,
    "permissions": ["...all permissions..."]
  }
]
```

### 12. Get Society Roles
Retrieve custom roles for a specific society.

**Endpoint**: `GET /api/roles/society/{societyId}`

**Authorization**: `[SocietyScope]` - Society scope enforced

**Parameters**:
- `societyId` (path, required): Society ID

**Response**:
```json
[
  {
    "roleId": 5,
    "name": "Custom Manager",
    "description": "Custom role for managers",
    "isSystemRole": false,
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "societyName": "Green Valley Society",
    "permissions": ["read_users", "update_users", "create_maintenance"]
  }
]
```

### 13. Check Role Name Availability
Check if a role name is available in the specified scope.

**Endpoint**: `GET /api/roles/check-name`

**Authorization**: `[AdminRoles]`

**Query Parameters**:
- `name` (required): Role name to check
- `societyId` (optional): Society ID for society-specific roles

**Response**:
```json
{
  "name": "Custom Role", 
  "societyId": "123e4567-e89b-12d3-a456-426614174000",
  "isAvailable": true,
  "message": "Role name is available"
}
```

## Authorization Matrix

| Operation | SuperAdmin | SocietyAdmin | Resident | Security |
|-----------|------------|--------------|----------|----------|
| View all permissions | ✅ | ✅ | ❌ | ❌ |
| Search roles (all) | ✅ | ✅* | ❌ | ❌ |
| View role details | ✅ | ✅* | ❌ | ❌ |
| Create system role | ✅ | ❌ | ❌ | ❌ |
| Create society role | ✅ | ✅* | ❌ | ❌ |
| Update custom role | ✅ | ✅* | ❌ | ❌ |
| Delete custom role | ✅ | ✅* | ❌ | ❌ |
| Assign role | ✅ | ✅* | ❌ | ❌ |
| Remove role | ✅ | ✅* | ❌ | ❌ |
| View user roles | ✅ | ✅ | ❌ | ❌ |
| View system roles | ✅ | ❌ | ❌ | ❌ |
| View society roles | ✅ | ✅* | ❌ | ❌ |

*SocietyAdmin access is restricted to their own society scope

## Error Handling

### Common Error Responses

**Validation Errors (400 Bad Request)**:
```json
{
  "success": false,
  "message": "Validation failed",
  "role": null,
  "errors": [
    "Role name 'Manager' already exists in society scope",
    "Invalid permissions: invalid_permission"
  ]
}
```

**Unauthorized Access (403 Forbidden)**:
```json
{
  "success": false,
  "message": "You can only create roles for your own society",
  "role": null,
  "errors": []
}
```

**Role Not Found (404 Not Found)**:
```json
{
  "success": false,
  "message": "Role not found",
  "role": null,
  "errors": []
}
```

**System Role Protection (400 Bad Request)**:
```json
{
  "success": false,
  "message": "System roles cannot be modified",
  "role": null,
  "errors": []
}
```

**Role in Use (400 Bad Request)**:
```json
{
  "success": false,
  "message": "Cannot delete role. It is assigned to 5 user(s)",
  "role": null,
  "errors": []
}
```

## Usage Examples

### Create Custom Role (JavaScript)
```javascript
const createRole = async (roleData) => {
  const response = await fetch('/api/roles', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${authToken}`
    },
    body: JSON.stringify(roleData)
  });
  
  return await response.json();
};

// Usage
const newRole = await createRole({
  name: 'Maintenance Manager',
  description: 'Manages maintenance operations',
  societyId: '123e4567-e89b-12d3-a456-426614174000',
  permissions: ['read_maintenance', 'update_maintenance', 'assign_maintenance']
});
```

### Assign Role to User (C#)
```csharp
public async Task<RoleOperationResponseDto> AssignRoleAsync(Guid userId, int roleId, Guid? societyId)
{
    var assignDto = new AssignRoleDto
    {
        UserId = userId,
        RoleId = roleId,
        SocietyId = societyId
    };

    using var client = new HttpClient();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
    
    var response = await client.PostAsJsonAsync("/api/roles/assign", assignDto);
    return await response.Content.ReadFromJsonAsync<RoleOperationResponseDto>();
}
```

### Search Roles with Filtering (JavaScript)
```javascript
const searchRoles = async (filters) => {
  const params = new URLSearchParams(filters);
  const response = await fetch(`/api/roles?${params}`, {
    headers: { 'Authorization': `Bearer ${authToken}` }
  });
  
  return await response.json();
};

// Usage
const roles = await searchRoles({
  name: 'Manager',
  societyId: '123e4567-e89b-12d3-a456-426614174000',
  page: 1,
  pageSize: 10
});
```

## Best Practices

### Role Design
1. **Least Privilege**: Assign only necessary permissions
2. **Clear Naming**: Use descriptive role names
3. **Documentation**: Provide clear role descriptions
4. **Regular Review**: Periodically review custom roles and permissions

### Permission Management
1. **Granular Permissions**: Use specific permissions rather than broad access
2. **Category Organization**: Group related permissions logically
3. **Future-Proof**: Consider future features when designing permissions
4. **Audit Trail**: Monitor permission changes and assignments

### Security Considerations
1. **Society Isolation**: Custom roles are isolated per society
2. **System Role Protection**: System roles cannot be modified or deleted
3. **Assignment Validation**: Proper validation for role assignments
4. **Access Logging**: All operations are logged for audit purposes

## Database Schema

### Roles Table
```sql
CREATE TABLE Role (
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL,
    Description NVARCHAR(200) NULL,
    IsSystemRole BIT NOT NULL DEFAULT 0,
    SocietyId UNIQUEIDENTIFIER NULL,
    Permissions NVARCHAR(2000) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    FOREIGN KEY (SocietyId) REFERENCES Society(SocietyId)
);

-- Unique constraint for name within society scope
CREATE UNIQUE INDEX IX_Role_Name_SocietyId ON Role (Name, SocietyId);
```

### UserRoles Table
```sql
CREATE TABLE UserRole (
    UserRoleId UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    RoleId INT NOT NULL,
    SocietyId UNIQUEIDENTIFIER NULL,
    FOREIGN KEY (UserId) REFERENCES [User](UserId),
    FOREIGN KEY (RoleId) REFERENCES Role(RoleId),
    FOREIGN KEY (SocietyId) REFERENCES Society(SocietyId)
);
```

## Monitoring and Logging

### Application Logs
- Role creation, update, deletion operations
- Role assignments and removals
- Permission validation results
- Authorization failures
- System role seeding activities

### Metrics to Monitor
- Number of custom roles per society
- Role assignment frequency
- Permission usage patterns
- Failed authorization attempts

## Conclusion

The Roles CRUD system provides a comprehensive and secure role management solution with proper authorization, society scoping, and permission-based access control. It supports both predefined system roles and flexible custom roles to meet diverse organizational needs while maintaining security and isolation between societies.

For additional support or questions about implementation, refer to the authorization documentation or contact the development team.