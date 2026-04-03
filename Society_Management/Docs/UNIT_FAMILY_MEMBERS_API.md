# Unit Family Members API Documentation

## Overview
The Unit Family Members API provides comprehensive management of household members within residential units. This API supports adding, managing, and tracking multiple family members per unit with detailed relationship tracking and history management.

## Base URL
`/api/societies/{societyId}/units/{id}/members`

## Authentication
All endpoints require JWT authentication. The API enforces society-based access control where users can only access units and members within their assigned society (except SuperAdmins).

## Authorization Roles
- **SuperAdmin**: Full access across all societies
- **SocietyAdmin**: Full CRUD access within their assigned society
- **Resident**: Read access to units and members within their society

## Core Concepts

### Relationship Types
- **Owner**: Primary or secondary owner of the unit (can be primary)
- **Tenant**: Renter of the unit (can be primary)  
- **Spouse**: Spouse of the owner/tenant
- **Child**: Son or daughter
- **Parent**: Father or mother
- **Sibling**: Brother or sister
- **Relative**: Other family member
- **Guest**: Temporary resident
- **Caretaker**: Live-in caretaker

### Member Status
- **Active**: Currently residing in the unit
- **Inactive**: Previously resided but moved out
- **Primary**: Primary owner or tenant (only one per unit)

## Endpoints

### 1. Add Unit Member
Adds a new family member to a unit.

**Endpoint:** `POST /api/societies/{societyId}/units/{id}/members`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "relationshipType": "Spouse",
  "isPrimary": false,
  "moveInDate": "2024-01-15T10:00:00Z",
  "notes": "Spouse of primary owner"
}
```

#### Response
```json
{
  "success": true,
  "message": "Unit member added successfully",
  "member": {
    "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userFullName": "Jane Doe",
    "userMobile": "+91-9876543210",
    "userEmail": "jane.doe@email.com",
    "userProfilePhotoUrl": "https://example.com/profile.jpg",
    "relationshipType": "Spouse",
    "isPrimary": false,
    "moveInDate": "2024-01-15T10:00:00Z",
    "moveOutDate": null,
    "isActive": true,
    "notes": "Spouse of primary owner",
    "createdAt": "2024-01-21T10:00:00Z",
    "updatedAt": null,
    "timeAgo": "Just now",
    "residencyDuration": 6
  }
}
```

### 2. Get All Unit Members
Retrieves all members of a unit with filtering and pagination.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}/members`  
**Authorization:** SocietyScope required

#### Query Parameters
- `userId` (guid): Filter by specific user ID
- `relationshipType` (string): Filter by relationship type
- `isPrimary` (boolean): Filter by primary status
- `isActive` (boolean): Filter by active status
- `moveInAfter` (datetime): Filter members who moved in after this date
- `moveInBefore` (datetime): Filter members who moved in before this date
- `moveOutAfter` (datetime): Filter members who moved out after this date
- `moveOutBefore` (datetime): Filter members who moved out before this date
- `includeInactive` (boolean): Include inactive members (default: false)
- `page` (integer): Page number (default: 1)
- `pageSize` (integer): Items per page (default: 20, max: 100)

#### Example Request
```
GET /api/societies/3fa85f64-5717-4562-b3fc-2c963f66afa6/units/3fa85f64-5717-4562-b3fc-2c963f66afa6/members?relationshipType=Child&isActive=true&page=1&pageSize=10
```

#### Response
```json
{
  "success": true,
  "message": "Retrieved 3 unit members",
  "members": [
    {
      "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "userFullName": "John Doe",
      "userMobile": "+91-9876543210",
      "userEmail": "john.doe@email.com",
      "userProfilePhotoUrl": null,
      "relationshipType": "Owner",
      "isPrimary": true,
      "moveInDate": "2024-01-15T10:00:00Z",
      "moveOutDate": null,
      "isActive": true,
      "notes": null,
      "createdAt": "2024-01-15T10:00:00Z",
      "updatedAt": null,
      "timeAgo": "6 months ago",
      "residencyDuration": 6
    },
    {
      "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "userFullName": "Jane Doe",
      "relationshipType": "Spouse",
      "isPrimary": false,
      "moveInDate": "2024-01-15T10:00:00Z",
      "isActive": true,
      "residencyDuration": 6
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalRecords": 3,
  "totalPages": 1
}
```

### 3. Get Specific Unit Member
Retrieves details of a specific unit member.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}/members/{memberId}`  
**Authorization:** SocietyScope required

#### Response
```json
{
  "success": true,
  "message": "Unit member retrieved successfully",
  "member": {
    "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userFullName": "John Doe",
    "userMobile": "+91-9876543210",
    "relationshipType": "Owner",
    "isPrimary": true,
    "moveInDate": "2024-01-15T10:00:00Z",
    "isActive": true,
    "residencyDuration": 6
  }
}
```

### 4. Update Unit Member
Updates an existing unit member's information.

**Endpoint:** `PUT /api/societies/{societyId}/units/{id}/members/{memberId}`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "relationshipType": "Tenant",
  "isPrimary": true,
  "moveInDate": "2024-02-01T10:00:00Z",
  "isActive": true,
  "notes": "Updated relationship type"
}
```

#### Response
```json
{
  "success": true,
  "message": "Unit member updated successfully",
  "member": {
    "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "relationshipType": "Tenant",
    "isPrimary": true,
    "moveInDate": "2024-02-01T10:00:00Z",
    "updatedAt": "2024-01-21T15:30:00Z"
  }
}
```

### 5. Remove Unit Member
Removes a member from a unit (soft delete).

**Endpoint:** `DELETE /api/societies/{societyId}/units/{id}/members/{memberId}`  
**Authorization:** SocietyAdmin required

#### Response
```json
{
  "success": true,
  "message": "Unit member removed successfully"
}
```

### 6. Bulk Add Unit Members
Adds multiple members to a unit in a single operation.

**Endpoint:** `POST /api/societies/{societyId}/units/{id}/members/bulk`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "members": [
    {
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "relationshipType": "Owner",
      "isPrimary": true,
      "moveInDate": "2024-01-15T10:00:00Z"
    },
    {
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "relationshipType": "Spouse",
      "isPrimary": false,
      "moveInDate": "2024-01-15T10:00:00Z"
    },
    {
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa8",
      "relationshipType": "Child",
      "isPrimary": false,
      "moveInDate": "2024-01-20T10:00:00Z"
    }
  ],
  "overwriteExisting": false
}
```

#### Response
```json
{
  "success": true,
  "message": "Successfully processed 3 members"
}
```

### 7. Get Unit Member Statistics
Provides comprehensive statistics about unit members.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}/members/stats`  
**Authorization:** SocietyScope required

#### Response
```json
{
  "totalMembers": 4,
  "activeMembers": 4,
  "inactiveMembers": 0,
  "primaryMembers": 1,
  "membersByRelationshipType": {
    "Owner": 1,
    "Spouse": 1,
    "Child": 2
  },
  "averageResidencyDurationMonths": 6,
  "oldestMoveInDate": "2024-01-15T10:00:00Z",
  "mostRecentMoveInDate": "2024-01-20T10:00:00Z",
  "membersMovedInThisMonth": 0,
  "membersMovedOutThisMonth": 0,
  "recentMembers": [
    {
      "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "userFullName": "John Doe Jr.",
      "relationshipType": "Child",
      "moveInDate": "2024-01-20T10:00:00Z",
      "timeAgo": "1 day ago"
    }
  ]
}
```

### 8. Get Available Relationship Types
Retrieves all available relationship types for unit members.

**Endpoint:** `GET /api/societies/{societyId}/units/relationship-types`  
**Authorization:** SocietyScope required

#### Response
```json
[
  {
    "type": "Owner",
    "description": "Primary or secondary owner of the unit",
    "isPrimaryEligible": true
  },
  {
    "type": "Tenant",
    "description": "Renter of the unit",
    "isPrimaryEligible": true
  },
  {
    "type": "Spouse",
    "description": "Spouse of the owner/tenant",
    "isPrimaryEligible": false
  },
  {
    "type": "Child",
    "description": "Son or daughter",
    "isPrimaryEligible": false
  },
  {
    "type": "Parent",
    "description": "Father or mother",
    "isPrimaryEligible": false
  },
  {
    "type": "Sibling",
    "description": "Brother or sister",
    "isPrimaryEligible": false
  },
  {
    "type": "Relative",
    "description": "Other family member",
    "isPrimaryEligible": false
  },
  {
    "type": "Guest",
    "description": "Temporary resident",
    "isPrimaryEligible": false
  },
  {
    "type": "Caretaker",
    "description": "Live-in caretaker",
    "isPrimaryEligible": false
  }
]
```

## User Unit History API

### Get User Unit History
Retrieves the complete unit membership history for a specific user.

**Endpoint:** `GET /api/users/{userId}/units/history`  
**Authorization:** SocietyScope required

#### Response
```json
[
  {
    "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "userFullName": "John Doe",
    "relationshipType": "Owner",
    "moveInDate": "2024-01-15T10:00:00Z",
    "moveOutDate": null,
    "isActive": true,
    "residencyDurationMonths": 6,
    "status": "Current"
  },
  {
    "unitMemberId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
    "unitNumber": "B205",
    "userFullName": "John Doe",
    "relationshipType": "Tenant",
    "moveInDate": "2023-06-01T10:00:00Z",
    "moveOutDate": "2024-01-10T10:00:00Z",
    "isActive": false,
    "residencyDurationMonths": 7,
    "status": "Moved Out"
  }
]
```

## Error Responses
All endpoints return consistent error responses:

```json
{
  "success": false,
  "message": "Error description"
}
```

### Common HTTP Status Codes
- `200 OK`: Successful operation
- `201 Created`: Member created successfully
- `400 Bad Request`: Invalid request data or business rule violation
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Unit or member not found
- `500 Internal Server Error`: Unexpected server error

## Business Rules

### Member Addition Rules
- Users must exist within the same society as the unit
- Cannot add duplicate active members to the same unit
- Only one primary member allowed per unit per relationship type
- Primary eligibility depends on relationship type

### Relationship Type Rules
- **Owner** and **Tenant** can be marked as primary
- Only one primary member per unit across all relationship types
- Relationship types are predefined and cannot be customized

### Member Management Rules
- Members are soft-deleted (marked inactive) rather than permanently removed
- Move-out date is automatically set when removing members
- Historical data is preserved for audit and reporting purposes

### Bulk Operation Rules
- Maximum 50 members per bulk operation
- `overwriteExisting` flag controls handling of duplicate members
- Partial success is allowed - some members may fail while others succeed

## Usage Examples

### Complete Family Setup Example

1. **Add Primary Owner**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/members" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "owner-user-id",
    "relationshipType": "Owner",
    "isPrimary": true
  }'
```

2. **Add Family Members in Bulk**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/members/bulk" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "members": [
      {
        "userId": "spouse-user-id",
        "relationshipType": "Spouse"
      },
      {
        "userId": "child1-user-id",
        "relationshipType": "Child"
      },
      {
        "userId": "child2-user-id",
        "relationshipType": "Child"
      }
    ]
  }'
```

3. **Get Family Statistics**
```bash
curl -X GET "/api/societies/society-id/units/unit-id/members/stats" \
  -H "Authorization: Bearer your-jwt-token"
```

4. **Get User's Unit History**
```bash
curl -X GET "/api/users/user-id/units/history" \
  -H "Authorization: Bearer your-jwt-token"
```

### Member Lifecycle Management

1. **Update Member Relationship**
```bash
curl -X PUT "/api/societies/society-id/units/unit-id/members/member-id" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "relationshipType": "Tenant",
    "isPrimary": true,
    "notes": "Changed from Owner to Tenant"
  }'
```

2. **Move Out Member**
```bash
curl -X PUT "/api/societies/society-id/units/unit-id/members/member-id" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "isActive": false,
    "moveOutDate": "2024-01-31T10:00:00Z"
  }'
```

3. **Remove Member Completely**
```bash
curl -X DELETE "/api/societies/society-id/units/unit-id/members/member-id" \
  -H "Authorization: Bearer your-jwt-token"
```

## Integration Notes

### Database Schema
- The `UnitMember` entity maintains relationships between `Unit` and `User`
- Supports temporal data with `MoveInDate` and `MoveOutDate`
- Audit trail with `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy`
- Soft deletes with `IsActive` flag

### Performance Considerations
- Database indexes on `UnitId`, `UserId`, and `IsActive` for optimal query performance
- Pagination support for large member lists
- Efficient filtering with parameterized queries

### Security Considerations
- Society-based access control prevents cross-society data access
- Role-based permissions for CRUD operations
- Audit logging for all member management operations

This comprehensive API supports the complete lifecycle of family member management within units, providing robust tracking, reporting, and administrative capabilities for society management systems.