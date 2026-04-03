# Complaint Assignment API

## Overview

The Assignment API enables operational workflow management for complaints by allowing society admins to assign complaints to staff members, vendors, or both. It supports bulk assignments, unassignment, and provides workload visibility for better resource allocation.

## Features

- **Staff Assignment**: Assign complaints to internal staff members
- **Vendor Assignment**: Assign complaints to external vendors
- **Dual Assignment**: Assign to both staff and vendor simultaneously
- **Bulk Assignment**: Assign multiple complaints at once
- **Unassignment**: Remove assignments from complaints
- **Workload Tracking**: View staff and vendor workload for informed decisions
- **Assignment History**: Complete audit trail of all assignment changes
- **Notifications**: Optional notification to assignees

## Assignment Types

| Type | Description | Required Fields |
|------|-------------|-----------------|
| `Staff` | Assign to internal staff member | `AssigneeId` |
| `Vendor` | Assign to external vendor | `VendorId` |
| `Both` | Assign to both staff and vendor | `AssigneeId` + `VendorId` |

## API Endpoints

### 1. Assign Complaint

Assign a complaint to staff and/or vendor.

```http
PUT /api/complaints/{id}/assign
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "assignmentType": "Both",
  "assigneeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "vendorId": "7fa85f64-5717-4562-b3fc-2c963f66afa7",
  "reason": "Requires plumber and coordinator",
  "notes": "Please coordinate with vendor for site visit",
  "scheduledVisitDate": "2024-12-20T10:00:00Z",
  "sendNotification": true
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Complaint assigned successfully",
  "complaintId": "8fa85f64-5717-4562-b3fc-2c963f66afa8",
  "assignedToName": "John Doe",
  "assignedVendorName": "ABC Plumbing Services",
  "assignmentType": "Both",
  "assignedAt": "2024-12-15T14:30:00Z",
  "notificationSent": true
}
```

**Request Fields:**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `assignmentType` | string | Yes | "Staff", "Vendor", or "Both" |
| `assigneeId` | guid | Conditional | Staff user ID (required for Staff/Both) |
| `vendorId` | guid | Conditional | Vendor ID (required for Vendor/Both) |
| `reason` | string | No | Reason for assignment/reassignment (max 500 chars) |
| `notes` | string | No | Instructions for assignee (max 1000 chars) |
| `scheduledVisitDate` | datetime | No | Scheduled date for on-site visit |
| `sendNotification` | bool | No | Send notification to assignee(s) (default: true) |

### 2. Bulk Assign Complaints

Assign multiple complaints to the same staff/vendor.

```http
POST /api/complaints/assign/bulk
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "complaintIds": [
    "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "4fa85f64-5717-4562-b3fc-2c963f66afa7",
    "5fa85f64-5717-4562-b3fc-2c963f66afa8"
  ],
  "assignmentType": "Staff",
  "assigneeId": "6fa85f64-5717-4562-b3fc-2c963f66afa9",
  "reason": "Batch assignment for plumbing issues",
  "notes": "Handle all related water leakage complaints",
  "sendNotification": true
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Bulk assignment completed",
  "totalRequested": 3,
  "successCount": 3,
  "failedCount": 0,
  "results": [
    {
      "success": true,
      "message": "Complaint assigned successfully",
      "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "assignedToName": "John Doe",
      "assignmentType": "Staff",
      "assignedAt": "2024-12-15T14:30:00Z",
      "notificationSent": true
    }
  ],
  "errors": []
}
```

**Partial Success Response:**
```json
{
  "success": false,
  "message": "Bulk assignment completed with some failures",
  "totalRequested": 3,
  "successCount": 2,
  "failedCount": 1,
  "results": [...],
  "errors": [
    {
      "complaintId": "5fa85f64-5717-4562-b3fc-2c963f66afa8",
      "error": "Complaint not found or already closed"
    }
  ]
}
```

### 3. Unassign Complaint

Remove assignment from a complaint.

```http
DELETE /api/complaints/{id}/assign?reason={reason}
Authorization: Bearer {token}
```

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `reason` | string | No | Reason for unassignment |

**Response (200 OK):**
```json
{
  "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "Open",
  "subStatus": null,
  "assignedTo": null,
  "assignedVendorId": null,
  "assignmentType": null,
  ...
}
```

### 4. Get Staff Workload

Get workload information for staff members.

```http
GET /api/complaints/workload/staff
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
[
  {
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "John Doe",
    "email": "john.doe@example.com",
    "phone": "+911234567890",
    "role": "SocietyAdmin",
    "totalAssigned": 15,
    "openComplaints": 5,
    "inProgressComplaints": 7,
    "resolvedToday": 2,
    "resolvedThisWeek": 10,
    "averageResolutionHours": 24.5,
    "isAvailable": true
  },
  {
    "userId": "4fa85f64-5717-4562-b3fc-2c963f66afa7",
    "name": "Jane Smith",
    "email": "jane.smith@example.com",
    "phone": "+919876543210",
    "role": "Security",
    "totalAssigned": 8,
    "openComplaints": 3,
    "inProgressComplaints": 4,
    "resolvedToday": 1,
    "resolvedThisWeek": 5,
    "averageResolutionHours": 18.2,
    "isAvailable": true
  }
]
```

### 5. Get Vendor Workload

Get workload information for vendors.

```http
GET /api/complaints/workload/vendors
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
[
  {
    "vendorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "ABC Plumbing Services",
    "category": "Plumbing",
    "totalAssigned": 25,
    "openComplaints": 8,
    "inProgressComplaints": 12,
    "resolvedThisMonth": 15,
    "averageResolutionHours": 36.0,
    "isAvailable": true
  },
  {
    "vendorId": "4fa85f64-5717-4562-b3fc-2c963f66afa7",
    "name": "XYZ Electricals",
    "category": "Electrical",
    "totalAssigned": 18,
    "openComplaints": 5,
    "inProgressComplaints": 8,
    "resolvedThisMonth": 12,
    "averageResolutionHours": 28.5,
    "isAvailable": true
  }
]
```

## Status Transitions

When a complaint is assigned:
- Status changes from `Open` to `InProgress`
- SubStatus is set to `Assigned`

When unassigned:
- Status reverts to `Open`
- SubStatus is cleared

## Assignment History

Each assignment/unassignment creates a history record with:

| Field | Description |
|-------|-------------|
| `assignmentType` | Staff/Vendor/Both |
| `oldAssigneeId` | Previous staff assignee |
| `newAssigneeId` | New staff assignee |
| `oldVendorId` | Previous vendor |
| `newVendorId` | New vendor |
| `reason` | Assignment reason |
| `notes` | Assignment instructions |
| `scheduledVisitDate` | Scheduled visit date |
| `notificationSent` | Whether notification was sent |
| `assignedAt` | Timestamp |
| `assignedBy` | User who made the assignment |

## Error Responses

### 400 Bad Request

```json
{
  "message": "Assignee ID is required for Staff assignment type"
}
```

```json
{
  "message": "Vendor ID is required for Vendor assignment type"
}
```

```json
{
  "message": "Cannot assign closed complaint"
}
```

### 404 Not Found

```json
{
  "message": "Complaint not found"
}
```

```json
{
  "message": "Assignee not found in the society"
}
```

```json
{
  "message": "Vendor not found"
}
```

## System Comments

When an assignment is made, a system-generated comment is added to the complaint:

**Staff Assignment:**
```
📋 Complaint assigned to John Doe

Assignment Type: Staff
Notes: Please handle this urgently
Scheduled Visit: Dec 20, 2024 at 10:00 AM
```

**Vendor Assignment:**
```
📋 Complaint assigned to ABC Plumbing Services

Assignment Type: Vendor
Notes: Water leakage repair required
Scheduled Visit: Dec 20, 2024 at 10:00 AM
```

**Dual Assignment:**
```
📋 Complaint assigned to John Doe and ABC Plumbing Services

Assignment Type: Both
Notes: Coordinate with vendor for repair
Scheduled Visit: Dec 20, 2024 at 10:00 AM
```

## Authorization

| Endpoint | Required Policy |
|----------|----------------|
| `PUT /complaints/{id}/assign` | SocietyAdmin |
| `POST /complaints/assign/bulk` | SocietyAdmin |
| `DELETE /complaints/{id}/assign` | SocietyAdmin |
| `GET /complaints/workload/staff` | SocietyAdmin |
| `GET /complaints/workload/vendors` | SocietyAdmin |

## Best Practices

1. **Check Workload First**: Use workload endpoints before assignment to ensure balanced distribution
2. **Use Scheduled Visits**: Set scheduled visit dates for vendor assignments requiring on-site work
3. **Add Notes**: Provide clear instructions in the notes field for assignees
4. **Use Bulk Assignment**: For related complaints, use bulk assignment for efficiency
5. **Track History**: Use assignment history for audit and accountability

## Database Schema

### Complaint Entity Updates

```sql
-- New columns added to Complaints table
AssignmentType NVARCHAR(30) NULL,
AssignedVendorId UNIQUEIDENTIFIER NULL,
AssignmentNotes NVARCHAR(1000) NULL,
ScheduledVisitDate DATETIME2 NULL

-- New indexes
IX_Complaint_AssignedVendorId
IX_Complaint_AssignmentType
```

### ComplaintAssignmentHistory Updates

```sql
-- Enhanced columns
AssignmentType NVARCHAR(30) NULL,
OldVendorId UNIQUEIDENTIFIER NULL,
NewVendorId UNIQUEIDENTIFIER NULL,
Notes NVARCHAR(1000) NULL,
ScheduledVisitDate DATETIME2 NULL,
NotificationSent BIT DEFAULT 0

-- New index
IX_ComplaintAssignmentHistory_NewVendorId
```

## Migration Notes

When upgrading from a previous version:
1. Apply database migrations for new columns
2. Existing assignments will have `AssignmentType = 'Staff'`
3. `AssignedVendorId` will be NULL for existing records
