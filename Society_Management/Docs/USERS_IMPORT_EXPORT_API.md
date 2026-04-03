# Users Import/Export API

This document describes the Users Import/Export APIs that enable bulk CSV import/export of users mapped to units for faster onboarding and data management.

## Endpoints Overview

| Method | Endpoint | Description | Authorization |
|--------|----------|-------------|---------------|
| GET | `/users/import/template` | Download CSV template | AdminRoles |
| POST | `/users/import/validate` | Validate CSV structure | AdminRoles |
| POST | `/users/import` | Import users from CSV | AdminRoles |
| GET | `/users/import/{importId}/progress` | Track import progress | AdminRoles |
| POST | `/users/export` | Export users to CSV | AdminRoles |
| POST | `/users/export/preview` | Preview export statistics | AdminRoles |

## Authentication & Authorization

### Required Authorization
- **AdminRoles**: `SuperAdmin`, `SocietyAdmin` roles required for all endpoints

### Society Scoping
- **SuperAdmin**: Can import/export users across all societies
- **SocietyAdmin**: Can only import/export users within their own society
- All operations automatically enforce society scoping based on user's role

## CSV File Structure

### Required Columns
- **FullName** (Required): Full name of the user
- **Mobile** (Required): Mobile number (unique identifier)

### Optional Columns
- **Email**: Email address
- **BuildingName**: Name of the building (for unit mapping)
- **WingName**: Name of the wing (for unit mapping)
- **FlatNumber**: Flat/Unit number
- **Floor**: Floor number
- **Status**: User status (Active, Inactive, Suspended)
- **Roles**: Comma-separated role names
- **Username**: Username for credential login
- **Notes**: Additional notes

### Sample CSV Content
```csv
FullName,Mobile,Email,BuildingName,WingName,FlatNumber,Floor,Status,Roles,Username,Notes
John Doe,9876543210,john.doe@email.com,Tower A,East Wing,101,1,Active,Resident,john.doe,Primary resident
Jane Smith,9876543211,jane.smith@email.com,Tower B,West Wing,202,2,Active,Resident,,
Admin User,9876543212,admin@society.com,,,,,Active,"SocietyAdmin, Resident",admin.user,Society Administrator
```

## API Endpoints

### 1. Get Import Template

**GET** `/users/import/template`

Download a CSV template file with sample data and proper structure for user import.

#### Request

No parameters required.

#### Response

**Success Response (200 OK):**
- Returns CSV file download with filename: `user_import_template.csv`
- Content-Type: `text/csv`

#### Response Headers
```
Content-Type: text/csv
Content-Disposition: attachment; filename="user_import_template.csv"
```

### 2. Validate CSV File Structure

**POST** `/users/import/validate`

Validate the structure of an uploaded CSV file before performing the actual import.

#### Request

**Form Data:**
- `csvFile` (IFormFile, required): CSV file to validate

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "message": "CSV file structure is valid",
  "fileName": "users.csv",
  "fileSize": 2048
}
```

**Invalid Structure (200 OK):**
```json
{
  "success": false,
  "message": "CSV file structure is invalid. Please check the required columns.",
  "fileName": "users.csv",
  "fileSize": 2048
}
```

### 3. Import Users from CSV

**POST** `/users/import`

Bulk import users from CSV file with unit mapping and role assignment.

#### Request

**Form Data:**
- `SocietyId` (Guid, required): Target society ID
- `CsvFile` (IFormFile, required): CSV file containing user data
- `UpdateExistingUsers` (bool, optional): Whether to update existing users, default: false
- `SendWelcomeNotifications` (bool, optional): Send welcome notifications, default: true
- `AssignDefaultRole` (bool, optional): Assign default resident role, default: true

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "message": "Import completed. 15 users imported successfully, 2 failed.",
  "totalRecords": 17,
  "successfulImports": 15,
  "failedImports": 2,
  "updatedUsers": 3,
  "importId": "123e4567-e89b-12d3-a456-426614174000",
  "importedUsers": [
    {
      "rowNumber": 2,
      "userId": "987fcdeb-51a2-43d7-b789-123456789000",
      "fullName": "John Doe",
      "mobile": "9876543210",
      "email": "john.doe@email.com",
      "flatNumber": "101",
      "isUpdate": false,
      "assignedRoles": ["Resident"]
    }
  ],
  "errors": [
    {
      "rowNumber": 5,
      "fieldName": "Mobile",
      "fieldValue": "123",
      "errorMessage": "Mobile number must be at least 10 digits",
      "record": {
        "fullName": "Invalid User",
        "mobile": "123",
        "email": "invalid@test.com"
      }
    }
  ]
}
```

**Validation Error (400 Bad Request):**
```json
{
  "success": false,
  "message": "Society not found",
  "totalRecords": 0,
  "successfulImports": 0,
  "failedImports": 0,
  "updatedUsers": 0,
  "errors": [],
  "importedUsers": []
}
```

### 4. Track Import Progress

**GET** `/users/import/{importId}/progress`

Track the progress of a bulk import operation in real-time.

#### Request

**Path Parameters:**
- `importId` (string, required): Import operation ID returned from import request

#### Response

**Success Response (200 OK):**
```json
{
  "importId": "123e4567-e89b-12d3-a456-426614174000",
  "status": "PROCESSING",
  "totalRecords": 100,
  "processedRecords": 45,
  "successfulImports": 40,
  "failedImports": 5,
  "startedAt": "2024-01-15T10:00:00Z",
  "completedAt": null,
  "errorMessage": null,
  "progressPercentage": 45.0
}
```

**Completed Import (200 OK):**
```json
{
  "importId": "123e4567-e89b-12d3-a456-426614174000",
  "status": "COMPLETED",
  "totalRecords": 100,
  "processedRecords": 100,
  "successfulImports": 95,
  "failedImports": 5,
  "startedAt": "2024-01-15T10:00:00Z",
  "completedAt": "2024-01-15T10:05:30Z",
  "errorMessage": null,
  "progressPercentage": 100.0
}
```

**Not Found (404):**
```json
{
  "success": false,
  "message": "Import operation not found"
}
```

### 5. Export Users to CSV

**POST** `/users/export`

Export users to CSV file with filtering options.

#### Request

**Body:**
```json
{
  "societyId": "456e7890-e89b-12d3-a456-426614174001",
  "wingId": "789fabcd-e12f-34a5-b678-901234567890",
  "buildingName": "Tower A",
  "userStatuses": ["Active", "Inactive"],
  "roleNames": ["Resident", "SocietyAdmin"],
  "includeInactiveUsers": false,
  "fromDate": "2024-01-01T00:00:00Z",
  "toDate": "2024-01-31T23:59:59Z"
}
```

**Request Fields:**
- `societyId` (Guid, optional): Filter by society (auto-applied for SocietyAdmin)
- `wingId` (Guid, optional): Filter by specific wing
- `buildingName` (string, optional): Filter by building name
- `userStatuses` (List<string>, optional): Filter by user statuses
- `roleNames` (List<string>, optional): Filter by role names
- `includeInactiveUsers` (bool, optional): Include inactive users, default: false
- `fromDate` (DateTime, optional): Filter users created from this date
- `toDate` (DateTime, optional): Filter users created until this date

#### Response

**Success Response (200 OK):**
- Returns CSV file download with filename: `users_export_20240115_103045.csv`
- Content-Type: `text/csv`

#### Response Headers
```
Content-Type: text/csv
Content-Disposition: attachment; filename="users_export_20240115_103045.csv"
```

### 6. Preview Export Statistics

**POST** `/users/export/preview`

Preview the number of users that would be exported with current filters without actually generating the file.

#### Request

Same as Export Users request body.

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "totalUsers": 156,
  "message": "156 users would be exported with current filters",
  "exportFilters": {
    "societyId": "456e7890-e89b-12d3-a456-426614174001",
    "wingId": null,
    "buildingName": "Tower A",
    "includeInactiveUsers": false,
    "roleNames": ["Resident"],
    "userStatuses": ["Active"]
  }
}
```

## Import Business Rules

### Data Validation
1. **Required Fields**
   - FullName and Mobile are mandatory
   - Mobile number must be at least 10 digits
   - Email format validation if provided

2. **Uniqueness Constraints**
   - Mobile number must be unique within society
   - Email must be unique if provided
   - Username must be unique if provided

3. **User Creation/Update**
   - New users are created with Active status by default
   - Existing users can be updated if `UpdateExistingUsers` is true
   - Users are automatically assigned to the target society

### Unit Assignment
1. **Automatic Unit Creation**
   - If BuildingName and FlatNumber are provided, unit assignment is attempted
   - Missing units are created automatically if building exists
   - Wing assignment is optional but recommended

2. **Ownership Assignment**
   - Users are assigned as owners of their units
   - Existing unit ownership is updated if user already owns the unit

### Role Assignment
1. **Default Role**
   - New users get "Resident" role by default if `AssignDefaultRole` is true
   - Existing role assignments are preserved unless explicitly changed

2. **Custom Roles**
   - Multiple roles can be assigned via comma-separated values in Roles column
   - Only existing roles within society scope can be assigned
   - Invalid role names are logged as warnings but don't fail the import

### Error Handling
1. **Row-Level Errors**
   - Individual row errors don't stop the entire import
   - Each error includes row number, field name, and specific error message
   - Failed rows are reported with complete record data for correction

2. **Progressive Import**
   - Import continues processing even if some rows fail
   - Success and failure counts are tracked separately
   - Partial imports are considered successful if at least one user is imported

## Export Business Rules

### Data Filtering
1. **Society Scoping**
   - SuperAdmin can export from any society
   - SocietyAdmin can only export from their own society
   - Society filter is automatically applied based on user role

2. **Advanced Filtering**
   - Multiple filter criteria can be combined
   - Date range filters use user creation date
   - Role-based filtering supports multiple roles
   - Status filtering supports Active, Inactive, Suspended states

### Data Inclusion
1. **User Information**
   - All available user profile data is included
   - Unit information (building, wing, flat) is included if available
   - Role assignments are comma-separated in Roles column

2. **Privacy Considerations**
   - Sensitive information like password hashes are never exported
   - Only data visible to the requesting admin is included

## Use Cases

### 1. New Society Onboarding
```bash
# Download template
GET /users/import/template

# Validate prepared CSV
POST /users/import/validate
Content-Type: multipart/form-data
csvFile: [prepared_users.csv]

# Import users
POST /users/import
Content-Type: multipart/form-data
SocietyId: society-guid
CsvFile: [prepared_users.csv]
UpdateExistingUsers: false
AssignDefaultRole: true
```

### 2. Data Migration Between Systems
```bash
# Export from source system
POST /users/export
{
  "societyId": "source-society-id",
  "includeInactiveUsers": true
}

# Import to target system (after processing)
POST /users/import
Content-Type: multipart/form-data
SocietyId: target-society-id
CsvFile: [processed_export.csv]
UpdateExistingUsers: true
```

### 3. Bulk User Updates
```bash
# Export current users
POST /users/export
{
  "societyId": "society-id",
  "roleNames": ["Resident"]
}

# Import with updates after CSV modification
POST /users/import
Content-Type: multipart/form-data
SocietyId: society-id
CsvFile: [modified_users.csv]
UpdateExistingUsers: true
```

### 4. Selective Data Export
```bash
# Export users from specific building
POST /users/export
{
  "buildingName": "Tower A",
  "includeInactiveUsers": false,
  "fromDate": "2024-01-01T00:00:00Z"
}

# Export admin users only
POST /users/export
{
  "roleNames": ["SocietyAdmin", "SuperAdmin"]
}
```

## Error Handling

### Import Errors

**File Validation Errors:**
```json
{
  "success": false,
  "message": "CSV file structure is invalid. Please check the required columns."
}
```

**Society Access Errors:**
```json
"You can only import users to your own society"
```

**Row-Level Validation Errors:**
```json
{
  "rowNumber": 5,
  "fieldName": "Mobile",
  "fieldValue": "123",
  "errorMessage": "Mobile number must be at least 10 digits"
}
```

### Export Errors

**Access Control Errors:**
```json
{
  "success": false,
  "message": "Invalid society information for current user"
}
```

**No Data Errors:**
```json
{
  "success": true,
  "totalUsers": 0,
  "message": "0 users would be exported with current filters"
}
```

## Performance Considerations

### Import Performance
1. **Batch Processing**
   - Large imports are processed in batches
   - Progress is tracked and can be monitored via progress endpoint
   - Memory usage is optimized for large CSV files

2. **Database Optimization**
   - Bulk operations are used where possible
   - Validation queries are optimized
   - Transaction boundaries are appropriate for data consistency

### Export Performance
1. **Query Optimization**
   - Export queries use proper indexes
   - Large datasets are streamed to avoid memory issues
   - Filtering is applied at database level

2. **File Generation**
   - CSV generation is streamed for large datasets
   - Memory usage remains constant regardless of export size

## Security Considerations

### Access Control
1. **Role-Based Authorization**
   - Only admin users can perform import/export operations
   - Society scoping is strictly enforced
   - All operations are logged for audit purposes

2. **Data Validation**
   - All input data is validated and sanitized
   - File upload limits are enforced
   - Malicious CSV content is detected and rejected

### Data Privacy
1. **Sensitive Information**
   - Passwords and security tokens are never exported
   - Personal information is handled according to privacy policies
   - Audit trails are maintained for all operations

2. **File Security**
   - Temporary files are cleaned up automatically
   - File uploads are validated for content type and size
   - Progress tracking data is cleaned up periodically

## Integration Guidelines

### Frontend Integration
1. **File Upload UI**
   - Implement drag-and-drop CSV upload
   - Show validation results before import
   - Display progress during import operations

2. **Error Display**
   - Show row-level errors with specific field information
   - Provide downloadable error reports for large imports
   - Implement retry mechanisms for failed imports

### Monitoring and Logging
1. **Operation Tracking**
   - All import/export operations are logged
   - Performance metrics are collected
   - Error rates are monitored

2. **Audit Trail**
   - User actions are recorded for compliance
   - Data changes are tracked
   - System health is monitored during bulk operations