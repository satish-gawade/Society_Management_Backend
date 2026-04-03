# SLA Configuration & Escalation API

## Overview

The SLA (Service Level Agreement) Configuration & Escalation API enables societies to define, monitor, and enforce service level targets for complaint resolution. It includes automatic breach detection, escalation workflows, and comprehensive metrics dashboards.

## Features

- **SLA Configuration CRUD**: Define SLAs by urgency and/or category
- **First Response & Resolution Tracking**: Monitor both first response and resolution targets
- **Warning Threshold**: Proactive alerts before breach
- **Auto-Escalation**: Automatic escalation when SLA is breached
- **Multi-Level Escalation**: Support for 3 escalation levels
- **Business Hours**: Optional business hours and weekend exclusion
- **Notifications**: Email and SMS alerts for SLA events
- **Dashboard**: Comprehensive SLA metrics and compliance tracking

## Configuration

The following settings can be configured in `appsettings.json`:

```json
{
  "SlaMonitoringSettings": {
    "IsEnabled": true,
    "MonitoringIntervalMinutes": 15,
    "AutoEscalationEnabled": true,
    "BatchSize": 100
  }
}
```

| Setting | Default | Description |
|---------|---------|-------------|
| `IsEnabled` | true | Enable/disable SLA monitoring |
| `MonitoringIntervalMinutes` | 15 | Interval between monitoring cycles |
| `AutoEscalationEnabled` | true | Enable automatic escalation |
| `BatchSize` | 100 | Max complaints per processing batch |

## API Endpoints

### SLA Configuration CRUD

#### Create SLA Configuration

```http
POST /api/sla/configurations
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "name": "Critical Issues SLA",
  "description": "Fast response SLA for critical issues",
  "categoryId": null,
  "urgency": "Critical",
  "firstResponseHours": 1,
  "resolutionHours": 4,
  "warningThresholdPercent": 50,
  "autoEscalate": true,
  "escalationBeforeBreachHours": 1,
  "maxEscalationLevels": 3,
  "escalationLevel1UserId": "guid",
  "escalationLevel2UserId": "guid",
  "escalationLevel3UserId": "guid",
  "emailNotifications": true,
  "smsNotifications": true,
  "notifyAssigneeOnWarning": true,
  "notifyRaiserOnBreach": true,
  "priority": 10,
  "useBusinessHours": false,
  "businessHoursStart": "09:00",
  "businessHoursEnd": "18:00",
  "excludeWeekends": false
}
```

**Response (201 Created):**
```json
{
  "slaConfigurationId": "guid",
  "societyId": "guid",
  "name": "Critical Issues SLA",
  "urgency": "Critical",
  "firstResponseHours": 1,
  "resolutionHours": 4,
  "warningThresholdPercent": 50,
  "autoEscalate": true,
  "escalationLevel1UserName": "John Admin",
  "isActive": true,
  "createdAt": "2024-12-15T10:00:00Z"
}
```

**Request Fields:**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `name` | string | Yes | SLA name (2-100 chars) |
| `categoryId` | guid | No | Category-specific SLA (null = all) |
| `urgency` | string | Yes | All, Low, Medium, High, Critical |
| `firstResponseHours` | int | No | First response target (1-168) |
| `resolutionHours` | int | No | Resolution target (1-720) |
| `warningThresholdPercent` | int | No | Warning threshold (50-95) |
| `autoEscalate` | bool | No | Enable auto-escalation |
| `escalationBeforeBreachHours` | int | No | Hours before breach to escalate (-24 to 24) |
| `maxEscalationLevels` | int | No | Max escalation levels (1-3) |
| `escalationLevel1UserId` | guid | No | Level 1 escalation target |
| `escalationLevel2UserId` | guid | No | Level 2 escalation target |
| `escalationLevel3UserId` | guid | No | Level 3 escalation target |
| `emailNotifications` | bool | No | Send email notifications |
| `smsNotifications` | bool | No | Send SMS notifications |
| `priority` | int | No | SLA priority (higher = more specific) |

#### Get All SLA Configurations

```http
GET /api/sla/configurations?includeInactive=false
Authorization: Bearer {token}
```

#### Update SLA Configuration

```http
PUT /api/sla/configurations/{id}
Authorization: Bearer {token}
```

#### Delete SLA Configuration

```http
DELETE /api/sla/configurations/{id}
Authorization: Bearer {token}
```

### SLA Status

#### Get Complaint SLA Status

```http
GET /api/sla/complaints/{complaintId}/status
Authorization: Bearer {token}
```

**Response:**
```json
{
  "complaintId": "guid",
  "complaintNumber": "CMP-2024-0001",
  "applicableSlaId": "guid",
  "applicableSlaName": "Critical Issues SLA",
  "hasFirstResponse": true,
  "firstResponseTarget": "2024-12-15T11:00:00Z",
  "firstResponseActual": "2024-12-15T10:30:00Z",
  "firstResponseStatus": "Met",
  "resolutionTarget": "2024-12-15T14:00:00Z",
  "resolutionActual": null,
  "resolutionStatus": "OnTrack",
  "resolutionRemainingHours": 2.5,
  "isBreached": false,
  "isAtRisk": false,
  "escalationLevel": 0,
  "breachHistory": []
}
```

**Status Values:**
- `OnTrack` - Within SLA target
- `Warning` - Approaching SLA target (warning threshold reached)
- `Breached` - SLA target missed
- `Met` - SLA target was met (for completed items)

#### Get Applicable SLA

```http
GET /api/sla/applicable?categoryId={categoryId}&urgency=Critical
Authorization: Bearer {token}
```

### SLA Breach Events

#### Get Breach Events

```http
GET /api/sla/complaints/{complaintId}/breaches
Authorization: Bearer {token}
```

**Response:**
```json
[
  {
    "breachEventId": "guid",
    "complaintId": "guid",
    "complaintNumber": "CMP-2024-0001",
    "slaName": "Standard Support",
    "breachType": "Resolution",
    "occurredAt": "2024-12-15T14:00:00Z",
    "targetTime": "2024-12-15T12:00:00Z",
    "hoursOverdue": 2.0,
    "actionTaken": "Escalated",
    "escalationLevelTriggered": 1,
    "escalatedToUserName": "Senior Admin",
    "notificationsSent": true,
    "isAcknowledged": false
  }
]
```

**Breach Types:**
- `Warning` - Warning threshold reached
- `FirstResponse` - First response SLA breached
- `Resolution` - Resolution SLA breached
- `Escalation` - Escalation triggered

#### Acknowledge Breach

```http
POST /api/sla/breaches/{breachEventId}/acknowledge
Authorization: Bearer {token}
Content-Type: application/json

{
  "notes": "Investigating the delay"
}
```

### SLA Dashboard

```http
GET /api/sla/dashboard?fromDate=2024-01-01&toDate=2024-12-31
Authorization: Bearer {token}
```

**Response:**
```json
{
  "societyId": "guid",
  "societyName": "Green Valley Society",
  "periodStart": "2024-01-01T00:00:00Z",
  "periodEnd": "2024-12-31T23:59:59Z",
  "totalComplaints": 500,
  "withinSla": 450,
  "slaBreached": 40,
  "atRisk": 10,
  "slaComplianceRate": 90.0,
  "firstResponseComplianceRate": 95.0,
  "averageFirstResponseHours": 2.5,
  "resolutionComplianceRate": 88.0,
  "averageResolutionHours": 24.0,
  "escalatedCount": 30,
  "level1Escalations": 20,
  "level2Escalations": 8,
  "level3Escalations": 2,
  "byUrgency": {
    "Critical": {
      "urgency": "Critical",
      "totalCount": 50,
      "withinSla": 48,
      "breached": 2,
      "complianceRate": 96.0,
      "averageResolutionHours": 3.5
    },
    "High": { ... },
    "Medium": { ... },
    "Low": { ... }
  },
  "byCategory": [
    {
      "categoryId": "guid",
      "categoryName": "Plumbing",
      "totalCount": 100,
      "withinSla": 90,
      "breached": 10,
      "complianceRate": 90.0,
      "averageResolutionHours": 18.0,
      "slaTargetHours": 24
    }
  ],
  "currentBreaches": [...],
  "currentAtRisk": [...]
}
```

### Escalation

#### Manual Escalation

```http
POST /api/sla/complaints/{complaintId}/escalate
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "escalationLevel": 2,
  "reason": "Customer VIP, requires immediate attention",
  "escalateToUserId": "guid",
  "sendNotification": true
}
```

**Response:**
```json
{
  "success": true,
  "message": "Complaint escalated successfully",
  "complaintId": "guid",
  "complaintNumber": "CMP-2024-0001",
  "previousLevel": 1,
  "newLevel": 2,
  "escalatedToUserId": "guid",
  "escalatedToUserName": "Department Head",
  "escalatedAt": "2024-12-15T14:00:00Z",
  "notificationSent": true
}
```

### Manual Processing (Admin)

#### Trigger SLA Monitoring

```http
POST /api/sla/process/monitor
Authorization: Bearer {token} (SuperAdmin only)
```

#### Trigger SLA Escalations

```http
POST /api/sla/process/escalate
Authorization: Bearer {token} (SuperAdmin only)
```

## SLA Priority System

When multiple SLAs could apply to a complaint, the system selects the most specific one:

1. **Category + Urgency specific** (highest priority)
2. **Category + All urgency**
3. **No category + specific urgency**
4. **No category + All urgency** (default/fallback)

The `priority` field can further control selection among same-level matches.

## Escalation Workflow

```
Complaint Created
       ↓
First Response SLA Timer Started
       ↓
Warning Threshold Reached → Notify Assignee
       ↓
First Response SLA Breached → Notify + Record Breach
       ↓
Resolution SLA Timer Continues
       ↓
Warning Threshold Reached → Notify Assignee
       ↓
Resolution SLA Breached → Escalate to Level 1
       ↓
Still Breached (4+ hours) → Escalate to Level 2
       ↓
Still Breached (8+ hours) → Escalate to Level 3
```

## System Comments

When escalation occurs, a system comment is added:

**Auto-Escalation:**
```
🚨 Auto-escalation triggered (Level 2)

Reason: SLA breach
Escalated to: Department Head
```

**Manual Escalation:**
```
⚠️ Complaint manually escalated to level 2

Reason: Customer VIP, requires immediate attention
Escalated to: Department Head
```

## Background Service

The `SlaMonitoringService` runs as a hosted service:

- Starts 2 minutes after application startup
- Runs every `MonitoringIntervalMinutes` (default: 15 minutes)
- Detects SLA warnings and breaches
- Triggers auto-escalations when enabled

### Service Lifecycle

1. **Startup**: Waits 2 minutes for application initialization
2. **Monitor Phase**: Check all active complaints for SLA status
3. **Escalation Phase**: Process auto-escalations for breached complaints
4. **Wait**: Sleeps until next interval

## Default SLA Templates

Available at `GET /api/sla/templates`:

| Template | First Response | Resolution | Warning |
|----------|---------------|------------|---------|
| Standard Support | 4 hours | 48 hours | 75% |
| Critical Response | 1 hour | 4 hours | 50% |
| High Priority | 2 hours | 24 hours | 75% |
| Low Priority | 8 hours | 168 hours | 80% |

## Authorization

| Endpoint | Required Policy |
|----------|----------------|
| `POST /sla/configurations` | SocietyAdmin |
| `PUT /sla/configurations/{id}` | SocietyAdmin |
| `DELETE /sla/configurations/{id}` | SocietyAdmin |
| `GET /sla/configurations` | SocietyScope |
| `GET /sla/complaints/{id}/status` | SocietyScope |
| `GET /sla/dashboard` | SocietyAdmin |
| `POST /sla/complaints/{id}/escalate` | SocietyAdmin |
| `POST /sla/process/*` | SuperAdminOnly |

## Database Schema

### SlaConfigurations Table

```sql
CREATE TABLE SlaConfigurations (
    SlaConfigurationId UNIQUEIDENTIFIER PRIMARY KEY,
    SocietyId UNIQUEIDENTIFIER NOT NULL,
    CategoryId UNIQUEIDENTIFIER NULL,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    Urgency NVARCHAR(20) NOT NULL DEFAULT 'All',
    FirstResponseHours INT NOT NULL DEFAULT 4,
    ResolutionHours INT NOT NULL DEFAULT 48,
    WarningThresholdPercent INT NOT NULL DEFAULT 75,
    AutoEscalate BIT NOT NULL DEFAULT 1,
    EscalationBeforeBreachHours INT NOT NULL DEFAULT 2,
    MaxEscalationLevels INT NOT NULL DEFAULT 3,
    EscalationLevel1UserId UNIQUEIDENTIFIER NULL,
    EscalationLevel2UserId UNIQUEIDENTIFIER NULL,
    EscalationLevel3UserId UNIQUEIDENTIFIER NULL,
    EmailNotifications BIT NOT NULL DEFAULT 1,
    SmsNotifications BIT NOT NULL DEFAULT 0,
    NotifyAssigneeOnWarning BIT NOT NULL DEFAULT 1,
    NotifyRaiserOnBreach BIT NOT NULL DEFAULT 1,
    Priority INT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1,
    UseBusinessHours BIT NOT NULL DEFAULT 0,
    BusinessHoursStart NVARCHAR(10) NULL,
    BusinessHoursEnd NVARCHAR(10) NULL,
    ExcludeWeekends BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL,
    CreatedBy UNIQUEIDENTIFIER NOT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy UNIQUEIDENTIFIER NULL
);

-- Indexes
CREATE INDEX IX_SlaConfiguration_Society_IsActive ON SlaConfigurations(SocietyId, IsActive);
CREATE INDEX IX_SlaConfiguration_Society_Category_Urgency ON SlaConfigurations(SocietyId, CategoryId, Urgency);
CREATE INDEX IX_SlaConfiguration_Society_Priority ON SlaConfigurations(SocietyId, Priority);
```

### SlaBreachEvents Table

```sql
CREATE TABLE SlaBreachEvents (
    BreachEventId UNIQUEIDENTIFIER PRIMARY KEY,
    ComplaintId UNIQUEIDENTIFIER NOT NULL,
    SlaConfigurationId UNIQUEIDENTIFIER NOT NULL,
    BreachType NVARCHAR(30) NOT NULL,
    OccurredAt DATETIME2 NOT NULL,
    TargetTime DATETIME2 NOT NULL,
    HoursOverdue FLOAT NOT NULL,
    ActionTaken NVARCHAR(50) NOT NULL DEFAULT 'None',
    EscalationLevelTriggered INT NULL,
    EscalatedToUserId UNIQUEIDENTIFIER NULL,
    NotificationsSent BIT NOT NULL DEFAULT 0,
    NotificationDetails NVARCHAR(500) NULL,
    IsAcknowledged BIT NOT NULL DEFAULT 0,
    AcknowledgedBy UNIQUEIDENTIFIER NULL,
    AcknowledgedAt DATETIME2 NULL
);

-- Indexes
CREATE INDEX IX_SlaBreachEvent_ComplaintId ON SlaBreachEvents(ComplaintId);
CREATE INDEX IX_SlaBreachEvent_BreachType_OccurredAt ON SlaBreachEvents(BreachType, OccurredAt);
CREATE INDEX IX_SlaBreachEvent_IsAcknowledged ON SlaBreachEvents(IsAcknowledged);
```

## Best Practices

1. **Define Default SLA**: Always have at least one SLA with `urgency = "All"` and `categoryId = null`
2. **Set Appropriate Escalation Targets**: Configure escalation users for each level
3. **Monitor Dashboard**: Regularly review SLA compliance metrics
4. **Acknowledge Breaches**: Track and acknowledge breaches for audit purposes
5. **Use Business Hours**: Enable for non-24/7 support operations
6. **Balance SLA Targets**: Set realistic targets based on team capacity

## Error Responses

### 400 Bad Request

```json
{
  "message": "SLA configuration with this name already exists"
}
```

```json
{
  "message": "Cannot escalate closed or resolved complaint"
}
```

### 404 Not Found

```json
{
  "message": "SLA configuration not found"
}
```

```json
{
  "message": "Complaint not found"
}
```
