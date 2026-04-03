# User Role Assignment API

This document describes the User Role Assignment APIs that allow administrators to manage roles assigned to users within their society scope.

## Endpoints Overview

| Method | Endpoint | Description | Authorization |
|--------|----------|-------------|---------------|
| POST | `/users/{id}/roles` | Assign roles to user | AdminRoles |
| GET | `/users/{id}/roles` | Get user's roles | ResourceOwnerOrAdmin |
| DELETE | `/users/{id}/roles` | Remove roles from user | AdminRoles |

## Authentication & Authorization

### Required Authorization
- **AdminRoles**: `SuperAdmin`, `SocietyAdmin` roles
- **ResourceOwnerOrAdmin**: User can access their own data, or admin can access users in their society

### Society Scoping
- **SuperAdmin**: Can manage roles for users across all societies
- **SocietyAdmin**: Can only manage roles for users within their own society
- Users can only view their own role assignments

## API Endpoints

### 1. Assign Roles to User

**POST** `/users/{id}/roles`

Assign multiple roles to a user. Admins can only assign roles within their society scope.

#### Request

**Path Parameters:**
- `id` (Guid): User ID to assign roles to

**Body:**
```json
{
  "roleIds": [1, 2, 3]
}
```

**Request Fields:**
- `roleIds` (List<int>, required): List of role IDs to assign to the user
  - Must contain at least one role ID
  - Roles must exist and be within admin's society scope

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "message": "All 3 roles assigned successfully",
  "assignedRoles": [
    {
      "roleId": 1,
      "roleName": "Resident",
      "success": true,
      "errorMessage": null
    },
    {
      "roleId": 2,
      "roleName": "MaintenanceManager",
      "success": true,
      "errorMessage": null
    }
  ],
  "errors": []
}
```

**Partial Success Response (400 Bad Request):**
```json
{
  "success": false,
  "message": "2 of 3 roles assigned successfully",
  "assignedRoles": [
    {
      "roleId": 1,
      "roleName": "Resident",
      "success": true,
      "errorMessage": null
    },
    {
      "roleId": 2,
      "roleName": "MaintenanceManager",
      "success": false,
      "errorMessage": "User already has this role"
    }
  ],
  "errors": [
    "Roles not found: 999"
  ]
}
```

#### Business Rules

1. **Society Scope Validation**
   - Admin can only assign roles to users within their society
   - SuperAdmin can assign roles to users across all societies

2. **Role Validation**
   - All role IDs must exist
   - Admin can only assign roles that belong to their society or system-wide roles
   - Cannot assign the same role multiple times to a user

3. **User Validation**
   - Target user must exist
   - User must be within admin's society scope (for non-SuperAdmin)

### 2. Get User Roles

**GET** `/users/{id}/roles`

Get all roles assigned to a user. Users can view their own roles, admins can view roles of users within their society.

#### Request

**Path Parameters:**
- `id` (Guid): User ID to get roles for

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "message": "Retrieved 2 roles for user",
  "userId": "123e4567-e89b-12d3-a456-426614174000",
  "userName": "9876543210",
  "fullName": "John Doe",
  "societyId": "456e7890-e89b-12d3-a456-426614174001",
  "societyName": "Green Valley Society",
  "roles": [
    {
      "roleId": 1,
      "roleName": "Resident",
      "description": "Standard resident with basic access",
      "isSystemRole": true,
      "roleSocietyId": null,
      "roleSocietyName": null,
      "permissions": [
        "read_users",
        "create_maintenance",
        "read_maintenance"
      ],
      "assignedAt": "2024-01-01T00:00:00Z",
      "assignedBy": null,
      "assignedByName": null
    }
  ]
}
```

**User Not Found (400 Bad Request):**
```json
{
  "success": false,
  "message": "User not found"
}
```

#### Business Rules

1. **Access Control**
   - Users can only view their own roles
   - Admins can view roles of users within their society scope
   - SuperAdmin can view roles of any user

2. **Society Scoping**
   - Only roles within the requesting admin's society scope are returned
   - System-wide roles are always visible

### 3. Remove Roles from User

**DELETE** `/users/{id}/roles`

Remove multiple roles from a user. Admins can only remove roles within their society scope.

#### Request

**Path Parameters:**
- `id` (Guid): User ID to remove roles from

**Body:**
```json
{
  "roleIds": [2, 3]
}
```

**Request Fields:**
- `roleIds` (List<int>, required): List of role IDs to remove from the user
  - Must contain at least one role ID
  - Roles must be currently assigned to the user

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "message": "All 2 roles removed successfully",
  "assignedRoles": [
    {
      "roleId": 2,
      "roleName": "MaintenanceManager",
      "success": true,
      "errorMessage": null
    },
    {
      "roleId": 3,
      "roleName": "FinancialManager",
      "success": true,
      "errorMessage": null
    }
  ],
  "errors": []
}
```

#### Business Rules

1. **Society Scope Validation**
   - Admin can only remove roles from users within their society
   - SuperAdmin can remove roles from users across all societies

2. **Role Assignment Validation**
   - Role must be currently assigned to the user
   - Admin can only remove roles that belong to their society or system-wide roles

3. **User Validation**
   - Target user must exist
   - User must be within admin's society scope (for non-SuperAdmin)

## Error Handling

### Common Error Responses

**Unauthorized (401):**
```json
{
  "success": false,
  "message": "Authentication required"
}
```

**Forbidden (403):**
```json
{
  "success": false,
  "message": "You don't have permission to manage roles for this user"
}
```

**User Not Found (400 Bad Request):**
```json
{
  "success": false,
  "message": "User not found"
}
```

**Society Scope Violation (403):**
```json
{
  "success": false,
  "message": "You can only assign roles to users within your society"
}
```

**Validation Error (400 Bad Request):**
```json
{
  "success": false,
  "message": "At least one role ID is required",
  "errors": [
    "The RoleIds field is required.",
    "At least one role ID is required"
  ]
}
```

**Internal Server Error (500):**
```json
{
  "success": false,
  "message": "An error occurred while assigning roles"
}
```

## Usage Examples

### Example 1: Assign Multiple Roles to User

```bash
# Request
POST /users/123e4567-e89b-12d3-a456-426614174000/roles
Authorization: Bearer <jwt_token>
Content-Type: application/json

{
  "roleIds": [1, 4]
}

# Response (200 OK)
{
  "success": true,
  "message": "All 2 roles assigned successfully",
  "assignedRoles": [
    {
      "roleId": 1,
      "roleName": "Resident",
      "success": true
    },
    {
      "roleId": 4,
      "roleName": "SecurityGuard",
      "success": true
    }
  ],
  "errors": []
}
```

### Example 2: Get User Roles (User viewing own roles)

```bash
# Request
GET /users/123e4567-e89b-12d3-a456-426614174000/roles
Authorization: Bearer <jwt_token>

# Response (200 OK)
{
  "success": true,
  "message": "Retrieved 2 roles for user",
  "userId": "123e4567-e89b-12d3-a456-426614174000",
  "userName": "9876543210",
  "fullName": "John Doe",
  "roles": [
    {
      "roleId": 1,
      "roleName": "Resident",
      "permissions": ["read_users", "create_maintenance"]
    }
  ]
}
```

### Example 3: Remove Roles from User

```bash
# Request
DELETE /users/123e4567-e89b-12d3-a456-426614174000/roles
Authorization: Bearer <jwt_token>
Content-Type: application/json

{
  "roleIds": [4]
}

# Response (200 OK)
{
  "success": true,
  "message": "All 1 roles removed successfully",
  "assignedRoles": [
    {
      "roleId": 4,
      "roleName": "SecurityGuard",
      "success": true
    }
  ]
}
```

## Integration Notes

### Frontend Integration

1. **Role Selection UI**
   - Use the `/roles` API to get available roles for society
   - Filter roles based on user's society and admin permissions
   - Present roles with descriptions and permission details

2. **User Role Management**
   - Display current user roles with ability to add/remove
   - Show role permissions and society scope
   - Provide bulk assignment/removal capabilities

3. **Validation**
   - Validate role selection before API calls
   - Handle partial success scenarios appropriately
   - Show detailed error messages for failed assignments

### Backend Integration

1. **Service Dependencies**
   - `IRoleService` for role management operations
   - `ISocietyAuthorizationService` for society scoping
   - `IAuthService` for user access validation

2. **Database Operations**
   - Proper transaction handling for bulk operations
   - Efficient querying with appropriate includes
   - Audit logging for role assignment changes

3. **Caching Considerations**
   - User role cache invalidation after assignment changes
   - Permission cache updates for affected users
   - JWT token refresh may be required for immediate effect

## Security Considerations

1. **Society Isolation**
   - Strict validation of society scope for all operations
   - Prevention of cross-society role assignments
   - Proper authorization attribute usage

2. **Role Validation**
   - Verification of role existence and admin permissions
   - Prevention of privilege escalation
   - Validation of society-specific custom roles

3. **Audit Trail**
   - Logging of all role assignment operations
   - Tracking of admin actions and changes
   - Monitoring of suspicious role assignment patterns

4. **Rate Limiting**
   - Consider implementing rate limiting for bulk operations
   - Monitor for automated role assignment attempts
   - Protect against abuse of role management APIs