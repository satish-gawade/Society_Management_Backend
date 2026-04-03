# Society Management API Documentation

## Overview
The Society Management API provides comprehensive functionality for creating, managing, and maintaining society information in the Society & Property Management system. This API enables SuperAdmin users to onboard new societies with complete details including registration information, address, contact details, and tax information.

## Authentication & Authorization
All endpoints require valid JWT authentication. Specific permission requirements are detailed below.

## Endpoints

### 1. Create Society
**POST** `/api/societies`

Creates a new society with comprehensive details for onboarding.

#### Authorization
- **Permission Required**: `CREATE_SOCIETY`
- **Roles**: SuperAdmin only

#### Request Body
```json
{
    "name": "Green Valley Society",
    "registrationNumber": "REG123456789",
    "address": "123 Main Street, Green Valley",
    "city": "Mumbai",
    "state": "Maharashtra",
    "pinCode": "400001",
    "country": "India",
    "contactEmail": "admin@greenvalley.com",
    "contactPhone": "+91-9876543210",
    "contactPersonName": "Rajesh Kumar",
    "contactPersonDesignation": "President",
    "gstNumber": "27AABCU9603R1ZM",
    "panNumber": "AABCU9603R",
    "tanNumber": "ABCD12345E",
    "totalBuildings": 5,
    "totalUnits": 120,
    "establishedDate": "2010-01-15T00:00:00Z",
    "description": "A well-maintained residential society with modern amenities"
}
```

#### Validation Rules
- **name**: Required, 2-200 characters
- **registrationNumber**: Optional, max 100 characters, must be unique
- **address**: Optional, max 500 characters
- **city**: Optional, max 100 characters
- **state**: Optional, max 100 characters
- **pinCode**: Optional, must be 6 digits
- **country**: Optional, max 100 characters, defaults to "India"
- **contactEmail**: Optional, must be valid email format
- **contactPhone**: Optional, must be valid phone number
- **contactPersonName**: Optional, max 100 characters
- **contactPersonDesignation**: Optional, max 100 characters
- **gstNumber**: Optional, must match GST format: `^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$`
- **panNumber**: Optional, must match PAN format: `^[A-Z]{5}[0-9]{4}[A-Z]{1}$`
- **tanNumber**: Optional, must match TAN format: `^[A-Z]{4}[0-9]{5}[A-Z]{1}$`
- **totalBuildings**: Optional, range 1-100
- **totalUnits**: Optional, range 1-10000
- **establishedDate**: Optional, valid date
- **description**: Optional, max 1000 characters

#### Response
**Success (201 Created)**
```json
{
    "success": true,
    "message": "Society created successfully",
    "society": {
        "societyId": "123e4567-e89b-12d3-a456-426614174000",
        "name": "Green Valley Society",
        "registrationNumber": "REG123456789",
        "address": "123 Main Street, Green Valley",
        "city": "Mumbai",
        "state": "Maharashtra",
        "pinCode": "400001",
        "country": "India",
        "contactEmail": "admin@greenvalley.com",
        "contactPhone": "+91-9876543210",
        "contactPersonName": "Rajesh Kumar",
        "contactPersonDesignation": "President",
        "gstNumber": "27AABCU9603R1ZM",
        "panNumber": "AABCU9603R",
        "tanNumber": "ABCD12345E",
        "totalBuildings": 5,
        "totalUnits": 120,
        "establishedDate": "2010-01-15T00:00:00Z",
        "description": "A well-maintained residential society with modern amenities",
        "isActive": true,
        "createdAt": "2024-01-20T10:30:00Z",
        "updatedAt": null,
        "formattedAddress": "123 Main Street, Green Valley, Mumbai, Maharashtra, 400001",
        "timeAgo": "Just now"
    }
}
```

**Error (400 Bad Request)**
```json
{
    "success": false,
    "message": "A society with this registration number already exists"
}
```

### 2. Get Society
**GET** `/api/societies/{id}`

Retrieves detailed information for a specific society.

#### Authorization
- **Permission Required**: `VIEW_SOCIETY`
- **Roles**: SuperAdmin, SocietyAdmin, Resident, Security

#### Parameters
- `id` (UUID): Society ID

#### Response
**Success (200 OK)**
```json
{
    "success": true,
    "message": "Society retrieved successfully",
    "society": {
        "societyId": "123e4567-e89b-12d3-a456-426614174000",
        "name": "Green Valley Society",
        // ... complete society details
    }
}
```

### 3. Update Society
**PUT** `/api/societies/{id}`

Updates society information. All fields are optional in the update request.

#### Authorization
- **Permission Required**: `UPDATE_SOCIETY`
- **Roles**: SuperAdmin only

#### Parameters
- `id` (UUID): Society ID

#### Request Body
```json
{
    "name": "Updated Green Valley Society",
    "contactEmail": "newemail@greenvalley.com",
    "totalUnits": 125,
    "description": "Updated description"
}
```

#### Response
**Success (200 OK)**
```json
{
    "success": true,
    "message": "Society updated successfully",
    "society": {
        // ... updated society details
    }
}
```

### 4. Delete Society
**DELETE** `/api/societies/{id}`

Deletes a society. Only allowed if the society has no associated users, buildings, or units.

#### Authorization
- **Permission Required**: `DELETE_SOCIETY`
- **Roles**: SuperAdmin only

#### Parameters
- `id` (UUID): Society ID

#### Response
**Success (200 OK)**
```json
{
    "success": true,
    "message": "Society deleted successfully"
}
```

**Error (400 Bad Request)**
```json
{
    "success": false,
    "message": "Cannot delete society. It has associated users, buildings, or units. Please deactivate instead."
}
```

### 5. List Societies
**GET** `/api/societies`

Retrieves societies with search, filtering, and pagination.

#### Authorization
- **Permission Required**: `VIEW_SOCIETY`
- **Roles**: SuperAdmin, SocietyAdmin, Resident, Security

#### Query Parameters
- `name` (string, optional): Filter by society name (partial match)
- `registrationNumber` (string, optional): Filter by registration number (partial match)
- `city` (string, optional): Filter by city (partial match)
- `state` (string, optional): Filter by state (partial match)
- `isActive` (boolean, optional): Filter by active status
- `createdAfter` (datetime, optional): Filter societies created after this date
- `createdBefore` (datetime, optional): Filter societies created before this date
- `page` (integer, default: 1): Page number
- `pageSize` (integer, default: 20, max: 100): Number of items per page
- `sortBy` (string, default: "CreatedAt"): Sort field (Name, RegistrationNumber, City, State, CreatedAt)
- `sortDescending` (boolean, default: true): Sort direction

#### Example Request
```
GET /api/societies?city=Mumbai&isActive=true&page=1&pageSize=10&sortBy=Name&sortDescending=false
```

#### Response
**Success (200 OK)**
```json
{
    "success": true,
    "message": "Retrieved 10 societies",
    "societies": [
        {
            "societyId": "123e4567-e89b-12d3-a456-426614174000",
            "name": "Green Valley Society",
            "registrationNumber": "REG123456789",
            "city": "Mumbai",
            "state": "Maharashtra",
            "contactEmail": "admin@greenvalley.com",
            "contactPhone": "+91-9876543210",
            "totalBuildings": 5,
            "totalUnits": 120,
            "isActive": true,
            "createdAt": "2024-01-20T10:30:00Z",
            "formattedAddress": "Mumbai, Maharashtra",
            "timeAgo": "2 days ago"
        }
        // ... more societies
    ],
    "page": 1,
    "pageSize": 10,
    "totalRecords": 25,
    "totalPages": 3
}
```

### 6. Society Statistics
**GET** `/api/societies/stats`

Retrieves comprehensive statistics about societies in the system.

#### Authorization
- **Permission Required**: `VIEW_REPORTS`
- **Roles**: SuperAdmin only

#### Response
**Success (200 OK)**
```json
{
    "totalSocieties": 150,
    "activeSocieties": 142,
    "inactiveSocieties": 8,
    "totalBuildings": 850,
    "totalUnits": 12500,
    "societiesByState": {
        "Maharashtra": 45,
        "Gujarat": 38,
        "Delhi": 25,
        "Karnataka": 22,
        "Rajasthan": 20
    },
    "societiesByCity": {
        "Mumbai": 25,
        "Pune": 20,
        "Delhi": 15,
        "Bangalore": 12,
        "Ahmedabad": 10
    },
    "recentSocieties": [
        {
            "societyId": "123e4567-e89b-12d3-a456-426614174000",
            "name": "Green Valley Society",
            // ... basic society details
        }
        // ... up to 5 recent societies
    ],
    "largestSocieties": [
        {
            "societyId": "456e7890-e12b-34d5-a678-901234567890",
            "name": "Mega Township",
            "totalUnits": 2500
            // ... basic society details
        }
        // ... up to 5 largest societies
    ]
}
```

### 7. Check Society Existence
**GET** `/api/societies/{id}/exists`

Checks if a society exists with the given ID.

#### Authorization
- **Permission Required**: `VIEW_SOCIETY`

#### Parameters
- `id` (UUID): Society ID

#### Response
**Success (200 OK)**
```json
true
```

### 8. Check Registration Number
**GET** `/api/societies/registration/{registrationNumber}/exists`

Checks if a registration number is already in use.

#### Authorization
- **Permission Required**: `VIEW_SOCIETY`

#### Parameters
- `registrationNumber` (string): Registration number to check

#### Response
**Success (200 OK)**
```json
false
```

### 9. Update Society Status
**PATCH** `/api/societies/{id}/status`

Activates or deactivates a society.

#### Authorization
- **Permission Required**: `UPDATE_SOCIETY`
- **Roles**: SuperAdmin only

#### Parameters
- `id` (UUID): Society ID

#### Request Body
```json
true
```

#### Response
**Success (200 OK)**
```json
{
    "success": true,
    "message": "Society updated successfully",
    "society": {
        // ... updated society with new status
    }
}
```

## Error Handling

### Common Error Codes
- **400 Bad Request**: Invalid input data or business logic violation
- **401 Unauthorized**: Missing or invalid JWT token
- **403 Forbidden**: Insufficient permissions
- **404 Not Found**: Society not found
- **500 Internal Server Error**: Unexpected server error

### Error Response Format
```json
{
    "success": false,
    "message": "Descriptive error message"
}
```

## Business Rules

### Society Creation
1. Society name must be unique across the system
2. Registration number must be unique if provided
3. Email addresses are stored in lowercase
4. Tax numbers (GST, PAN, TAN) are stored in uppercase
5. Default country is "India" if not specified
6. Society is created as active by default

### Society Deletion
1. Societies with associated users, buildings, or units cannot be deleted
2. Use deactivation instead of deletion for societies with data
3. Only SuperAdmin can delete societies

### Data Validation
1. All text fields are trimmed of whitespace
2. GST, PAN, and TAN numbers are validated against official formats
3. Pin codes must be exactly 6 digits
4. Email addresses must be valid format
5. Phone numbers are validated for format

## Integration Notes

### Permission Integration
- All endpoints integrate with the RBAC system
- Society-scoped permissions ensure data isolation
- SuperAdmin has access to all society operations

### Audit Trail
- All society creation, updates, and deletions are logged
- User information is captured for audit purposes
- Comprehensive logging for troubleshooting

### Future Enhancements
- Society admin user auto-creation during onboarding
- Document upload for registration certificates
- Integration with payment gateways for billing
- Automated society verification workflows

## Usage Examples

### Creating a Basic Society
```bash
curl -X POST "https://api.societymanagement.com/api/societies" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Sunset Apartments",
    "city": "Mumbai",
    "state": "Maharashtra",
    "contactEmail": "admin@sunset.com",
    "contactPhone": "+91-9876543210",
    "totalUnits": 50
  }'
```

### Searching Societies
```bash
curl -X GET "https://api.societymanagement.com/api/societies?city=Mumbai&isActive=true&page=1&pageSize=20" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

### Getting Society Statistics
```bash
curl -X GET "https://api.societymanagement.com/api/societies/stats" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```