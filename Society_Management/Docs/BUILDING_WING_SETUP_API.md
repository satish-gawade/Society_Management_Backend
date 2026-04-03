# Building & Wing Setup API Documentation

## Overview
The Building & Wing Setup API provides comprehensive functionality for managing buildings and wings within societies. This API enables SuperAdmin and SocietyAdmin users to structure properties with detailed floor definitions, wing configurations, and complete building hierarchies.

## Authentication & Authorization
All endpoints require valid JWT authentication. Specific permission requirements are detailed below.

## Endpoints Structure
- **Buildings**: `/api/societies/{societyId}/buildings`
- **Wings**: `/api/buildings/{buildingId}/wings`

---

## Building Management

### 1. Create Building
**POST** `/api/societies/{societyId}/buildings`

Creates a new building with optional wings in a society.

#### Authorization
- **Roles**: SuperAdmin, SocietyAdmin (society-scoped)
- **Attribute**: `[SocietyAdmin]`

#### Parameters
- `societyId` (UUID): Society ID

#### Request Body
```json
{
    "name": "Tower A",
    "buildingNumber": "BLG001",
    "description": "Main residential tower with premium apartments",
    "totalFloors": 15,
    "buildingType": "Residential",
    "constructionYear": "2020-01-01T00:00:00Z",
    "address": "Plot 123, Sector 45",
    "wings": [
        {
            "name": "North Wing",
            "wingCode": "A1",
            "description": "North facing apartments",
            "totalFloors": 15,
            "unitsPerFloor": 4,
            "startingFloor": 1,
            "wingType": "Residential"
        },
        {
            "name": "South Wing",
            "wingCode": "A2",
            "description": "South facing apartments",
            "totalFloors": 15,
            "unitsPerFloor": 4,
            "startingFloor": 1,
            "wingType": "Residential"
        }
    ]
}
```

#### Validation Rules
- **name**: Required, 1-100 characters, unique within society
- **buildingNumber**: Optional, max 10 characters
- **description**: Optional, max 500 characters
- **totalFloors**: Required, range 1-200
- **buildingType**: Optional, max 100 characters, defaults to "Residential"
- **constructionYear**: Optional, valid date
- **address**: Optional, max 200 characters
- **wings**: Optional array of wings to create with the building

**Wing Validation Rules**:
- **name**: Required, 1-50 characters, unique within building
- **wingCode**: Optional, max 10 characters
- **totalFloors**: Required, range 1-200
- **unitsPerFloor**: Required, range 1-50
- **startingFloor**: Range 0-10, defaults to 1

#### Response
**Success (201 Created)**
```json
{
    "success": true,
    "message": "Building created successfully",
    "building": {
        "buildingId": "123e4567-e89b-12d3-a456-426614174000",
        "societyId": "456e7890-e12b-34d5-a678-901234567890",
        "name": "Tower A",
        "buildingNumber": "BLG001",
        "description": "Main residential tower with premium apartments",
        "totalFloors": 15,
        "totalWings": 2,
        "totalUnits": 120,
        "buildingType": "Residential",
        "constructionYear": "2020-01-01T00:00:00Z",
        "address": "Plot 123, Sector 45",
        "isActive": true,
        "createdAt": "2024-01-20T10:30:00Z",
        "updatedAt": null,
        "societyName": "Green Valley Society",
        "timeAgo": "Just now",
        "wings": [
            {
                "wingId": "789e0123-e45b-67c8-d901-234567890abc",
                "buildingId": "123e4567-e89b-12d3-a456-426614174000",
                "name": "North Wing",
                "wingCode": "A1",
                "description": "North facing apartments",
                "totalFloors": 15,
                "unitsPerFloor": 4,
                "totalUnits": 60,
                "startingFloor": 1,
                "endingFloor": 15,
                "wingType": "Residential",
                "isActive": true,
                "createdAt": "2024-01-20T10:30:00Z",
                "updatedAt": null,
                "buildingName": "Tower A",
                "timeAgo": "Just now",
                "floors": [
                    {
                        "floorNumber": 1,
                        "floorName": "1st Floor",
                        "unitsOnFloor": 4,
                        "unitNumbers": ["A1-0101", "A1-0102", "A1-0103", "A1-0104"]
                    }
                    // ... more floors
                ]
            }
            // ... more wings
        ]
    }
}
```

### 2. Get Building
**GET** `/api/societies/{societyId}/buildings/{id}`

Retrieves detailed building information including wings and floors.

#### Authorization
- **Attribute**: `[SocietyScope]`

#### Parameters
- `societyId` (UUID): Society ID
- `id` (UUID): Building ID

#### Response
```json
{
    "success": true,
    "message": "Building retrieved successfully",
    "building": {
        // ... complete building details with wings
    }
}
```

### 3. Update Building
**PUT** `/api/societies/{societyId}/buildings/{id}`

Updates building information. All fields are optional.

#### Authorization
- **Attribute**: `[SocietyAdmin]`

#### Request Body
```json
{
    "name": "Updated Tower A",
    "buildingNumber": "BLG001-UPD",
    "description": "Updated description",
    "totalFloors": 16,
    "buildingType": "Mixed Use",
    "address": "Updated address",
    "isActive": true
}
```

### 4. Delete Building
**DELETE** `/api/societies/{societyId}/buildings/{id}`

Deletes a building. Only allowed if no wings or units exist.

#### Authorization
- **Attribute**: `[SocietyAdmin]`

### 5. List Buildings
**GET** `/api/societies/{societyId}/buildings`

Retrieves buildings with advanced filtering and pagination.

#### Query Parameters
- `name` (string, optional): Filter by name (partial match)
- `buildingNumber` (string, optional): Filter by building number (partial match)
- `buildingType` (string, optional): Filter by type (partial match)
- `isActive` (boolean, optional): Filter by status
- `minFloors` (integer, optional): Minimum floors filter
- `maxFloors` (integer, optional): Maximum floors filter
- `createdAfter` (datetime, optional): Created after date
- `createdBefore` (datetime, optional): Created before date
- `page` (integer, default: 1): Page number
- `pageSize` (integer, default: 20, max: 100): Items per page
- `sortBy` (string, default: "CreatedAt"): Sort field
- `sortDescending` (boolean, default: true): Sort direction

#### Example Request
```
GET /api/societies/123e4567-e89b-12d3-a456-426614174000/buildings?buildingType=Residential&minFloors=10&page=1&pageSize=10
```

### 6. Building Statistics
**GET** `/api/societies/{societyId}/buildings/stats`

Comprehensive building analytics for a society.

#### Response
```json
{
    "totalBuildings": 25,
    "activeBuildings": 23,
    "inactiveBuildings": 2,
    "totalWings": 85,
    "totalUnits": 1250,
    "totalFloors": 375,
    "buildingsByType": {
        "Residential": 20,
        "Commercial": 3,
        "Mixed Use": 2
    },
    "buildingsByFloorsRange": {
        "1-5 floors": 5,
        "6-10 floors": 8,
        "11-20 floors": 10,
        "21+ floors": 2
    },
    "recentBuildings": [
        // ... 5 most recent buildings
    ],
    "largestBuildings": [
        // ... 5 largest buildings by units
    ],
    "averageFloorsPerBuilding": 15.5,
    "averageUnitsPerBuilding": 50.0
}
```

### 7. Floor Plan
**GET** `/api/societies/{societyId}/buildings/{id}/floorplan`

Get detailed floor plan with unit layout.

#### Query Parameters
- `wingId` (UUID, optional): Specific wing floor plan

#### Response
```json
{
    "buildingId": "123e4567-e89b-12d3-a456-426614174000",
    "wingId": "789e0123-e45b-67c8-d901-234567890abc",
    "buildingName": "Tower A",
    "wingName": "North Wing",
    "floors": [
        {
            "floorNumber": 1,
            "floorName": "1st Floor",
            "totalUnits": 4,
            "units": [
                {
                    "unitId": "unit-uuid-1",
                    "unitNumber": "A1-0101",
                    "unitType": "2BHK",
                    "isOccupied": true,
                    "ownerName": "John Doe"
                }
                // ... more units
            ]
        }
        // ... more floors
    ]
}
```

---

## Wing Management

### 1. Create Wing
**POST** `/api/buildings/{buildingId}/wings`

Creates a new wing in an existing building.

#### Authorization
- **Attribute**: `[SocietyAdmin]`

#### Request Body
```json
{
    "name": "East Wing",
    "wingCode": "E1",
    "description": "East facing premium units",
    "totalFloors": 12,
    "unitsPerFloor": 6,
    "startingFloor": 1,
    "wingType": "Premium"
}
```

### 2. Create Multiple Wings
**POST** `/api/buildings/{buildingId}/wings/bulk`

Creates multiple wings in a single operation.

#### Request Body
```json
{
    "wings": [
        {
            "name": "East Wing",
            "wingCode": "E1",
            "totalFloors": 12,
            "unitsPerFloor": 6,
            "startingFloor": 1
        },
        {
            "name": "West Wing",
            "wingCode": "W1",
            "totalFloors": 12,
            "unitsPerFloor": 6,
            "startingFloor": 1
        }
    ]
}
```

### 3. Get Wing
**GET** `/api/buildings/{buildingId}/wings/{id}`

Retrieves detailed wing information with floor layout.

### 4. Update Wing
**PUT** `/api/buildings/{buildingId}/wings/{id}`

Updates wing information with automatic unit count recalculation.

### 5. Delete Wing
**DELETE** `/api/buildings/{buildingId}/wings/{id}`

Deletes a wing. Only allowed if no units exist.

### 6. List Wings
**GET** `/api/buildings/{buildingId}/wings`

Retrieves wings with filtering and pagination.

#### Query Parameters
- `name` (string, optional): Filter by name
- `wingCode` (string, optional): Filter by wing code
- `wingType` (string, optional): Filter by wing type
- `isActive` (boolean, optional): Filter by status
- `minFloors` (integer, optional): Minimum floors
- `maxFloors` (integer, optional): Maximum floors
- Pagination parameters (same as buildings)

---

## Status Management

### Update Building Status
**PATCH** `/api/societies/{societyId}/buildings/{id}/status`

Activates or deactivates a building.

#### Request Body
```json
true
```

### Update Wing Status
**PATCH** `/api/buildings/{buildingId}/wings/{id}/status`

Activates or deactivates a wing.

---

## Business Rules

### Building Creation
1. Building names must be unique within a society
2. Total units automatically calculated from wings
3. Building floors updated based on wing configurations
4. Wings can be created during building creation

### Wing Management
1. Wing names must be unique within a building
2. Unit count automatically calculated: floors × units per floor
3. Ending floor calculated: starting floor + total floors - 1
4. Building totals updated when wings are modified

### Floor Numbering
- Ground Floor = 0
- 1st Floor = 1
- Floors can start from Ground (0) or 1st floor (1)
- Unit numbering format: `{WingCode}-{FloorNumber}{UnitNumber}`

### Deletion Rules
1. Buildings with wings or units cannot be deleted (use deactivation)
2. Wings with units cannot be deleted (use deactivation)
3. Cascade updates for building totals when wings are modified

### Unit Numbering Convention
- Format: `{WingCode}-{FloorNumber}{UnitNumber}`
- Examples: `A1-0101`, `B2-1205`, `C3-0304`
- Floor numbers are zero-padded (01, 02, etc.)
- Unit numbers are zero-padded (01, 02, etc.)

## Error Handling

### Common Error Codes
- **400 Bad Request**: Invalid input, duplicate names, deletion conflicts
- **401 Unauthorized**: Missing or invalid JWT token
- **403 Forbidden**: Insufficient permissions or society access
- **404 Not Found**: Building, wing, or society not found
- **500 Internal Server Error**: Unexpected server error

### Error Response Format
```json
{
    "success": false,
    "message": "Descriptive error message"
}
```

## Usage Examples

### Creating a Complete Building with Wings
```bash
curl -X POST "https://api.societymanagement.com/api/societies/society-uuid/buildings" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Skyline Tower",
    "totalFloors": 20,
    "buildingType": "Residential",
    "wings": [
      {
        "name": "Tower A",
        "wingCode": "A",
        "totalFloors": 20,
        "unitsPerFloor": 4,
        "startingFloor": 1
      },
      {
        "name": "Tower B",
        "wingCode": "B",
        "totalFloors": 20,
        "unitsPerFloor": 6,
        "startingFloor": 1
      }
    ]
  }'
```

### Getting Building Statistics
```bash
curl -X GET "https://api.societymanagement.com/api/societies/society-uuid/buildings/stats" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

### Bulk Wing Creation
```bash
curl -X POST "https://api.societymanagement.com/api/buildings/building-uuid/wings/bulk" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "wings": [
      {
        "name": "Phase 1 Block A",
        "wingCode": "P1A",
        "totalFloors": 15,
        "unitsPerFloor": 8
      },
      {
        "name": "Phase 1 Block B",
        "wingCode": "P1B",
        "totalFloors": 15,
        "unitsPerFloor": 8
      }
    ]
  }'
```

## Integration Points

### Society Integration
- All buildings are scoped to societies
- Building counts update society totals
- Society authorization enforced on all operations

### Unit Management Integration
- Wings define unit structure and numbering
- Floor plans support unit management
- Unit creation follows wing definitions

### Property Hierarchy
```
Society
 └── Buildings
      └── Wings
           └── Floors
                └── Units
                     └── Residents
```

## Performance Considerations

1. **Pagination**: All list endpoints support pagination with configurable limits
2. **Filtering**: Server-side filtering reduces data transfer
3. **Lazy Loading**: Related data loaded only when needed
4. **Caching**: Statistics and floor plans can be cached
5. **Bulk Operations**: Bulk wing creation reduces API calls

## Future Enhancements

- **3D Floor Plans**: Support for visual floor plan management
- **Unit Templates**: Predefined unit configurations
- **Construction Phases**: Timeline-based building development
- **Amenity Mapping**: Associate amenities with buildings/wings
- **Energy Management**: Track utilities per building/wing
- **Maintenance Scheduling**: Building-specific maintenance workflows