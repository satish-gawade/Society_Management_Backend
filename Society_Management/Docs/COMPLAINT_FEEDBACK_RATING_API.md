# Complaint Feedback & Rating API

## Overview

The Feedback & Rating API enables closure governance and quality of service (QoS) tracking for complaints. It allows residents to confirm closure with ratings and feedback, and provides auto-close functionality for complaints that remain resolved without response.

## Features

- **Closure Confirmation**: Residents can confirm closure with satisfaction rating
- **Auto-Close**: Automatically close complaints after configurable days
- **Quality Metrics**: Comprehensive QoS dashboard with satisfaction rates
- **Reminders**: Automatic reminders before auto-close
- **Performance Tracking**: Assignee and category performance metrics

## Configuration

The following settings can be configured in `appsettings.json`:

```json
{
  "ComplaintSettings": {
    "AutoCloseDaysAfterResolution": 7,
    "AutoCloseEnabled": true,
    "DefaultRatingOnAutoClose": 4,
    "SendReminderBeforeAutoClose": true,
    "ReminderDaysBeforeAutoClose": 2,
    "AutoCloseJobIntervalHours": 4,
    "AutoCloseBatchSize": 100,
    "AssumesSatisfiedOnAutoClose": true,
    "AutoCloseSystemMessage": "Complaint automatically closed after {0} days..."
  }
}
```

| Setting | Default | Description |
|---------|---------|-------------|
| `AutoCloseDaysAfterResolution` | 7 | Days after resolution before auto-close |
| `AutoCloseEnabled` | true | Enable/disable auto-close feature |
| `DefaultRatingOnAutoClose` | 4 | Assumed rating for auto-closed complaints |
| `SendReminderBeforeAutoClose` | true | Send reminder before auto-close |
| `ReminderDaysBeforeAutoClose` | 2 | Days before auto-close to send reminder |
| `AutoCloseJobIntervalHours` | 4 | Background job run interval |
| `AutoCloseBatchSize` | 100 | Max complaints per batch |
| `AssumesSatisfiedOnAutoClose` | true | Mark as satisfied when auto-closed |

## API Endpoints

### 1. Provide Feedback

Provide feedback on a resolved/closed complaint. Optionally confirm closure.

```http
POST /api/complaints/{id}/feedback
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "isSatisfied": true,
  "rating": 5,
  "feedback": "The issue was resolved quickly and professionally.",
  "confirmClosure": true
}
```

**Response (200 OK):**
```json
{
  "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "complaintNumber": "CMP-2024-0001",
  "status": "Closed",
  "isSatisfied": true,
  "rating": 5,
  "feedback": "The issue was resolved quickly and professionally.",
  "closedAt": "2024-12-15T14:30:00Z"
}
```

**Request Fields:**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `isSatisfied` | bool | Yes | Satisfaction status |
| `rating` | int | No | Rating 1-5 |
| `feedback` | string | No | Feedback comments (max 1000 chars) |
| `confirmClosure` | bool | No | Also close the complaint (default: false) |

### 2. Confirm Closure

Explicit closure confirmation with rating and feedback. Recommended for QoS tracking.

```http
POST /api/complaints/{id}/confirm-closure
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "isSatisfied": true,
  "rating": 5,
  "feedback": "Issue was resolved quickly and professionally",
  "serviceQualityNotes": "Staff was very helpful and responsive"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Complaint closure confirmed successfully",
  "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "complaintNumber": "CMP-2024-0001",
  "previousStatus": "Resolved",
  "newStatus": "Closed",
  "closedAt": "2024-12-15T14:30:00Z",
  "rating": 5,
  "isSatisfied": true,
  "feedback": "Issue was resolved quickly and professionally"
}
```

**Request Fields:**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `isSatisfied` | bool | Yes | Satisfaction status |
| `rating` | int | Yes | Rating 1-5 (required for confirm-closure) |
| `feedback` | string | No | Feedback comments (max 1000 chars) |
| `serviceQualityNotes` | string | No | Additional service quality notes (max 500 chars) |

### 3. Get Auto-Close Preview

Preview complaints pending auto-close.

```http
GET /api/complaints/auto-close/preview
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "totalComplaintsToAutoClose": 5,
  "complaints": [
    {
      "complaintId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "complaintNumber": "CMP-2024-0001",
      "subject": "Water leakage in bathroom",
      "resolvedAt": "2024-12-08T10:00:00Z",
      "daysUntilAutoClose": 0,
      "raiserName": "John Doe",
      "raiserEmail": "john.doe@example.com"
    }
  ]
}
```

### 4. Process Auto-Close (Admin)

Manually trigger auto-close processing.

```http
POST /api/complaints/auto-close/process
Authorization: Bearer {token} (SuperAdmin only)
```

**Response (200 OK):**
```json
{
  "message": "Auto-closed 5 complaints",
  "closedCount": 5
}
```

### 5. Get Quality of Service Metrics

Comprehensive QoS dashboard with satisfaction and performance metrics.

```http
GET /api/complaints/quality-metrics?fromDate=2024-01-01&toDate=2024-12-31
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "societyName": "Green Valley Society",
  "periodStart": "2024-01-01T00:00:00Z",
  "periodEnd": "2024-12-31T23:59:59Z",
  "totalResolved": 150,
  "totalClosed": 140,
  "confirmedClosures": 120,
  "autoClosedCount": 20,
  "confirmedClosureRate": 85.71,
  "overallSatisfactionRate": 92.5,
  "averageRating": 4.3,
  "ratingDistribution": {
    "5": 85,
    "4": 35,
    "3": 15,
    "2": 5,
    "1": 2
  },
  "averageResolutionTimeHours": 24.5,
  "slaComplianceRate": 88.0,
  "escalatedCount": 10,
  "reopenedCount": 5,
  "byCategory": [
    {
      "categoryId": "guid",
      "categoryName": "Plumbing",
      "totalComplaints": 50,
      "resolvedCount": 48,
      "satisfactionRate": 94.0,
      "averageRating": 4.5,
      "averageResolutionHours": 18.2,
      "slaComplianceRate": 92.0
    }
  ],
  "topPerformers": [
    {
      "userId": "guid",
      "name": "John Maintenance",
      "assignedCount": 30,
      "resolvedCount": 28,
      "satisfactionRate": 95.0,
      "averageRating": 4.7,
      "averageResolutionHours": 12.5,
      "slaComplianceRate": 96.0,
      "reopenedCount": 0
    }
  ],
  "lowPerformers": [...]
}
```

## Workflow

### Standard Closure Flow

```
1. Resident raises complaint (Open)
           ↓
2. Staff/Vendor assigned (InProgress)
           ↓
3. Issue resolved by staff (Resolved)
           ↓
4. Resident confirms closure with rating (Closed)
```

### Auto-Close Flow

```
1. Complaint resolved (Resolved)
           ↓
2. X-2 days: Auto-close reminder sent
           ↓
3. X days: No response → Auto-closed
           ↓
4. Default rating applied (Closed)
```

## Rating Guidelines

| Rating | Label | Description |
|--------|-------|-------------|
| 5 | Excellent | Issue resolved perfectly and quickly |
| 4 | Good | Issue resolved satisfactorily |
| 3 | Average | Issue resolved but with delays |
| 2 | Poor | Issue not fully resolved or poor communication |
| 1 | Very Poor | Issue not resolved or very poor experience |

## System Comments

When closure is confirmed, a system comment is added:

```
📋 Complaint closure confirmed

Rating: ⭐⭐⭐⭐⭐ (5/5)
Status: ✅ Satisfied

Feedback: Issue was resolved quickly and professionally

Service Quality Notes: Staff was very helpful
```

When auto-closed:

```
🔒 This complaint has been automatically closed after 7 days without response.

If you still have concerns about this issue, please reopen the complaint.
```

## Error Responses

### 400 Bad Request

```json
{
  "message": "Complaint must be in Resolved status to confirm closure"
}
```

```json
{
  "message": "Only the complaint raiser can confirm closure"
}
```

### 404 Not Found

```json
{
  "message": "Complaint not found"
}
```

## Authorization

| Endpoint | Required Policy |
|----------|----------------|
| `POST /complaints/{id}/feedback` | SocietyScope (raiser only) |
| `POST /complaints/{id}/confirm-closure` | SocietyScope (raiser only) |
| `GET /complaints/auto-close/preview` | SocietyAdmin |
| `POST /complaints/auto-close/process` | SuperAdminOnly |
| `GET /complaints/quality-metrics` | SocietyAdmin |

## Background Service

The `ComplaintAutoCloseService` runs as a hosted service:

- Starts 5 minutes after application startup
- Runs every `AutoCloseJobIntervalHours` (default: 4 hours)
- Sends reminders `ReminderDaysBeforeAutoClose` days before auto-close
- Auto-closes complaints after `AutoCloseDaysAfterResolution` days

### Service Lifecycle

1. **Startup**: Waits 5 minutes for application initialization
2. **Reminder Phase**: Sends reminders for complaints nearing auto-close
3. **Auto-Close Phase**: Processes eligible complaints
4. **Wait**: Sleeps until next interval

## Quality Metrics Explained

### Confirmed Closure Rate
```
ConfirmedClosureRate = (ConfirmedClosures / TotalClosed) × 100
```

Higher rates indicate residents are actively engaging with the closure process.

### Overall Satisfaction Rate
```
SatisfactionRate = (SatisfiedCount / TotalWithFeedback) × 100
```

### SLA Compliance Rate
```
SLAComplianceRate = (NonBreachedCount / TotalClosedOrResolved) × 100
```

## Best Practices

1. **Encourage Closure Confirmation**: Prompt residents to confirm closure rather than waiting for auto-close
2. **Monitor Auto-Close Rate**: High auto-close rates may indicate communication issues
3. **Review Low Performers**: Address performance issues proactively
4. **Set Appropriate SLAs**: Balance between urgency and realistic resolution times
5. **Follow Up on Low Ratings**: Contact residents who gave low ratings

## Migration Notes

When upgrading from a previous version:
1. Apply database migrations (no new columns required - uses existing feedback fields)
2. Configure `ComplaintSettings` in appsettings.json
3. The background service will start automatically
