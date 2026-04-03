# Unit Occupancy Management API Documentation

## Overview
The Unit Occupancy Management API provides comprehensive tracking and management of unit occupancy status changes. This API supports posting occupancy changes, tracking history, and monitoring occupancy patterns with detailed audit trails.

## Base URL
`/api/societies/{societyId}/units/{id}/occupancy`

## Authentication
All endpoints require JWT authentication. The API enforces society-based access control where users can only access units within their assigned society (except SuperAdmins).

## Authorization Roles
- **SuperAdmin**: Full access across all societies
- **SocietyAdmin**: Full CRUD access within their assigned society
- **Resident**: Read access to occupancy information within their society

## Occupancy Statuses

### Available Occupancy Statuses
- **Vacant**: Unit is vacant and available
- **OwnerOccupied**: Unit is occupied by the owner
- **TenantOccupied**: Unit is rented to a tenant
- **UnderMaintenance**: Unit is under maintenance or renovation

### Change Types
- **NewOccupancy**: First-time occupancy (from Vacant)
- **Vacancy**: Unit becomes vacant
- **OwnerChange**: Change in ownership
- **TenantChange**: Change in tenancy
- **StatusChange**: General status change

## Endpoints

### 1. Post Occupancy Change
Records a new occupancy change for a unit.

**Endpoint:** `POST /api/societies/{societyId}/units/{id}/occupancy`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "occupancyStatus": "TenantOccupied",
  "newOwnerId": null,
  "newTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "occupiedSince": "2024-01-15T10:00:00Z",
  "monthlyRent": 25000.0,
  "changeType": "TenantChange",
  "changeReason": "New tenant moved in",
  "notes": "Tenant signed 2-year lease agreement",
  "sendNotification": true
}
```

#### Response
```json
{
  "success": true,
  "message": "Occupancy status changed from Vacant to TenantOccupied",
  "unit": {
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "occupancyStatus": "TenantOccupied",
    "currentTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "currentTenantName": "John Tenant",
    "monthlyRent": 25000.0,
    "occupiedSince": "2024-01-15T10:00:00Z",
    "updatedAt": "2024-01-21T14:30:00Z"
  },
  "historyEntry": {
    "occupancyHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitNumber": "A101",
    "previousOccupancyStatus": "Vacant",
    "newOccupancyStatus": "TenantOccupied",
    "changeType": "TenantChange",
    "newTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "newTenantName": "John Tenant",
    "newMonthlyRent": 25000.0,
    "changeReason": "New tenant moved in",
    "notes": "Tenant signed 2-year lease agreement",
    "changeDate": "2024-01-15T10:00:00Z",
    "changedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "changedByName": "Admin User",
    "timeAgo": "Just now"
  }
}
```

### 2. Get Occupancy History
Retrieves occupancy change history with filtering and pagination.

**Endpoint:** `GET /api/societies/{societyId}/units/occupancy-history`  
**Authorization:** SocietyScope required

#### Query Parameters
- `unitId` (guid): Filter by specific unit ID
- `userId` (guid): Filter by user involvement (as owner or tenant)
- `occupancyStatus` (string): Filter by target occupancy status
- `changeType` (string): Filter by change type
- `fromDate` (datetime): Filter changes from this date
- `toDate` (datetime): Filter changes until this date
- `changedBy` (guid): Filter by user who made the change
- `page` (integer): Page number (default: 1)
- `pageSize` (integer): Items per page (default: 20, max: 100)
- `sortBy` (string): Sort field ("ChangeDate", "ChangeType", "OccupancyStatus", "Unit")
- `sortDescending` (boolean): Sort order (default: true)

#### Example Request
```
GET /api/societies/3fa85f64-5717-4562-b3fc-2c963f66afa6/units/occupancy-history?changeType=TenantChange&fromDate=2024-01-01T00:00:00Z&page=1&pageSize=20&sortBy=ChangeDate&sortDescending=true
```

#### Response
```json
{
  "success": true,
  "message": "Retrieved 15 occupancy history records",
  "history": [
    {
      "occupancyHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "A101",
      "previousOccupancyStatus": "Vacant",
      "newOccupancyStatus": "TenantOccupied",
      "changeType": "TenantChange",
      "previousTenantId": null,
      "previousTenantName": null,
      "newTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "newTenantName": "John Tenant",
      "previousMonthlyRent": null,
      "newMonthlyRent": 25000.0,
      "changeReason": "New tenant moved in",
      "notes": "Tenant signed 2-year lease agreement",
      "changeDate": "2024-01-15T10:00:00Z",
      "changedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "changedByName": "Admin User",
      "timeAgo": "6 days ago"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalRecords": 15,
  "totalPages": 1
}
```

### 3. Get Occupancy Statistics
Provides comprehensive statistics about occupancy changes.

**Endpoint:** `GET /api/societies/{societyId}/units/occupancy-stats`  
**Authorization:** SocietyScope required

#### Query Parameters
- `buildingId` (guid): Filter statistics by building
- `wingId` (guid): Filter statistics by wing

#### Response
```json
{
  "totalOccupancyChanges": 150,
  "changesByType": {
    "NewOccupancy": 45,
    "TenantChange": 38,
    "OwnerChange": 22,
    "Vacancy": 28,
    "StatusChange": 17
  },
  "changesByStatus": {
    "TenantOccupied": 65,
    "OwnerOccupied": 40,
    "Vacant": 35,
    "UnderMaintenance": 10
  },
  "changesThisMonth": {
    "TenantChange": 5,
    "NewOccupancy": 3,
    "Vacancy": 2
  },
  "changesThisYear": {
    "TenantChange": 25,
    "NewOccupancy": 18,
    "OwnerChange": 12,
    "Vacancy": 15,
    "StatusChange": 8
  },
  "averageRentChange": 1500.0,
  "unitsWithOwnerChanges": 22,
  "unitsWithTenantChanges": 38,
  "unitsVacatedThisMonth": 2,
  "unitsOccupiedThisMonth": 8,
  "recentChanges": [
    {
      "occupancyHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "B205",
      "changeType": "TenantChange",
      "newOccupancyStatus": "TenantOccupied",
      "changeDate": "2024-01-21T09:30:00Z",
      "timeAgo": "Just now"
    }
  ]
}
```

### 4. Get Available Occupancy Statuses
Retrieves all available occupancy statuses with their requirements.

**Endpoint:** `GET /api/societies/{societyId}/units/occupancy-statuses`  
**Authorization:** SocietyScope required

#### Response
```json
[
  {
    "status": "Vacant",
    "description": "Unit is vacant and available",
    "requiresOwner": false,
    "requiresTenant": false,
    "allowsRent": false
  },
  {
    "status": "OwnerOccupied",
    "description": "Unit is occupied by the owner",
    "requiresOwner": true,
    "requiresTenant": false,
    "allowsRent": false
  },
  {
    "status": "TenantOccupied",
    "description": "Unit is rented to a tenant",
    "requiresOwner": false,
    "requiresTenant": true,
    "allowsRent": true
  },
  {
    "status": "UnderMaintenance",
    "description": "Unit is under maintenance or renovation",
    "requiresOwner": false,
    "requiresTenant": false,
    "allowsRent": false
  }
]
```

### 5. Validate Occupancy Change
Validates an occupancy change before submission.

**Endpoint:** `POST /api/societies/{societyId}/units/{id}/occupancy/validate`  
**Authorization:** SocietyScope required  
**Content-Type:** `application/json`

#### Request Body
```json
{
  "occupancyStatus": "TenantOccupied",
  "newTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "monthlyRent": 25000.0
}
```

#### Response
```json
{
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "newOccupancyStatus": "TenantOccupied",
  "newTenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "validationErrors": [],
  "warnings": [
    "Occupancy status will change from Vacant to TenantOccupied"
  ],
  "isValid": true
}
```

## Unit-Specific Endpoints

### Get Unit Occupancy History
Retrieves occupancy history for a specific unit.

**Endpoint:** `GET /api/societies/{societyId}/units/{id}/occupancy-history`  
**Authorization:** SocietyScope required

#### Response
```json
{
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "unitNumber": "A101",
  "occupancyHistory": [
    {
      "occupancyHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "previousOccupancyStatus": "Vacant",
      "newOccupancyStatus": "OwnerOccupied",
      "changeType": "NewOccupancy",
      "newOwnerName": "John Owner",
      "changeDate": "2023-12-01T10:00:00Z",
      "changeReason": "Unit purchase completed",
      "durationDays": 45
    },
    {
      "occupancyHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "previousOccupancyStatus": "OwnerOccupied",
      "newOccupancyStatus": "TenantOccupied",
      "changeType": "TenantChange",
      "newTenantName": "Jane Tenant",
      "changeDate": "2024-01-15T10:00:00Z",
      "changeReason": "Owner decided to rent out",
      "newMonthlyRent": 25000.0,
      "durationDays": 6
    }
  ]
}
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
- `201 Created`: Occupancy change recorded successfully
- `400 Bad Request`: Invalid request data or business rule violation
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Unit not found
- `500 Internal Server Error`: Unexpected server error

## Business Rules

### Occupancy Change Rules
- **Vacant → Any Status**: Requires appropriate owner or tenant assignment
- **Any Status → Vacant**: Clears tenant assignment and monthly rent
- **OwnerOccupied**: Requires valid owner ID, clears tenant
- **TenantOccupied**: Requires valid tenant ID and positive monthly rent
- **UnderMaintenance**: Clears tenant assignment but preserves owner

### Validation Rules
- Owner and tenant must belong to the same society as the unit
- Monthly rent required for TenantOccupied status
- Cannot assign same user as both owner and tenant
- Change reason is recommended but not required

### Audit Trail Rules
- All occupancy changes are logged with full history
- Previous and new values are preserved
- Change initiator is tracked for accountability
- Timestamps are recorded in UTC

### Data Integrity Rules
- Occupancy history entries are immutable once created
- Unit status and history must remain consistent
- Referential integrity maintained for all user assignments

## Usage Examples

### Complete Occupancy Lifecycle

1. **New Unit Occupancy (Owner)**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/occupancy" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "occupancyStatus": "OwnerOccupied",
    "newOwnerId": "owner-user-id",
    "occupiedSince": "2024-01-15T10:00:00Z",
    "changeReason": "Unit purchase completed"
  }'
```

2. **Change to Rental (Owner → Tenant)**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/occupancy" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "occupancyStatus": "TenantOccupied",
    "newTenantId": "tenant-user-id",
    "monthlyRent": 25000.0,
    "occupiedSince": "2024-02-01T10:00:00Z",
    "changeReason": "Owner decided to rent out",
    "notes": "2-year lease agreement signed"
  }'
```

3. **Tenant Change**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/occupancy" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "occupancyStatus": "TenantOccupied",
    "newTenantId": "new-tenant-user-id",
    "monthlyRent": 28000.0,
    "changeReason": "Previous tenant moved out"
  }'
```

4. **Unit Becomes Vacant**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/occupancy" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "occupancyStatus": "Vacant",
    "changeReason": "Tenant lease expired"
  }'
```

5. **Under Maintenance**
```bash
curl -X POST "/api/societies/society-id/units/unit-id/occupancy" \
  -H "Authorization: Bearer your-jwt-token" \
  -H "Content-Type: application/json" \
  -d '{
    "occupancyStatus": "UnderMaintenance",
    "changeReason": "Renovation work started",
    "notes": "Expected completion: 2 weeks"
  }'
```

### Analytics and Reporting

1. **Get Society Occupancy Statistics**
```bash
curl -X GET "/api/societies/society-id/units/occupancy-stats" \
  -H "Authorization: Bearer your-jwt-token"
```

2. **Get Building-Specific History**
```bash
curl -X GET "/api/societies/society-id/units/occupancy-history?buildingId=building-id&fromDate=2024-01-01" \
  -H "Authorization: Bearer your-jwt-token"
```

3. **Get User Involvement History**
```bash
curl -X GET "/api/societies/society-id/units/occupancy-history?userId=user-id&page=1&pageSize=10" \
  -H "Authorization: Bearer your-jwt-token"
```

## Integration Notes

### Database Schema
- `UnitOccupancyHistory` table stores complete audit trail
- Foreign key relationships to `Unit`, `User` entities
- Immutable history records for data integrity

### Performance Considerations
- Indexed queries on `UnitId`, `ChangeDate`, and `ChangeType`
- Pagination support for large datasets
- Efficient filtering with parameterized queries

### Notification Integration
- Optional notification sending on occupancy changes
- Customizable notification content based on change type
- Integration points for SMS, email, or push notifications

### External System Integration
- APIs designed for integration with property management systems
- Webhook support for real-time occupancy updates
- Export capabilities for reporting and analytics platforms

This comprehensive occupancy management system provides complete lifecycle tracking of unit occupancy changes with robust audit trails, validation, and reporting capabilities.