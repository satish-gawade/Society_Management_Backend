# Bulk Property Import API Documentation

## Overview
The Bulk Property Import API provides comprehensive CSV-based importing capabilities for property structure data including buildings, wings, and units. This API supports bulk initial data loading for new societies with validation, error handling, and detailed import history tracking.

## Base URL
`/api/societies/{societyId}/property-import`

## Authentication
All endpoints require JWT authentication. The API enforces society-based access control where users can only import properties for their assigned society (except SuperAdmins).

## Authorization Roles
- **SuperAdmin**: Can import properties for any society and access global import history
- **SocietyAdmin**: Can import properties for their assigned society
- **Resident**: Read-only access to import history within their society

## CSV File Structure

### Required Headers
The CSV file must contain the following headers (case-sensitive):

```csv
BuildingName,BuildingCode,BuildingDescription,BuildingAddress,BuildingFloors,WingName,WingCode,WingDescription,UnitNumber,Floor,UnitType,CarpetArea,BuiltUpArea,Bedrooms,Bathrooms,HasBalcony,HasParking,OccupancyStatus,MonthlyRent,OwnerMobile,OwnerEmail,TenantMobile,TenantEmail,Description,IsActive
```

### Field Descriptions
- **BuildingName** *(Required)*: Name of the building (e.g., "Tower A")
- **BuildingCode** *(Optional)*: Short code for the building (e.g., "TRA")
- **BuildingDescription** *(Optional)*: Detailed description of the building
- **BuildingAddress** *(Optional)*: Physical address of the building
- **BuildingFloors** *(Optional)*: Total number of floors in the building
- **WingName** *(Optional)*: Name of the wing (e.g., "Wing A")
- **WingCode** *(Optional)*: Short code for the wing (e.g., "WA")
- **WingDescription** *(Optional)*: Description of the wing
- **UnitNumber** *(Required)*: Unique unit identifier (e.g., "A101")
- **Floor** *(Required)*: Floor number (0 for ground floor)
- **UnitType** *(Optional)*: Type of unit (e.g., "1BHK", "2BHK", "3BHK", "Studio")
- **CarpetArea** *(Optional)*: Carpet area in square feet
- **BuiltUpArea** *(Optional)*: Built-up area in square feet
- **Bedrooms** *(Optional)*: Number of bedrooms
- **Bathrooms** *(Optional)*: Number of bathrooms
- **HasBalcony** *(Optional)*: "Yes" or "No"
- **HasParking** *(Optional)*: "Yes" or "No"
- **OccupancyStatus** *(Optional)*: "Vacant", "OwnerOccupied", "TenantOccupied", "UnderMaintenance"
- **MonthlyRent** *(Optional)*: Monthly rent amount (for tenant-occupied units)
- **OwnerMobile** *(Optional)*: Owner's mobile number
- **OwnerEmail** *(Optional)*: Owner's email address
- **TenantMobile** *(Optional)*: Tenant's mobile number
- **TenantEmail** *(Optional)*: Tenant's email address
- **Description** *(Optional)*: Unit description
- **IsActive** *(Optional)*: "Yes" or "No" (defaults to "Yes")

### Sample CSV Content
```csv
BuildingName,BuildingCode,BuildingDescription,BuildingAddress,BuildingFloors,WingName,WingCode,WingDescription,UnitNumber,Floor,UnitType,CarpetArea,BuiltUpArea,Bedrooms,Bathrooms,HasBalcony,HasParking,OccupancyStatus,MonthlyRent,OwnerMobile,OwnerEmail,TenantMobile,TenantEmail,Description,IsActive
Tower A,TRA,Main residential tower,Building Address,5,Wing A,WGA,Wing A description,A101,1,2BHK,850.5,1050.0,2,2,Yes,Yes,Vacant,,9876543210,owner@example.com,,,Modern 2BHK unit,Yes
Tower A,TRA,Main residential tower,Building Address,5,Wing A,WGA,Wing A description,A102,1,2BHK,850.5,1050.0,2,2,Yes,Yes,TenantOccupied,25000,9876543211,owner2@example.com,9876543212,tenant@example.com,Modern 2BHK unit,Yes
Tower B,TRB,Secondary tower,Building Address 2,7,Wing B,WGB,Wing B description,B201,2,3BHK,1200.0,1450.0,3,3,Yes,Yes,OwnerOccupied,,9876543213,owner3@example.com,,,Spacious 3BHK unit,Yes
```

## Endpoints

### 1. Import Properties from CSV
Imports property structure data from a CSV file.

**Endpoint:** `POST /api/societies/{societyId}/property-import/import`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `multipart/form-data`  
**File Size Limit:** 50MB

#### Form Parameters
- `CsvFile` (file): The CSV file to import
- `SkipDuplicates` (boolean): Skip units that already exist (default: true)
- `UpdateExisting` (boolean): Update existing units with new data (default: false)
- `ValidateOnly` (boolean): Only validate without importing (default: false)
- `Notes` (string): Optional notes about the import

#### Response
```json
{
  "success": true,
  "message": "Property import completed",
  "importHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "totalRecords": 100,
  "processedRecords": 95,
  "successfulImports": 90,
  "warnings": 3,
  "errors": 5,
  "skipped": 2,
  "stats": {
    "buildingsCreated": 2,
    "buildingsUpdated": 0,
    "wingsCreated": 4,
    "wingsUpdated": 0,
    "unitsCreated": 90,
    "unitsUpdated": 0,
    "duplicatesFound": 2,
    "validationFailures": 5,
    "processingTime": "00:00:45.123",
    "errorsByType": {
      "Invalid unit number": 3,
      "Missing building name": 2
    },
    "unitsByType": {
      "1BHK": 20,
      "2BHK": 50,
      "3BHK": 20
    },
    "unitsByFloor": {
      "1": 25,
      "2": 25,
      "3": 25,
      "4": 15
    }
  },
  "results": [
    {
      "buildingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "buildingName": "Tower A",
      "wingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "wingName": "Wing A",
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitNumber": "A101",
      "floor": 1,
      "unitType": "2BHK",
      "carpetArea": 850.5,
      "builtUpArea": 1050.0,
      "importStatus": "Success",
      "messages": ["Unit created successfully"]
    }
  ],
  "validationErrors": [],
  "csvDownloadUrl": "import-results/3fa85f64-5717-4562-b3fc-2c963f66afa6.csv"
}
```

### 2. Validate CSV File
Validates a CSV file without performing the import.

**Endpoint:** `POST /api/societies/{societyId}/property-import/validate`  
**Authorization:** SocietyAdmin required  
**Content-Type:** `multipart/form-data`

#### Form Parameters
- `csvFile` (file): The CSV file to validate

#### Response
```json
{
  "success": true,
  "message": "Validation completed",
  "totalRecords": 100,
  "processedRecords": 100,
  "successfulImports": 0,
  "warnings": 5,
  "errors": 8,
  "skipped": 0,
  "results": [
    {
      "unitNumber": "A101",
      "buildingName": "Tower A",
      "importStatus": "Valid",
      "messages": ["Record is valid"]
    },
    {
      "unitNumber": "A102",
      "buildingName": "Tower A",
      "importStatus": "Invalid",
      "messages": ["Floor cannot be negative", "Invalid occupancy status"]
    }
  ],
  "validationErrors": [
    "Line 3: Floor cannot be negative",
    "Line 5: Invalid occupancy status"
  ]
}
```

### 3. Download Import Template
Downloads a CSV template with sample data.

**Endpoint:** `GET /api/societies/{societyId}/property-import/template`  
**Authorization:** SocietyScope required

#### Response
Returns a CSV file download with headers and sample data.

**Content-Type:** `text/csv`  
**Filename:** `PropertyImportTemplate_YYYYMMDD.csv`

### 4. Get Import History
Retrieves import history for a society with filtering and pagination.

**Endpoint:** `GET /api/societies/{societyId}/property-import/history`  
**Authorization:** SocietyScope required

#### Query Parameters
- `fromDate` (datetime): Filter imports from this date
- `toDate` (datetime): Filter imports until this date
- `importStatus` (string): Filter by status ("PROCESSING", "COMPLETED", "FAILED")
- `importedBy` (guid): Filter by user who performed the import
- `page` (integer): Page number (default: 1)
- `pageSize` (integer): Items per page (default: 20, max: 100)
- `sortBy` (string): Sort field ("ImportDate", "Society", "Status", "TotalRecords")
- `sortDescending` (boolean): Sort order (default: true)

#### Response
```json
{
  "success": true,
  "message": "Retrieved 5 import history records",
  "importHistory": [
    {
      "importHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "societyName": "Green Valley Society",
      "fileName": "property_data.csv",
      "totalRecords": 100,
      "successfulImports": 95,
      "warnings": 3,
      "errors": 2,
      "skipped": 0,
      "status": "COMPLETED",
      "importDate": "2024-01-21T10:30:00Z",
      "importedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "importedByName": "Admin User",
      "notes": "Initial property data load",
      "processingTime": "00:02:15.456",
      "timeAgo": "2 hours ago"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalRecords": 5,
  "totalPages": 1
}
```

### 5. Get Import History Detail
Retrieves detailed information about a specific import.

**Endpoint:** `GET /api/societies/{societyId}/property-import/history/{importHistoryId}`  
**Authorization:** SocietyScope required

#### Response
```json
{
  "importHistoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "societyName": "Green Valley Society",
  "fileName": "property_data.csv",
  "totalRecords": 100,
  "successfulImports": 95,
  "warnings": 3,
  "errors": 2,
  "skipped": 0,
  "status": "COMPLETED",
  "importDate": "2024-01-21T10:30:00Z",
  "importedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "importedByName": "Admin User",
  "notes": "Initial property data load",
  "processingTime": "00:02:15.456",
  "timeAgo": "2 hours ago"
}
```

### 6. Download Import Results
Downloads the detailed results of an import as a CSV file.

**Endpoint:** `GET /api/societies/{societyId}/property-import/history/{importHistoryId}/download`  
**Authorization:** SocietyScope required

#### Response
Returns a CSV file download with detailed import results.

**Content-Type:** `text/csv`  
**Filename:** `PropertyImportResult_{importHistoryId}_YYYYMMDD.csv`

### 7. Get Import Statistics
Retrieves aggregated statistics for property imports.

**Endpoint:** `GET /api/societies/{societyId}/property-import/stats`  
**Authorization:** SocietyScope required

#### Query Parameters
- `fromDate` (datetime): Include imports from this date
- `toDate` (datetime): Include imports until this date

#### Response
```json
{
  "buildingsCreated": 15,
  "buildingsUpdated": 2,
  "wingsCreated": 30,
  "wingsUpdated": 1,
  "unitsCreated": 500,
  "unitsUpdated": 25,
  "duplicatesFound": 10,
  "validationFailures": 15,
  "processingTime": "00:15:30.789",
  "errorsByType": {
    "Invalid unit number": 8,
    "Missing building name": 4,
    "Invalid floor number": 3
  },
  "unitsByType": {
    "1BHK": 150,
    "2BHK": 250,
    "3BHK": 100
  },
  "unitsByFloor": {
    "0": 50,
    "1": 100,
    "2": 100,
    "3": 100,
    "4": 75,
    "5": 75
  }
}
```

## Admin Endpoints (SuperAdmin Only)

### Get Global Import History
Retrieves import history across all societies.

**Endpoint:** `GET /api/admin/property-import/history`  
**Authorization:** SuperAdmin required

#### Response
Similar to society-specific import history but includes data from all societies.

### Download Global Template
Downloads a global import template.

**Endpoint:** `GET /api/admin/property-import/template`  
**Authorization:** SuperAdmin required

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
- `400 Bad Request`: Invalid request data or validation errors
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Resource not found
- `413 Payload Too Large`: File size exceeds limit
- `422 Unprocessable Entity`: CSV format errors
- `500 Internal Server Error`: Unexpected server error

## Business Rules

### Import Processing Rules
- **Buildings**: Created if they don't exist, matched by name or building code
- **Wings**: Created if they don't exist within the building, matched by name or wing code
- **Units**: Must have unique unit numbers within a society
- **Duplicate Handling**: Controlled by `SkipDuplicates` and `UpdateExisting` flags
- **Validation**: All records are validated before any import begins

### Data Validation Rules
- **Required Fields**: BuildingName, UnitNumber, Floor
- **Unique Constraints**: Unit numbers must be unique within a society
- **Data Types**: Numeric fields must contain valid numbers
- **Boolean Fields**: Must be "Yes" or "No" (case-insensitive)
- **Mobile Numbers**: Must be at least 10 digits
- **Email Addresses**: Must be valid email format
- **Floor Numbers**: Cannot be negative
- **Area Values**: Must be positive numbers
- **Occupancy Status**: Must be one of the predefined values

### Import Limitations
- **File Size**: Maximum 50MB per CSV file
- **Record Limit**: No specific limit, but large files may timeout
- **Concurrent Imports**: One import per society at a time
- **File Format**: Only CSV files are supported
- **Character Encoding**: UTF-8 recommended

## Usage Examples

### Complete Import Workflow

1. **Download Template**
```bash
curl -X GET "/api/societies/society-id/property-import/template" \
  -H "Authorization: Bearer your-jwt-token" \
  -o property_template.csv
```

2. **Validate CSV File**
```bash
curl -X POST "/api/societies/society-id/property-import/validate" \
  -H "Authorization: Bearer your-jwt-token" \
  -F "csvFile=@property_data.csv"
```

3. **Import Properties**
```bash
curl -X POST "/api/societies/society-id/property-import/import" \
  -H "Authorization: Bearer your-jwt-token" \
  -F "CsvFile=@property_data.csv" \
  -F "SkipDuplicates=true" \
  -F "UpdateExisting=false" \
  -F "Notes=Initial property data load"
```

4. **Check Import Status**
```bash
curl -X GET "/api/societies/society-id/property-import/history" \
  -H "Authorization: Bearer your-jwt-token"
```

5. **Download Results**
```bash
curl -X GET "/api/societies/society-id/property-import/history/import-id/download" \
  -H "Authorization: Bearer your-jwt-token" \
  -o import_results.csv
```

### Validation-Only Import
```bash
curl -X POST "/api/societies/society-id/property-import/import" \
  -H "Authorization: Bearer your-jwt-token" \
  -F "CsvFile=@property_data.csv" \
  -F "ValidateOnly=true"
```

### Update Existing Properties
```bash
curl -X POST "/api/societies/society-id/property-import/import" \
  -H "Authorization: Bearer your-jwt-token" \
  -F "CsvFile=@property_updates.csv" \
  -F "SkipDuplicates=false" \
  -F "UpdateExisting=true"
```

## Integration Notes

### CSV File Preparation
- Use the provided template as a starting point
- Ensure all required fields are populated
- Use consistent naming conventions
- Validate data before uploading

### Error Handling
- Check validation results before importing
- Review error messages for specific issues
- Use the detailed results CSV for debugging

### Performance Considerations
- Large files may take longer to process
- Consider breaking very large datasets into smaller batches
- Monitor import progress through the history endpoints

### Data Migration Best Practices
- **Start with Template**: Always use the provided CSV template
- **Validate First**: Use validation endpoint before actual import
- **Backup Data**: Ensure you have backups before large imports
- **Incremental Import**: Consider importing in phases (buildings → wings → units)
- **Test Environment**: Test imports in a development environment first

This comprehensive bulk import system enables efficient initial data loading and ongoing property management for society management systems.