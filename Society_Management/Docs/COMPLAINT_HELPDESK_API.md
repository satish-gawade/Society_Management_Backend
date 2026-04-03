# Complaint & Helpdesk (CHM) API

## Overview

The Complaint & Helpdesk API provides a comprehensive ticket management system for residents and administrators. It enables:

- **Complaint Creation**: Residents and admins can raise tickets with category, description, urgency, and attachments
- **Attachment Support**: Upload images (JPEG, PNG, GIF, WebP) and videos (MP4, WebM, MOV) to Azure Blob Storage
- **Status Tracking**: Full lifecycle management from Open → InProgress → Resolved → Closed
- **SLA Management**: Automatic SLA calculation based on category settings
- **Comments & Communication**: Threaded comments with internal notes support
- **Escalation**: Multi-level escalation with tracking
- **Statistics**: Comprehensive reporting and analytics

---

## Key Features

### Supported Attachment Types
| Type | MIME Types | Max Size |
|------|------------|----------|
| **Images** | image/jpeg, image/png, image/gif, image/webp | 50MB |
| **Videos** | video/mp4, video/webm, video/quicktime | 50MB |
| **Documents** | application/pdf, application/msword, application/vnd.openxmlformats-officedocument.wordprocessingml.document | 50MB |

### Urgency Levels
| Level | Description | Priority |
|-------|-------------|----------|
| **Low** | Minor issue, no immediate impact | 5 |
| **Medium** | Moderate issue, some inconvenience | 3 |
| **High** | Significant issue, major inconvenience | 2 |
| **Critical** | Emergency, requires immediate attention | 1 |

### Complaint Statuses
| Status | Description |
|--------|-------------|
| **Open** | Complaint is newly created |
| **InProgress** | Complaint is being worked on |
| **OnHold** | Complaint is temporarily paused |
| **Resolved** | Issue has been resolved |
| **Closed** | Complaint is closed |
| **Reopened** | Previously resolved complaint was reopened |

---

## API Endpoints

### 1. Create Complaint

Creates a new complaint/ticket with optional attachments.

**Endpoint:** `POST /api/complaints`

**Authorization:** `SocietyScope` policy (Residents and Admins)

**Request Body:**
```json
{
  "categoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "subject": "Water leakage in bathroom",
  "description": "There is a water leakage from the ceiling in the main bathroom. Water is dripping continuously and has caused damage to the paint. This has been happening since yesterday evening.",
  "urgency": "High",
  "location": "Flat 101, Tower A - Bathroom",
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "buildingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "isPublic": false,
  "tags": "plumbing,water,urgent",
  "relatedComplaintId": null,
  "attachments": [
    {
      "fileContent": "base64-encoded-image-content",
      "fileName": "leakage-photo.jpg",
      "contentType": "image/jpeg",
      "description": "Photo of water leakage from ceiling"
    },
    {
      "fileContent": "base64-encoded-video-content",
      "fileName": "leakage-video.mp4",
      "contentType": "video/mp4",
      "description": "Video showing water dripping"
    }
  ]
}
```

**Field Descriptions:**
| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `categoryId` | Guid | Yes | Complaint category ID |
| `subject` | string | Yes | Brief subject (5-200 chars) |
| `description` | string | Yes | Detailed description (20-4000 chars) |
| `urgency` | string | Yes | Low, Medium, High, or Critical |
| `location` | string | No | Location details within society |
| `unitId` | Guid | No | Associated unit for unit-specific issues |
| `buildingId` | Guid | No | Associated building for building-specific issues |
| `isPublic` | bool | No | Whether visible to all society members |
| `tags` | string | No | Comma-separated tags for categorization |
| `relatedComplaintId` | Guid | No | Link to related complaint |
| `attachments` | array | No | Array of attachment objects |

**Response (201 Created):**
```json
{
  "success": true,
  "message": "Complaint created successfully",
  "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "complaintNumber": "CMP-2025-001234",
  "complaint": {
    "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "complaintNumber": "CMP-2025-001234",
    "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "societyName": "Green Valley Society",
    "categoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "categoryName": "Plumbing",
    "categoryIcon": "plumbing",
    "categoryColorCode": "#2196F3",
    "subject": "Water leakage in bathroom",
    "description": "There is a water leakage from the ceiling...",
    "urgency": "High",
    "priority": 2,
    "status": "Open",
    "subStatus": "AwaitingAssignment",
    "location": "Flat 101, Tower A - Bathroom",
    "raisedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "raisedByName": "John Doe",
    "raisedAt": "2025-01-15T10:30:00Z",
    "expectedResolutionDate": "2025-01-17T10:30:00Z",
    "attachmentCount": 2,
    "attachments": [
      {
        "attachmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
        "fileName": "abc123.jpg",
        "originalFileName": "leakage-photo.jpg",
        "contentType": "image/jpeg",
        "fileType": "Image",
        "fileSize": 245760,
        "fileSizeFormatted": "240 KB",
        "blobUrl": "https://storage.blob.core.windows.net/complaint-attachments/...",
        "description": "Photo of water leakage from ceiling",
        "isInitialAttachment": true,
        "uploadedAt": "2025-01-15T10:30:00Z"
      }
    ]
  }
}
```

---

### 2. Get Complaint by ID

Retrieves full complaint details including attachments, comments, and history.

**Endpoint:** `GET /api/complaints/{id}`

**Authorization:** `SocietyScope` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `includeDetails` | bool | Include attachments, comments, history (default: true) |

**Response (200 OK):**
```json
{
  "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "complaintNumber": "CMP-2025-001234",
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "societyName": "Green Valley Society",
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "unitNumber": "A-101",
  "buildingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "buildingName": "Tower A",
  "categoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "categoryName": "Plumbing",
  "categoryIcon": "plumbing",
  "categoryColorCode": "#2196F3",
  "subject": "Water leakage in bathroom",
  "description": "There is a water leakage from the ceiling...",
  "urgency": "High",
  "priority": 2,
  "status": "InProgress",
  "subStatus": "UnderReview",
  "location": "Flat 101, Tower A - Bathroom",
  "raisedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "raisedByName": "John Doe",
  "raisedByPhone": "9876543210",
  "raisedAt": "2025-01-15T10:30:00Z",
  "assignedTo": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "assignedToName": "Admin User",
  "assignedAt": "2025-01-15T11:00:00Z",
  "expectedResolutionDate": "2025-01-17T10:30:00Z",
  "isEscalated": false,
  "escalationLevel": 0,
  "slaBreach": false,
  "isOverdue": false,
  "ageFormatted": "2 days, 4 hours",
  "slaRemainingFormatted": "1 day, 18 hours",
  "attachmentCount": 2,
  "commentCount": 3,
  "attachments": [/* ... */],
  "comments": [/* ... */],
  "statusHistory": [
    {
      "historyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "oldStatus": "Open",
      "newStatus": "InProgress",
      "reason": "Started investigation",
      "changedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "changedByName": "Admin User",
      "changedAt": "2025-01-15T11:00:00Z"
    }
  ],
  "assignmentHistory": [
    {
      "historyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "oldAssigneeName": null,
      "newAssigneeName": "Admin User",
      "reason": "Initial assignment",
      "assignedBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "assignedByName": "Society Admin",
      "assignedAt": "2025-01-15T11:00:00Z"
    }
  ]
}
```

---

### 3. Update Complaint

Updates an existing complaint (only for non-closed complaints).

**Endpoint:** `PUT /api/complaints/{id}`

**Authorization:** `SocietyScope` policy

**Request Body:**
```json
{
  "categoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "subject": "Updated subject",
  "description": "Updated description with more details",
  "urgency": "Critical",
  "location": "Updated location",
  "isPublic": true,
  "tags": "plumbing,urgent,escalated",
  "internalNotes": "Admin note: Escalated to senior plumber"
}
```

**Response (200 OK):** Full complaint DTO

---

### 4. Delete Complaint

Permanently deletes a complaint and all attachments.

**Endpoint:** `DELETE /api/complaints/{id}`

**Authorization:** `SocietyAdmin` policy (Admins only)

**Response (204 No Content)**

---

### 5. Update Complaint Status

Changes the status of a complaint following valid transitions.

**Endpoint:** `PATCH /api/complaints/{id}/status`

**Authorization:** `SocietyScope` policy

**Valid Status Transitions:**
```
Open → InProgress, OnHold, Resolved, Closed
InProgress → OnHold, Resolved, Closed
OnHold → InProgress, Resolved, Closed
Resolved → Closed, Reopened
Closed → Reopened
Reopened → InProgress, Resolved, Closed
```

**Request Body:**
```json
{
  "status": "Resolved",
  "subStatus": "WorkCompleted",
  "reason": "Plumbing issue fixed by replacing pipe",
  "resolutionNotes": "Replaced the leaking pipe section. Applied waterproof sealant. Tested for 24 hours - no leakage observed."
}
```

**Response (200 OK):** Full complaint DTO with updated status

---

### 6. Assign Complaint

Assigns or reassigns a complaint to a user.

**Endpoint:** `PATCH /api/complaints/{id}/assign`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "assigneeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reason": "Assigning to plumbing specialist"
}
```

**Response (200 OK):** Full complaint DTO

---

### 7. Escalate Complaint

Escalates a complaint to a higher level.

**Endpoint:** `POST /api/complaints/{id}/escalate`

**Authorization:** `SocietyScope` policy

**Request Body:**
```json
{
  "reason": "Issue not resolved after 48 hours. Requires senior attention.",
  "escalateToUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Response (200 OK):** Full complaint DTO with escalation details

---

### 8. Provide Feedback

Allows the complaint raiser to provide feedback on resolved complaints.

**Endpoint:** `POST /api/complaints/{id}/feedback`

**Authorization:** `SocietyScope` policy (Only complaint raiser)

**Request Body:**
```json
{
  "isSatisfied": true,
  "rating": 5,
  "feedback": "Excellent service! The plumber fixed the issue quickly and professionally."
}
```

**Response (200 OK):** Full complaint DTO with feedback

---

### 9. Add Comment

Adds a comment to a complaint.

**Endpoint:** `POST /api/complaints/{id}/comments`

**Authorization:** `SocietyScope` policy

**Request Body:**
```json
{
  "content": "Plumber will visit tomorrow at 10 AM. Please ensure someone is available.",
  "isInternal": false,
  "parentCommentId": null,
  "attachments": [
    {
      "fileContent": "base64-encoded-content",
      "fileName": "schedule.pdf",
      "contentType": "application/pdf",
      "description": "Service schedule"
    }
  ]
}
```

**Response (201 Created):**
```json
{
  "commentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "content": "Plumber will visit tomorrow at 10 AM...",
  "commentType": "Comment",
  "isInternal": false,
  "isVisibleToRaiser": true,
  "isSystemGenerated": false,
  "createdAt": "2025-01-15T14:30:00Z",
  "createdBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "createdByName": "Admin User",
  "attachments": [/* ... */],
  "replies": []
}
```

---

### 10. Add Attachment

Adds an attachment to an existing complaint.

**Endpoint:** `POST /api/complaints/{id}/attachments`

**Authorization:** `SocietyScope` policy

**Request Body:**
```json
{
  "fileContent": "base64-encoded-content",
  "fileName": "repair-photo.jpg",
  "contentType": "image/jpeg",
  "description": "Photo after repair"
}
```

**Response (201 Created):** Attachment DTO

---

### 11. Search Complaints

Searches and filters complaints with pagination.

**Endpoint:** `GET /api/complaints`

**Authorization:** `SocietyScope` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `societyId` | Guid | Filter by society |
| `unitId` | Guid | Filter by unit |
| `buildingId` | Guid | Filter by building |
| `categoryId` | Guid | Filter by category |
| `status` | string | Filter by status |
| `urgency` | string | Filter by urgency |
| `assignedTo` | Guid | Filter by assignee |
| `raisedBy` | Guid | Filter by raiser |
| `fromDate` | DateTime | Raised date from |
| `toDate` | DateTime | Raised date to |
| `isEscalated` | bool | Filter escalated only |
| `slaBreach` | bool | Filter SLA breached only |
| `searchTerm` | string | Search in subject/description |
| `page` | int | Page number (default: 1) |
| `pageSize` | int | Items per page (default: 20) |
| `sortBy` | string | Sort field |
| `sortDescending` | bool | Sort direction |

**Response (200 OK):**
```json
{
  "items": [/* ComplaintSummaryDto array */],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 8
}
```

---

### 12. Get My Complaints

Gets complaints raised by the current user.

**Endpoint:** `GET /api/complaints/my`

**Authorization:** `SocietyScope` policy

**Response (200 OK):** Array of `ComplaintSummaryDto`

---

### 13. Get Assigned Complaints

Gets complaints assigned to the current user.

**Endpoint:** `GET /api/complaints/assigned`

**Authorization:** `SocietyScope` policy

**Response (200 OK):** Array of `ComplaintSummaryDto`

---

## Category Management

### 14. Create Category

Creates a new complaint category.

**Endpoint:** `POST /api/complaints/categories`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "name": "Plumbing",
  "description": "Water supply, drainage, and plumbing issues",
  "icon": "plumbing",
  "colorCode": "#2196F3",
  "parentCategoryId": null,
  "defaultPriority": 3,
  "slaHours": 48,
  "defaultAssigneeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "autoAssign": true,
  "displayOrder": 1
}
```

**Response (201 Created):** Category DTO

---

### 15. Update Category

Updates an existing category.

**Endpoint:** `PUT /api/complaints/categories/{categoryId}`

**Authorization:** `SocietyAdmin` policy

**Response (200 OK):** Updated category DTO

---

### 16. Get Categories

Gets all complaint categories for a society.

**Endpoint:** `GET /api/complaints/categories`

**Authorization:** `SocietyScope` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `includeInactive` | bool | Include inactive categories (default: false) |

**Response (200 OK):** Array of category DTOs with hierarchical structure

---

### 17. Delete Category

Deletes a category (only if no complaints or subcategories exist).

**Endpoint:** `DELETE /api/complaints/categories/{categoryId}`

**Authorization:** `SocietyAdmin` policy

**Response (204 No Content)**

---

## Statistics

### 18. Get Statistics

Gets comprehensive complaint statistics for a society.

**Endpoint:** `GET /api/complaints/statistics`

**Authorization:** `SocietyAdmin` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `fromDate` | DateTime | Period start date |
| `toDate` | DateTime | Period end date |

**Response (200 OK):**
```json
{
  "totalComplaints": 150,
  "openComplaints": 25,
  "inProgressComplaints": 30,
  "resolvedComplaints": 80,
  "closedComplaints": 15,
  "averageResolutionTimeHours": 36.5,
  "slaCompliancePercentage": 92.5,
  "escalatedComplaints": 8,
  "byCategory": [
    {
      "categoryName": "Plumbing",
      "count": 45,
      "openCount": 8,
      "averageResolutionHours": 24.5
    }
  ],
  "byUrgency": {
    "Critical": 10,
    "High": 35,
    "Medium": 80,
    "Low": 25
  },
  "satisfactionRate": 88.5,
  "averageRating": 4.2,
  "topAssignees": [
    {
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "name": "Admin User",
      "resolvedCount": 45,
      "averageResolutionHours": 18.5
    }
  ]
}
```

---

## Utility Endpoints

### 19. Get Urgency Levels

**Endpoint:** `GET /api/complaints/urgency-levels`

**Authorization:** Anonymous

### 20. Get Statuses

**Endpoint:** `GET /api/complaints/statuses`

**Authorization:** Anonymous

### 21. Get Attachment Types

**Endpoint:** `GET /api/complaints/attachment-types`

**Authorization:** Anonymous

---

## Error Responses

### 400 Bad Request
```json
{
  "message": "Validation error",
  "errors": {
    "Subject": ["Subject must be between 5 and 200 characters"],
    "Description": ["Description is required"]
  }
}
```

### 404 Not Found
```json
{
  "message": "Complaint not found"
}
```

### 403 Forbidden
```json
{
  "message": "You don't have permission to perform this action"
}
```

---

## Workflow Examples

### Resident Creating a Complaint

1. **Resident** calls `POST /api/complaints` with category, description, urgency, and optional attachments
2. System generates complaint number (e.g., `CMP-2025-001234`)
3. System calculates SLA based on category settings
4. If category has auto-assign enabled, complaint is automatically assigned
5. Complaint is created with status "Open" and sub-status "AwaitingAssignment"

### Admin Handling a Complaint

1. **Admin** views complaints via `GET /api/complaints?status=Open`
2. **Admin** assigns complaint via `PATCH /api/complaints/{id}/assign`
3. Status changes to "InProgress" → `PATCH /api/complaints/{id}/status`
4. **Admin** adds comments/updates via `POST /api/complaints/{id}/comments`
5. **Admin** resolves complaint → `PATCH /api/complaints/{id}/status` with resolution notes
6. **Resident** provides feedback → `POST /api/complaints/{id}/feedback`
7. **Admin** closes complaint → `PATCH /api/complaints/{id}/status`

### Escalation Flow

1. Complaint exceeds SLA or needs higher attention
2. User escalates → `POST /api/complaints/{id}/escalate` with reason
3. System increments escalation level
4. Optionally reassigns to senior staff
5. System adds auto-generated comment documenting escalation

---

## Best Practices

1. **Always set appropriate urgency** - Critical should be reserved for true emergencies
2. **Include photos/videos** - Visual evidence helps resolve issues faster
3. **Use descriptive subjects** - Makes searching and categorization easier
4. **Set up categories with SLAs** - Ensures consistent service levels
5. **Enable auto-assignment** - Reduces response time for common issue types
6. **Monitor statistics regularly** - Identify trends and areas for improvement
7. **Encourage feedback** - Helps improve service quality

---

## Data Models

### Complaint Entity
Key fields: ComplaintId, ComplaintNumber, Subject, Description, Urgency, Priority, Status, SubStatus, Location, RaisedBy, AssignedTo, ExpectedResolutionDate, IsEscalated, SlaBreach

### ComplaintCategory Entity
Key fields: CategoryId, Name, Description, Icon, ColorCode, DefaultPriority, SlaHours, DefaultAssigneeId, AutoAssign, IsActive

### ComplaintAttachment Entity
Key fields: AttachmentId, FileName, ContentType, FileType, FileSize, BlobUrl, ThumbnailUrl, Description

### ComplaintComment Entity
Key fields: CommentId, Content, CommentType, IsInternal, IsVisibleToRaiser, IsSystemGenerated, ParentCommentId
