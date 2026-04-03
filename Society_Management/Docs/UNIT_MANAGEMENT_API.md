# Unit Management CRUD API Documentation

## Overview
The Unit Management API provides comprehensive CRUD operations for managing residential units/flats within societies. This API supports creating, reading, updating, and deleting units, along with advanced features like bulk creation, owner assignment, occupancy management, and comprehensive statistics.

## Base URL
`/api/societies/{societyId}/units`

## Authentication
All endpoints require JWT authentication. The API enforces society-based access control where users can only access units within their assigned society (except SuperAdmins).

## Authorization Roles
- **SuperAdmin**: Full access across all societies
- **SocietyAdmin**: Full access within their assigned society
- **Resident**: Read access to units within their society

## Endpoints

### 1. Create Unit
Creates a new unit within a society.

**Endpoint:** `POST /api/societies/{societyId}/units`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "unitNumber": "A101",
  "floor": 1,
  "unitType": "2BHK",
  "carpetArea": 850.5,
  "builtUpArea": 1050.0,
  "occupancyStatus": "Vacant",
  "primaryOwnerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "currentTenantId": null,
  "occupiedSince": null,
  "monthlyRent": null,
  "bedrooms": 2,
  "bathrooms": 2,
  "hasBalcony": true,
  "hasParking": true,
  "description": "Spacious 2BHK unit with garden view",
  "buildingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "wingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

#### Response
```json
{
  "success": true,
  "message": "Unit created successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "floor": 1,
    "unitType": "2BHK",
    "occupancyStatus": "Vacant",
    "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
    "timeAgo": "Just now",
    "isActive": true,
    "residents": []
  }
}
```

### 2. Get Unit
Retrieves a specific unit by ID.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}`  
**Authorization:** SocietyScope required

#### Response
```json
{
  "success": true,
  "message": "Unit retrieved successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "floor": 1,
    "unitType": "2BHK",
    "carpetArea": 850.5,
    "builtUpArea": 1050.0,
    "occupancyStatus": "Occupied",
    "primaryOwnerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "primaryOwnerName": "John Doe",
    "currentTenantId": null,
    "bedrooms": 2,
    "bathrooms": 2,
    "hasBalcony": true,
    "hasParking": true,
    "monthlyRent": null,
    "description": "Spacious 2BHK unit",
    "societyName": "Green Valley Society",
    "buildingName": "Building Alpha",
    "wingName": "Wing A",
    "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
    "floorName": "1st Floor",
    "occupancyDuration": 6,
    "isActive": true,
    "createdAt": "2024-01-15T10:30:00Z",
    "updatedAt": "2024-01-20T14:15:00Z",
    "timeAgo": "2 weeks ago",
    "residents": [
      {
        "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
        "fullName": "John Doe",
        "mobile": "+91-9876543210",
        "email": "john.doe@email.com",
        "relationshipType": "Owner",
        "isPrimary": true,
        "movedInDate": "2024-01-15T10:30:00Z"
      }
    ]
  }
}
```

### 3. Update Unit
Updates an existing unit.

**Endpoint:** `PUT /api/societies/{societyId}/units/{id}`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "unitNumber": "A102",
  "floor": 1,
  "unitType": "3BHK",
  "carpetArea": 1200.0,
  "builtUpArea": 1450.0,
  "occupancyStatus": "Occupied",
  "monthlyRent": 25000.0,
  "bedrooms": 3,
  "bathrooms": 3,
  "hasBalcony": true,
  "hasParking": true,
  "description": "Updated description",
  "isActive": true
}
```

#### Response
```json
{
  "success": true,
  "message": "Unit updated successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A102",
    "unitType": "3BHK",
    "carpetArea": 1200.0,
    "builtUpArea": 1450.0,
    "monthlyRent": 25000.0,
    "updatedAt": "2024-01-21T09:15:00Z"
  }
}
```

### 4. Delete Unit
Deletes a unit (only if no associated data exists).

**Endpoint:** `DELETE /api/societies/{societyId}/units/{id}`  
**Authorization:** SocietyAdmin required

#### Response
```json
{
  "success": true,
  "message": "Unit deleted successfully"
}
```

### 5. Get Units (List with Pagination)
Retrieves units with advanced filtering, searching, and pagination.

**Endpoint:** `GET /api/societies/{societyId}/units`  
**Authorization:** SocietyScope required

#### Query Parameters
- `unitNumber` (string): Filter by unit number (partial match)
- `floor` (integer): Filter by specific floor
- `unitType` (string): Filter by unit type (e.g., "2BHK", "3BHK")
- `occupancyStatus` (string): Filter by occupancy status ("Vacant", "Occupied", "UnderMaintenance")
- `buildingId` (guid): Filter by building ID
- `wingId` (guid): Filter by wing ID
- `primaryOwnerId` (guid): Filter by primary owner ID
- `isActive` (boolean): Filter by active status
- `hasParking` (boolean): Filter by parking availability
- `hasBalcony` (boolean): Filter by balcony availability
- `minBedrooms` (integer): Minimum number of bedrooms
- `maxBedrooms` (integer): Maximum number of bedrooms
- `minCarpetArea` (decimal): Minimum carpet area
- `maxCarpetArea` (decimal): Maximum carpet area
- `minRent` (decimal): Minimum monthly rent
- `maxRent` (decimal): Maximum monthly rent
- `occupiedAfter` (datetime): Filter units occupied after this date
- `occupiedBefore` (datetime): Filter units occupied before this date
- `createdAfter` (datetime): Filter units created after this date
- `createdBefore` (datetime): Filter units created before this date
- `page` (integer): Page number (default: 1)
- `pageSize` (integer): Items per page (default: 20, max: 100)
- `sortBy` (string): Sort field ("UnitNumber", "Floor", "UnitType", "OccupancyStatus", "CarpetArea", "MonthlyRent", "CreatedAt")
- `sortDescending` (boolean): Sort order (default: true)

#### Example Request
```
GET /api/societies/3fa85f64-5717-4562-b3fc-2c963f66afa6/units?unitType=2BHK&occupancyStatus=Vacant&hasParking=true&page=1&pageSize=20&sortBy=UnitNumber&sortDescending=false
```

#### Response
```json
{
  "success": true,
  "message": "Retrieved 5 units",
  "page": 1,
  "pageSize": 20,
  "totalRecords": 5,
  "totalPages": 1,
  "units": [
    {
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "A101",
      "floor": 1,
      "unitType": "2BHK",
      "occupancyStatus": "Vacant",
      "buildingName": "Building Alpha",
      "wingName": "Wing A",
      "primaryOwnerName": null,
      "currentTenantName": null,
      "isActive": true,
      "createdAt": "2024-01-15T10:30:00Z",
      "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
      "floorName": "1st Floor",
      "timeAgo": "2 weeks ago",
      "residentCount": 0
    }
  ]
}
```

### 6. Create Bulk Units
Creates multiple units in bulk using a pattern.

**Endpoint:** `POST /api/societies/{societyId}/units/bulk`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "unitNumberPrefix": "A",
  "startFloor": 1,
  "endFloor": 5,
  "unitsPerFloor": 4,
  "unitType": "2BHK",
  "carpetArea": 850.0,
  "builtUpArea": 1050.0,
  "bedrooms": 2,
  "bathrooms": 2,
  "hasBalcony": true,
  "hasParking": true,
  "buildingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "wingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "description": "Standard 2BHK unit"
}
```

#### Response
```json
{
  "success": true,
  "message": "Successfully created 20 units",
  "units": [
    {
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "A101",
      "floor": 1,
      "unitType": "2BHK",
      "occupancyStatus": "Vacant",
      "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
      "residentCount": 0
    }
  ]
}
```

### 7. Get Available Units
Retrieves all vacant/available units.

**Endpoint:** `GET /api/societies/{societyId}/units/available`  
**Authorization:** SocietyScope required

#### Query Parameters
- `buildingId` (guid): Filter by building ID
- `wingId` (guid): Filter by wing ID

#### Response
```json
[
  {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "floor": 1,
    "unitType": "2BHK",
    "occupancyStatus": "Vacant",
    "buildingName": "Building Alpha",
    "wingName": "Wing A",
    "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
    "floorName": "1st Floor",
    "residentCount": 0
  }
]
```

### 8. Get Unit Statistics
Provides comprehensive statistics about units.

**Endpoint:** `GET /api/societies/{societyId}/units/stats`  
**Authorization:** SocietyScope required

#### Query Parameters
- `buildingId` (guid): Filter statistics by building
- `wingId` (guid): Filter statistics by wing

#### Response
```json
{
  "totalUnits": 50,
  "occupiedUnits": 42,
  "vacantUnits": 7,
  "underMaintenanceUnits": 1,
  "activeUnits": 49,
  "inactiveUnits": 1,
  "unitsByType": {
    "1BHK": 10,
    "2BHK": 25,
    "3BHK": 15
  },
  "unitsByOccupancyStatus": {
    "Occupied": 42,
    "Vacant": 7,
    "UnderMaintenance": 1
  },
  "unitsByFloor": {
    "1": 10,
    "2": 10,
    "3": 10,
    "4": 10,
    "5": 10
  },
  "unitsByBuilding": {
    "Building Alpha": 25,
    "Building Beta": 25
  },
  "unitsByWing": {
    "Wing A": 25,
    "Wing B": 25
  },
  "averageCarpetArea": 875.5,
  "averageBuiltUpArea": 1087.25,
  "averageMonthlyRent": 22500.0,
  "totalResidents": 125,
  "occupancyRate": 84.0,
  "recentUnits": [
    {
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "A101",
      "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
      "timeAgo": "Just now"
    }
  ],
  "largestUnits": [
    {
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "A501",
      "unitType": "3BHK",
      "formattedAddress": "Unit A501, Wing A, Building Alpha, 5th Floor"
    }
  ],
  "highestRentUnits": [
    {
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "B501",
      "monthlyRent": 35000.0,
      "formattedAddress": "Unit B501, Wing B, Building Beta, 5th Floor"
    }
  ]
}
```

### 9. Assign Owner
Assigns a primary owner to a unit.

**Endpoint:** `POST /api/societies/{societyId}/units/{id}/assign-owner`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "isPrimaryOwner": true,
  "assignmentDate": "2024-01-21T10:00:00Z",
  "notes": "New owner assignment"
}
```

#### Response
```json
{
  "success": true,
  "message": "Owner assigned successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "primaryOwnerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "primaryOwnerName": "John Doe",
    "occupancyStatus": "Occupied",
    "occupiedSince": "2024-01-21T10:00:00Z"
  }
}
```

### 10. Remove Owner
Removes the primary owner from a unit.

**Endpoint:** `DELETE /api/societies/{societyId}/units/{id}/remove-owner`  
**Authorization:** SocietyAdmin required

#### Response
```json
{
  "success": true,
  "message": "Owner removed successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "primaryOwnerId": null,
    "primaryOwnerName": null,
    "occupancyStatus": "Vacant",
    "occupiedSince": null
  }
}
```

### 11. Transfer Unit
Transfers unit ownership to a new owner.

**Endpoint:** `POST /api/societies/{societyId}/units/{id}/transfer`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "newOwnerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "transferDate": "2024-01-21T15:00:00Z",
  "transferAmount": 5000000.0,
  "transferNotes": "Unit sold to new owner",
  "clearCurrentTenant": false
}
```

#### Response
```json
{
  "success": true,
  "message": "Unit transferred successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "primaryOwnerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "primaryOwnerName": "Jane Smith",
    "occupiedSince": "2024-01-21T15:00:00Z"
  }
}
```

### 12. Change Occupancy
Changes the occupancy status of a unit.

**Endpoint:** `PATCH /api/societies/{societyId}/units/{id}/occupancy`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "occupancyStatus": "Occupied",
  "currentTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "occupiedSince": "2024-01-21T12:00:00Z",
  "monthlyRent": 28000.0,
  "notes": "New tenant moved in"
}
```

#### Response
```json
{
  "success": true,
  "message": "Unit occupancy changed successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "occupancyStatus": "Occupied",
    "currentTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "currentTenantName": "Alice Johnson",
    "monthlyRent": 28000.0,
    "occupiedSince": "2024-01-21T12:00:00Z"
  }
}
```

### 13. Update Unit Status
Activates or deactivates a unit.

**Endpoint:** `PATCH /api/societies/{societyId}/units/{id}/status`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
true
```

#### Response
```json
{
  "success": true,
  "message": "Unit updated successfully",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "isActive": true
  }
}
```

### 14. Check Unit Existence
Checks if a unit exists within the user's access scope.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}/exists`  
**Authorization:** SocietyScope required

#### Response
```json
true
```

### 15. Get Unit Occupancy History
Retrieves the occupancy history of a unit.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}/occupancy-history`  
**Authorization:** SocietyScope required

#### Response
```json
{
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "unitNumber": "A101",
  "occupancyHistory": [
    {
      "occupantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "occupantName": "John Doe",
      "occupancyType": "Owner",
      "startDate": "2024-01-15T10:00:00Z",
      "endDate": null,
      "monthlyRent": null,
      "status": "Active",
      "durationInMonths": 6
    }
  ]
}
```

## User Units API

### Get User Units
Retrieves units associated with a specific user.

**Endpoint:** `GET /api/users/{userId}/units`  
**Authorization:** SocietyScope required

#### Response
```json
[
  {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "floor": 1,
    "unitType": "2BHK",
    "occupancyStatus": "Occupied",
    "buildingName": "Building Alpha",
    "wingName": "Wing A",
    "formattedAddress": "Unit A101, Wing A, Building Alpha, 1st Floor",
    "residentCount": 3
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
- `201 Created`: Resource created successfully
- `400 Bad Request`: Invalid request data or business rule violation
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Resource not found
- `500 Internal Server Error`: Unexpected server error

## Business Rules

### Unit Number Validation
- Unit numbers must be unique within a society
- Cannot contain special characters except hyphens and periods
- Maximum length: 20 characters

### Owner Assignment Rules
- Primary owner must be a user within the same society
- Only one primary owner per unit
- Assigning a primary owner automatically sets occupancy status to "Occupied"

### Occupancy Status Rules
- Valid statuses: "Vacant", "Occupied", "UnderMaintenance"
- Cannot delete units with "Occupied" status
- Tenant assignment requires "Occupied" status

### Bulk Creation Rules
- Maximum 200 units per bulk operation
- Unit number conflicts will prevent entire bulk operation
- Floor range: 0-200 (0 = Ground floor)
- Units per floor: 1-50

### Deletion Rules
- Units with associated bills, visitors, or residents cannot be deleted
- Inactive units can be deleted if no dependencies exist
- Consider deactivation instead of deletion for units with history

## Rate Limits
- General API: 1000 requests per hour per user
- Bulk operations: 10 requests per hour per user
- Statistics: 100 requests per hour per user

## Examples

### Complete Unit Lifecycle Example

1. **Create Unit**
```bash
curl -X POST "/api/societies/society-id/units" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "unitNumber": "A101",
    "floor": 1,
    "unitType": "2BHK",
    "carpetArea": 850.0,
    "bedrooms": 2,
    "hasParking": true
  }'
```

2. **Assign Owner**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/assign-owner" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "owner-user-id",
    "isPrimaryOwner": true
  }'
```

3. **Update Unit Details**
```bash
curl -X PUT "/api/societies/society-id/units/unit-id" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "monthlyRent": 25000.0,
    "description": "Updated description"
  }'
```

4. **Get Unit Statistics**
```bash
curl -X GET "/api/societies/society-id/units/stats" \
  -H "Authorization: Bearer your-jwt-token"
```

This comprehensive API supports all aspects of unit management within a society management system, from basic CRUD operations to advanced features like bulk creation, owner management, and detailed analytics.