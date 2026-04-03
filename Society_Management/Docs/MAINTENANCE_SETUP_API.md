# Maintenance Setup API Documentation

## Overview
The Maintenance Setup API provides comprehensive billing configuration management for societies, supporting various charge cycles, due date configurations, and late fee rules. This system enables societies to configure monthly, quarterly, or yearly maintenance charges with flexible pricing models and automated billing capabilities.

## Base URL
```
/api/maintenance
```

## Authentication
All endpoints require JWT authentication and society-scoped authorization.

## Endpoints Summary

| Method | Endpoint | Description | Roles |
|--------|----------|-------------|--------|
| POST | `/societies/{societyId}/settings` | Create maintenance setting | Admin, Manager |
| GET | `/settings/{settingId}` | Get maintenance setting | Admin, Manager, User |
| PUT | `/settings/{settingId}` | Update maintenance setting | Admin, Manager |
| DELETE | `/settings/{settingId}` | Delete maintenance setting | Admin |
| GET | `/settings` | Search maintenance settings | Admin, Manager, User |
| GET | `/statistics` | Get maintenance statistics | Admin, Manager |
| POST | `/settings/{settingId}/calculate` | Calculate maintenance amount | Admin, Manager, User |
| GET | `/societies/{societyId}/active-settings` | Get active settings | Admin, Manager, User |
| PATCH | `/settings/{settingId}/activate` | Activate setting | Admin, Manager |
| PATCH | `/settings/{settingId}/deactivate` | Deactivate setting | Admin, Manager |
| GET | `/templates` | Get configuration templates | Admin, Manager |
| POST | `/validate` | Validate configuration | Admin, Manager |

---

## 1. Create Maintenance Setting

Creates a new maintenance billing configuration for a society.

### Request
```http
POST /api/maintenance/societies/{societyId}/settings
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "name": "Monthly Maintenance",
    "description": "Standard monthly maintenance charges for all units",
    "baseAmount": 2500.00,
    "chargeFrequency": "Monthly",
    "chargeType": "Fixed",
    "ratePerSqFt": null,
    "dueDay": 5,
    "gracePeriodDays": 7,
    "enableLateFee": true,
    "lateFeeType": "Fixed",
    "lateFeeAmount": 100.00,
    "lateFeePercentage": null,
    "maxLateFee": null,
    "applicableToUnits": "All",
    "autoGenerateBills": true,
    "billGenerationDay": 1
}
```

### Field Descriptions
- **name**: Unique name for the maintenance setting
- **description**: Optional description of the maintenance charges
- **baseAmount**: Base maintenance amount (required for Fixed and PerUnit types)
- **chargeFrequency**: `Monthly`, `Quarterly`, or `Yearly`
- **chargeType**: `Fixed`, `PerSqFt`, or `PerUnit`
- **ratePerSqFt**: Required when chargeType is `PerSqFt`
- **dueDay**: Day of month when payment is due (1-31)
- **gracePeriodDays**: Days after due date before late fee applies (0-30)
- **enableLateFee**: Whether to apply late fees
- **lateFeeType**: `Fixed` or `Percentage`
- **lateFeeAmount**: Fixed late fee amount (required for Fixed type)
- **lateFeePercentage**: Late fee percentage (required for Percentage type)
- **maxLateFee**: Maximum late fee cap for percentage type
- **applicableToUnits**: `All`, `Occupied`, or `Owner`
- **autoGenerateBills**: Whether to automatically generate bills
- **billGenerationDay**: Day of month to generate bills (1-31)

### Response
```json
{
    "success": true,
    "message": "Maintenance setting created successfully",
    "setting": {
        "settingId": "123e4567-e89b-12d3-a456-426614174000",
        "societyId": "789e0123-e89b-12d3-a456-426614174000",
        "name": "Monthly Maintenance",
        "description": "Standard monthly maintenance charges for all units",
        "baseAmount": 2500.00,
        "chargeFrequency": "Monthly",
        "chargeType": "Fixed",
        "ratePerSqFt": null,
        "dueDay": 5,
        "gracePeriodDays": 7,
        "enableLateFee": true,
        "lateFeeType": "Fixed",
        "lateFeeAmount": 100.00,
        "lateFeePercentage": null,
        "maxLateFee": null,
        "applicableToUnits": "All",
        "isActive": true,
        "autoGenerateBills": true,
        "billGenerationDay": 1,
        "createdAt": "2024-01-15T10:30:00Z",
        "updatedAt": null,
        "societyName": "Green Valley Society",
        "timeAgo": "Just now",
        "effectiveAmount": 2500.00,
        "nextDueDate": "05 Feb 2024",
        "applicableUnitsCount": 45,
        "statusDisplay": "Active • Auto-Bill • Late Fee"
    }
}
```

---

## 2. Get Maintenance Setting

Retrieves details of a specific maintenance setting.

### Request
```http
GET /api/maintenance/settings/{settingId}
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Maintenance setting retrieved successfully",
    "setting": {
        "settingId": "123e4567-e89b-12d3-a456-426614174000",
        "societyId": "789e0123-e89b-12d3-a456-426614174000",
        "name": "Quarterly Per SqFt Maintenance",
        "description": "Quarterly maintenance based on unit area",
        "baseAmount": 0.00,
        "chargeFrequency": "Quarterly",
        "chargeType": "PerSqFt",
        "ratePerSqFt": 15.00,
        "dueDay": 10,
        "gracePeriodDays": 15,
        "enableLateFee": true,
        "lateFeeType": "Percentage",
        "lateFeeAmount": null,
        "lateFeePercentage": 2.00,
        "maxLateFee": 500.00,
        "applicableToUnits": "Occupied",
        "isActive": true,
        "autoGenerateBills": true,
        "billGenerationDay": 1,
        "createdAt": "2024-01-15T10:30:00Z",
        "updatedAt": null,
        "societyName": "Green Valley Society",
        "timeAgo": "2 days ago",
        "effectiveAmount": 15.00,
        "nextDueDate": "10 Apr 2024",
        "applicableUnitsCount": 32,
        "statusDisplay": "Active • Auto-Bill • Late Fee"
    }
}
```

---

## 3. Update Maintenance Setting

Updates an existing maintenance setting.

### Request
```http
PUT /api/maintenance/settings/{settingId}
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "baseAmount": 2800.00,
    "lateFeeAmount": 150.00,
    "gracePeriodDays": 10,
    "isActive": true
}
```

### Response
```json
{
    "success": true,
    "message": "Maintenance setting updated successfully",
    "setting": {
        // Updated maintenance setting details
    }
}
```

---

## 4. Search Maintenance Settings

Searches and filters maintenance settings with pagination.

### Request
```http
GET /api/maintenance/settings?societyId={societyId}&chargeFrequency=Monthly&isActive=true&page=1&pageSize=20
Authorization: Bearer {token}
```

### Query Parameters
- `societyId` (optional): Society ID to filter by
- `name` (optional): Filter by setting name
- `chargeFrequency` (optional): Filter by frequency (Monthly/Quarterly/Yearly)
- `chargeType` (optional): Filter by type (Fixed/PerSqFt/PerUnit)
- `isActive` (optional): Filter by active status
- `enableLateFee` (optional): Filter by late fee enabled
- `minAmount` (optional): Filter by minimum amount
- `maxAmount` (optional): Filter by maximum amount
- `createdAfter` (optional): Filter by creation date (after)
- `createdBefore` (optional): Filter by creation date (before)
- `sortBy` (optional): Sort field (Name/BaseAmount/ChargeFrequency/DueDay/CreatedAt)
- `sortDescending` (optional): Sort order (default: true)
- `page` (optional): Page number (default: 1)
- `pageSize` (optional): Page size (default: 20, max: 100)

### Response
```json
{
    "success": true,
    "message": "Retrieved 12 maintenance settings",
    "settingsList": [
        {
            "settingId": "123e4567-e89b-12d3-a456-426614174000",
            "name": "Monthly Maintenance",
            "baseAmount": 2500.00,
            "chargeFrequency": "Monthly",
            "chargeType": "Fixed",
            "dueDay": 5,
            "enableLateFee": true,
            "lateFeeAmount": 100.00,
            "lateFeePercentage": null,
            "isActive": true,
            "autoGenerateBills": true,
            "createdAt": "2024-01-15T10:30:00Z",
            "timeAgo": "2 days ago",
            "statusDisplay": "Active • Auto-Bill • Late Fee",
            "applicableUnitsCount": 45
        }
    ],
    "totalRecords": 12,
    "page": 1,
    "pageSize": 20,
    "totalPages": 1
}
```

---

## 5. Calculate Maintenance Amount

Calculates maintenance amount for specific unit and setting.

### Request
```http
POST /api/maintenance/settings/{settingId}/calculate
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "settingId": "123e4567-e89b-12d3-a456-426614174000",
    "unitArea": 1200.00,
    "unitType": "Apartment",
    "calculationDate": "2024-02-01T00:00:00Z"
}
```

### Response
```json
{
    "success": true,
    "message": "Maintenance calculation completed successfully",
    "calculation": {
        "baseAmount": 2500.00,
        "calculatedAmount": 2500.00,
        "lateFeeAmount": null,
        "totalAmount": 2500.00,
        "dueDate": "2024-02-05T00:00:00Z",
        "lateFeeApplicableDate": "2024-02-12T00:00:00Z",
        "calculationBreakdown": "Base: ₹2,500.00",
        "isLateFeeApplicable": false
    }
}
```

### For Per SqFt Calculation
```json
{
    "success": true,
    "message": "Maintenance calculation completed successfully",
    "calculation": {
        "baseAmount": 0.00,
        "calculatedAmount": 18000.00,
        "lateFeeAmount": 360.00,
        "totalAmount": 18360.00,
        "dueDate": "2024-02-10T00:00:00Z",
        "lateFeeApplicableDate": "2024-02-25T00:00:00Z",
        "calculationBreakdown": "Base: ₹18,000.00 (15.00/sqft × 1200 sqft), Late Fee: ₹360.00",
        "isLateFeeApplicable": true
    }
}
```

---

## 6. Get Maintenance Statistics

Retrieves comprehensive maintenance statistics and analytics.

### Request
```http
GET /api/maintenance/statistics?societyId={societyId}
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Maintenance statistics retrieved successfully",
    "statistics": {
        "totalSettings": 8,
        "activeSettings": 6,
        "inactiveSettings": 2,
        "settingsWithLateFee": 5,
        "autoBillGenerationCount": 4,
        "totalMonthlyCharges": 12500.00,
        "averageMaintenanceAmount": 2083.33,
        "settingsByFrequency": {
            "Monthly": 4,
            "Quarterly": 2,
            "Yearly": 2
        },
        "settingsByType": {
            "Fixed": 5,
            "PerSqFt": 2,
            "PerUnit": 1
        },
        "chargesByFrequency": {
            "Monthly": 8000.00,
            "Quarterly": 15000.00,
            "Yearly": 25000.00
        },
        "recentSettings": [
            {
                "settingId": "123e4567-e89b-12d3-a456-426614174000",
                "name": "Monthly Maintenance",
                "baseAmount": 2500.00,
                "chargeFrequency": "Monthly",
                "chargeType": "Fixed",
                "dueDay": 5,
                "enableLateFee": true,
                "isActive": true,
                "createdAt": "2024-01-15T10:30:00Z",
                "timeAgo": "2 days ago",
                "statusDisplay": "Active • Auto-Bill • Late Fee",
                "applicableUnitsCount": 45
            }
        ],
        "highestCharges": [
            {
                "settingId": "456e7890-e89b-12d3-a456-426614174000",
                "name": "Annual Society Fund",
                "baseAmount": 15000.00,
                "chargeFrequency": "Yearly",
                "chargeType": "Fixed",
                "dueDay": 1,
                "enableLateFee": true,
                "isActive": true,
                "createdAt": "2024-01-10T08:00:00Z",
                "timeAgo": "1 week ago",
                "statusDisplay": "Active • Auto-Bill • Late Fee",
                "applicableUnitsCount": 50
            }
        ]
    }
}
```

---

## 7. Get Configuration Templates

Retrieves pre-configured maintenance setting templates.

### Request
```http
GET /api/maintenance/templates
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Maintenance templates retrieved successfully",
    "templates": [
        {
            "name": "Monthly Fixed Maintenance",
            "description": "Standard monthly fixed maintenance charges",
            "baseAmount": 2000.00,
            "chargeFrequency": "Monthly",
            "chargeType": "Fixed",
            "dueDay": 5,
            "gracePeriodDays": 7,
            "enableLateFee": true,
            "lateFeeType": "Fixed",
            "lateFeeAmount": 100.00,
            "applicableToUnits": "All"
        },
        {
            "name": "Quarterly Per SqFt Maintenance",
            "description": "Quarterly maintenance based on unit area",
            "baseAmount": 0.00,
            "chargeFrequency": "Quarterly",
            "chargeType": "PerSqFt",
            "ratePerSqFt": 15.00,
            "dueDay": 10,
            "gracePeriodDays": 15,
            "enableLateFee": true,
            "lateFeeType": "Percentage",
            "lateFeePercentage": 2.00,
            "maxLateFee": 500.00,
            "applicableToUnits": "Occupied"
        },
        {
            "name": "Annual Society Maintenance",
            "description": "Annual maintenance charges for society facilities",
            "baseAmount": 15000.00,
            "chargeFrequency": "Yearly",
            "chargeType": "Fixed",
            "dueDay": 1,
            "gracePeriodDays": 30,
            "enableLateFee": true,
            "lateFeeType": "Percentage",
            "lateFeePercentage": 1.50,
            "maxLateFee": 1000.00,
            "applicableToUnits": "Owner"
        }
    ]
}
```

---

## 8. Validate Configuration

Validates maintenance setting configuration before creation.

### Request
```http
POST /api/maintenance/validate
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "name": "High Value Maintenance",
    "baseAmount": 15000.00,
    "chargeFrequency": "Monthly",
    "chargeType": "Fixed",
    "dueDay": 30,
    "gracePeriodDays": 5,
    "enableLateFee": true,
    "lateFeeType": "Percentage",
    "lateFeePercentage": 8.00,
    "applicableToUnits": "All"
}
```

### Response
```json
{
    "success": true,
    "message": "Maintenance configuration validated successfully",
    "validation": {
        "isValid": true,
        "warnings": [
            "Base amount is quite high. Consider reviewing the amount.",
            "Late fee percentage is high. Consider reducing it to avoid resident complaints.",
            "Due day is set to end of month. This may cause issues in February."
        ],
        "suggestions": [
            "Consider setting due day to 28 or earlier for consistency.",
            "Consider reducing late fee percentage to 2-3% for better acceptance."
        ]
    }
}
```

---

## Error Responses

### Validation Error (400)
```json
{
    "success": false,
    "message": "Rate per square feet is required when charge type is PerSqFt",
    "errors": []
}
```

### Not Found (404)
```json
{
    "success": false,
    "message": "Maintenance setting not found",
    "errors": []
}
```

### Conflict (400)
```json
{
    "success": false,
    "message": "A maintenance setting with this name already exists",
    "errors": []
}
```

### Cannot Delete (400)
```json
{
    "success": false,
    "message": "Cannot delete maintenance setting. It has associated bills. Please deactivate instead.",
    "errors": []
}
```

---

## Business Rules

### Charge Types
1. **Fixed**: Fixed amount for all units
2. **PerSqFt**: Amount calculated based on unit area (ratePerSqFt × unitArea)
3. **PerUnit**: Fixed amount per unit (same as Fixed but conceptually different)

### Charge Frequencies
1. **Monthly**: Bills generated monthly, due on specified day each month
2. **Quarterly**: Bills generated quarterly, due on specified day every 3 months
3. **Yearly**: Bills generated annually, due on specified day each year

### Late Fee Types
1. **Fixed**: Fixed amount added as late fee
2. **Percentage**: Percentage of maintenance amount added as late fee
   - Supports maxLateFee cap to limit maximum late fee

### Applicability Rules
1. **All**: Applies to all units in the society
2. **Occupied**: Applies only to occupied units
3. **Owner**: Applies only to owner-occupied units

### Due Date Calculation
- Monthly: Next occurrence of dueDay in current/next month
- Quarterly: dueDay in the first month of each quarter
- Yearly: dueDay in January of each year
- Handles month-end dates gracefully (Feb 29/30/31 scenarios)

### Grace Period
- Late fees apply only after grace period expires
- Grace period starts from the due date
- Configurable from 0-30 days

---

## Integration Notes

### Unit Area Integration
For PerSqFt calculations, the system requires unit area information from the Unit entity.

### Bill Generation Integration
When autoGenerateBills is enabled, the system will automatically create bills based on the billGenerationDay setting.

### Society Scoping
All operations are automatically scoped to the user's society context for security.

### Audit Trail
All maintenance setting operations are logged with user information and timestamps for compliance and tracking.