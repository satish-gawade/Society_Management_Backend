# Audit Log Middleware API Documentation

## Overview

The Audit Log system provides comprehensive tracking of all user actions for security, compliance, and traceability purposes. It captures who performed what action, when, and from where, with automatic risk assessment and alerting capabilities.

## Architecture

### Components

1. **AuditLogMiddleware** - Captures HTTP requests/responses automatically
2. **AuditLogService** - Persists and queries audit logs
3. **AuditLogCleanupService** - Background service for log retention
4. **AuditLogsController** - API endpoints for querying and managing logs

### Data Flow

```
HTTP Request → Middleware → Controller → Response
                  ↓
              AuditLog
                  ↓
            ┌─────┴─────┐
            ↓           ↓
       Database     ILogger
                   (App Insights)
```

## Base URL

```
/api/audit-logs                           # System-wide (admin only)
/api/societies/{societyId}/audit-logs     # Society-scoped
```

## Authentication

All endpoints require JWT Bearer token authentication.

---

## Endpoints

### 1. Search Audit Logs

Search and filter audit logs with pagination.

**Endpoint:** `GET /api/societies/{societyId}/audit-logs`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| StartDate | DateTime | Filter logs from this date |
| EndDate | DateTime | Filter logs until this date |
| UserId | Guid | Filter by specific user |
| UserEmail | string | Filter by user email (partial match) |
| ActionType | string | Filter by action (Create, Read, Update, Delete, Login, etc.) |
| EntityType | string | Filter by entity type (User, Bill, Payment, etc.) |
| EntityId | Guid | Filter by specific entity |
| HttpMethod | string | Filter by HTTP method (GET, POST, PUT, DELETE) |
| RequestPath | string | Filter by request path (partial match) |
| ResponseStatusCode | int | Filter by status code |
| IsSuccess | bool | Filter successful/failed requests |
| RiskLevel | string | Filter by risk (Low, Medium, High, Critical) |
| Category | string | Filter by category (Authentication, Security, Financial, etc.) |
| IpAddress | string | Filter by IP address |
| CorrelationId | string | Filter by correlation ID |
| RequiresReview | bool | Filter logs requiring review |
| ReviewStatus | string | Filter by review status |
| SearchTerm | string | Full-text search |
| SortBy | string | Sort field (Timestamp, User, Action, Duration, Risk) |
| SortOrder | string | Sort order (Asc, Desc) |
| PageNumber | int | Page number (default: 1) |
| PageSize | int | Page size (default: 50, max: 100) |

**Response:**
```json
{
  "success": true,
  "data": {
    "logs": [
      {
        "auditLogId": "guid",
        "societyId": "guid",
        "societyName": "Green Valley Society",
        "userId": "guid",
        "userName": "John Doe",
        "userEmail": "john@example.com",
        "userRole": "SocietyAdmin",
        "actionType": "Update",
        "entityType": "User",
        "entityId": "guid",
        "httpMethod": "PUT",
        "requestPath": "/api/users/guid",
        "queryString": null,
        "responseStatusCode": 200,
        "durationMs": 125,
        "ipAddress": "192.168.1.100",
        "userAgent": "Mozilla/5.0...",
        "deviceType": "Desktop",
        "clientName": "Chrome",
        "operatingSystem": "Windows",
        "correlationId": "abc-123",
        "geoLocation": null,
        "isSuccess": true,
        "errorMessage": null,
        "riskLevel": "Medium",
        "requiresReview": false,
        "reviewStatus": null,
        "category": "Security",
        "subCategory": null,
        "tags": [],
        "timestamp": "2024-12-18T10:30:00Z"
      }
    ],
    "totalCount": 1250,
    "pageNumber": 1,
    "pageSize": 50,
    "totalPages": 25,
    "summary": {
      "totalLogs": 1250,
      "successCount": 1200,
      "failureCount": 50,
      "highRiskCount": 15,
      "criticalRiskCount": 2,
      "pendingReviewCount": 5,
      "uniqueUsers": 45,
      "uniqueIpAddresses": 30,
      "averageResponseTimeMs": 85.5,
      "byActionType": {
        "Create": 250,
        "Read": 800,
        "Update": 150,
        "Delete": 50
      },
      "byCategory": {
        "General": 600,
        "Authentication": 300,
        "Security": 150,
        "Financial": 200
      }
    },
    "generatedAt": "2024-12-18T18:00:00Z"
  }
}
```

---

### 2. Get Audit Log Details

Get detailed information about a specific audit log entry.

**Endpoint:** `GET /api/audit-logs/{auditLogId}`

**Response:**
```json
{
  "success": true,
  "data": {
    "auditLogId": "guid",
    "societyId": "guid",
    "userId": "guid",
    "userName": "John Doe",
    "userEmail": "john@example.com",
    "userRole": "SocietyAdmin",
    "actionType": "Update",
    "entityType": "User",
    "entityId": "guid",
    "httpMethod": "PUT",
    "requestPath": "/api/users/guid",
    "queryString": null,
    "requestBody": "{\"email\": \"new@example.com\"}",
    "responseStatusCode": 200,
    "responseSummary": "{\"success\": true}",
    "durationMs": 125,
    "ipAddress": "192.168.1.100",
    "userAgent": "Mozilla/5.0...",
    "deviceType": "Desktop",
    "clientName": "Chrome",
    "operatingSystem": "Windows",
    "correlationId": "abc-123",
    "sessionId": "session-xyz",
    "geoLocation": null,
    "additionalData": null,
    "oldValues": "{\"email\": \"old@example.com\"}",
    "newValues": "{\"email\": \"new@example.com\"}",
    "changedProperties": ["email"],
    "isSuccess": true,
    "errorMessage": null,
    "exceptionDetails": null,
    "riskLevel": "Medium",
    "requiresReview": false,
    "reviewStatus": null,
    "reviewedByName": null,
    "reviewedAt": null,
    "reviewNotes": null,
    "category": "Security",
    "subCategory": null,
    "tags": [],
    "timestamp": "2024-12-18T10:30:00Z",
    "serverInstance": "server-01",
    "appVersion": "1.0.0"
  }
}
```

---

### 3. Get User Activity Summary

Get activity summary for a specific user.

**Endpoint:** `GET /api/users/{userId}/activity`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| startDate | DateTime | Start date (default: 30 days ago) |
| endDate | DateTime | End date (default: today) |

**Response:**
```json
{
  "success": true,
  "data": {
    "userId": "guid",
    "userName": "John Doe",
    "userEmail": "john@example.com",
    "totalActions": 450,
    "successfulActions": 445,
    "failedActions": 5,
    "highRiskActions": 3,
    "firstActivity": "2024-12-01T08:00:00Z",
    "lastActivity": "2024-12-18T17:30:00Z",
    "uniqueIpAddresses": ["192.168.1.100", "10.0.0.50"],
    "deviceTypes": ["Desktop", "Mobile"],
    "actionBreakdown": {
      "Read": 300,
      "Create": 80,
      "Update": 50,
      "Delete": 10,
      "Login": 10
    },
    "recentActions": [...]
  }
}
```

---

### 4. Get Entity Audit Trail

Get complete audit trail for a specific entity.

**Endpoint:** `GET /api/audit-logs/entity/{entityType}/{entityId}`

**Response:**
```json
{
  "success": true,
  "data": {
    "entityType": "User",
    "entityId": "guid",
    "totalChanges": 15,
    "createdAt": "2024-01-15T10:00:00Z",
    "createdBy": "Admin User",
    "lastModifiedAt": "2024-12-18T14:30:00Z",
    "lastModifiedBy": "John Doe",
    "changes": [
      {
        "auditLogId": "guid",
        "timestamp": "2024-12-18T14:30:00Z",
        "actionType": "Update",
        "userName": "John Doe",
        "userEmail": "john@example.com",
        "ipAddress": "192.168.1.100",
        "propertyChanges": [
          {
            "propertyName": "email",
            "oldValue": "old@example.com",
            "newValue": "new@example.com"
          }
        ]
      }
    ]
  }
}
```

---

### 5. Get Security Summary

Get security-focused summary with alerts.

**Endpoint:** `GET /api/societies/{societyId}/audit-logs/security-summary`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| startDate | DateTime | Start date (default: 7 days ago) |
| endDate | DateTime | End date (default: today) |

**Response:**
```json
{
  "success": true,
  "data": {
    "failedLoginAttempts": 25,
    "suspiciousActivities": 8,
    "unauthorizedAccessAttempts": 12,
    "highRiskActions": 15,
    "criticalRiskActions": 2,
    "bulkDataExports": 5,
    "configurationChanges": 10,
    "privilegeEscalations": 3,
    "recentAlerts": [
      {
        "alertId": "guid",
        "alertType": "FailedLogins",
        "severity": "Warning",
        "message": "25 failed login attempts detected",
        "affectedCount": 25,
        "detectedAt": "2024-12-18T18:00:00Z",
        "recommendedAction": "Review login attempts and consider IP blocking",
        "isResolved": false
      }
    ],
    "suspiciousIps": [
      {
        "ipAddress": "203.0.113.50",
        "failedAttempts": 15,
        "totalRequests": 20,
        "associatedUsers": ["user1@example.com"],
        "geoLocation": null,
        "firstSeen": "2024-12-18T10:00:00Z",
        "lastSeen": "2024-12-18T17:30:00Z",
        "riskLevel": "High"
      }
    ],
    "criticalEvents": [...]
  }
}
```

---

### 6. Get Analytics

Get audit log analytics with charts data.

**Endpoint:** `GET /api/societies/{societyId}/audit-logs/analytics`

**Response:**
```json
{
  "success": true,
  "data": {
    "hourlyActivity": [
      {
        "hour": 10,
        "timeSlot": "10:00 - 11:00",
        "totalRequests": 150,
        "successfulRequests": 145,
        "failedRequests": 5,
        "averageResponseTimeMs": 85.5
      }
    ],
    "dailyActivity": [
      {
        "date": "2024-12-18",
        "dayName": "Wednesday",
        "totalRequests": 1500,
        "uniqueUsers": 45,
        "successRate": 96,
        "averageResponseTimeMs": 90.2,
        "highRiskEvents": 3
      }
    ],
    "topEndpoints": [
      {
        "endpoint": "/api/bills",
        "httpMethod": "GET",
        "requestCount": 500,
        "averageResponseTimeMs": 65.0,
        "errorCount": 5,
        "errorRate": 1.0
      }
    ],
    "topUsers": [
      {
        "userId": "guid",
        "userName": "John Doe",
        "userEmail": "john@example.com",
        "actionCount": 200,
        "uniqueEndpoints": 25,
        "mostCommonAction": "Read"
      }
    ],
    "errorBreakdown": [
      {
        "statusCode": 401,
        "statusDescription": "Unauthorized",
        "count": 25,
        "percentage": 2.5,
        "mostCommonEndpoint": "/api/auth/login"
      }
    ],
    "performanceMetrics": {
      "averageResponseTimeMs": 85.5,
      "medianResponseTimeMs": 75,
      "p95ResponseTimeMs": 250,
      "p99ResponseTimeMs": 500,
      "requestsUnder100Ms": 800,
      "requestsUnder500Ms": 950,
      "requestsOver1000Ms": 25,
      "slowRequestsCount": 10
    }
  }
}
```

---

### 7. Review Audit Logs

Mark audit logs as reviewed (for compliance).

**Endpoint:** `POST /api/audit-logs/review`

**Request Body:**
```json
{
  "auditLogIds": ["guid1", "guid2", "guid3"],
  "reviewStatus": "Reviewed",
  "reviewNotes": "Verified as legitimate admin activity"
}
```

**Review Status Values:**
- `Pending` - Awaiting review
- `Reviewed` - Reviewed and cleared
- `Flagged` - Requires further investigation
- `Cleared` - Investigation complete, no issues

**Response:**
```json
{
  "success": true,
  "data": {
    "reviewedCount": 3
  }
}
```

---

### 8. Export Audit Logs

Export audit logs to file.

**Endpoint:** `POST /api/societies/{societyId}/audit-logs/export`

**Request Body:**
```json
{
  "format": "CSV",
  "startDate": "2024-12-01",
  "endDate": "2024-12-31",
  "filters": {
    "actionType": "Update",
    "riskLevel": "High"
  },
  "includeRequestBody": false,
  "includeResponseSummary": false,
  "includeChangeTracking": true,
  "columns": []
}
```

**Supported Formats:**
- `CSV` - Comma-separated values
- `JSON` - JSON format

**Response:**
```json
{
  "success": true,
  "data": {
    "exportId": "guid",
    "fileName": "AuditLogs_20241218.csv",
    "format": "CSV",
    "fileUrl": "https://storage.blob.core.windows.net/audit-logs/...",
    "fileSizeBytes": 125000,
    "recordCount": 1500,
    "generatedAt": "2024-12-18T18:00:00Z",
    "expiresAt": "2024-12-25T18:00:00Z",
    "dateRange": "2024-12-01 to 2024-12-31"
  }
}
```

---

### 9. Download Audit Logs

Direct download of audit logs.

**Endpoint:** `GET /api/societies/{societyId}/audit-logs/download`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| format | string | Export format (CSV, JSON) |
| startDate | DateTime | Start date |
| endDate | DateTime | End date |

**Response:** Binary file download

---

## Risk Level Classification

### Risk Levels

| Level | Description | Examples |
|-------|-------------|----------|
| **Low** | Normal read operations | GET requests, viewing data |
| **Medium** | Data modifications | Creating/updating records |
| **High** | Sensitive operations | User updates, role changes, failed auth |
| **Critical** | High-impact operations | Deleting users, bulk exports, permission changes |

### Automatic Risk Assessment

```
Critical:
- Delete User/Payment/Bill/Society
- Bulk delete operations
- Export sensitive data

High:
- Role assignments
- Permission changes
- Failed auth (401/403)
- Update User/Role/Permission/Setting

Medium:
- Create/Update/Delete operations
- Failed login attempts

Low:
- Read operations
- General API calls
```

---

## Category Classification

| Category | Description |
|----------|-------------|
| **Authentication** | Login, logout, password reset, OTP |
| **Security** | Role/permission management, user updates |
| **Financial** | Bills, payments, expenses, receipts |
| **Configuration** | Settings, maintenance configuration |
| **DataTransfer** | Import/export operations |
| **General** | Other operations |

---

## Configuration

### appsettings.json

```json
{
  "AuditLog": {
    "IsEnabled": true,
    "LogRequestBody": false,
    "LogResponseBody": false,
    "LogQueryStrings": true,
    "ExcludedPaths": ["/health", "/metrics"],
    "ExcludedHttpMethods": ["OPTIONS", "HEAD"],
    "SensitiveFields": ["password", "token", "apikey"],
    "MaxRequestBodyLength": 10000,
    "MaxResponseBodyLength": 5000,
    "RetentionDays": 365,
    "CleanupIntervalHours": 24,
    "EnableAlerts": true
  }
}
```

### Excluded Paths (Default)

- `/health`, `/healthz`, `/ready`
- `/metrics`
- `/swagger`
- `/favicon.ico`
- `/_framework`
- `/api/audit-logs` (prevents recursive logging)
- Static files (`.css`, `.js`, `.png`, etc.)

### Sensitive Fields (Automatically Redacted)

- password, token, secret
- apikey, api_key
- credit_card, cvv, ssn
- otp, pin
- private_key, refresh_token, access_token

---

## Security Features

### 1. Sensitive Data Redaction
- Automatically redacts sensitive fields in request/response bodies
- JSON-aware sanitization
- Regex-based fallback for non-JSON content

### 2. Correlation Tracking
- Automatic correlation ID generation
- Tracks related requests across services
- Supports `X-Correlation-ID` header

### 3. Device Fingerprinting
- User agent parsing
- Device type detection (Desktop, Mobile, Tablet, API)
- Browser and OS identification

### 4. IP Address Tracking
- Supports proxy/load balancer headers
- `X-Forwarded-For` and `X-Real-IP` support
- Direct connection IP fallback

### 5. Alerting System
- Configurable alert conditions
- Email notifications
- Threshold-based rate limiting
- Automatic detection of suspicious patterns

---

## Background Services

### AuditLogCleanupService

- Runs daily (configurable)
- Removes logs older than retention period
- Preserves high-risk and unreviewed logs
- Default retention: 365 days

---

## App Insights Integration

When Application Insights is configured, audit logs are automatically sent as:

1. **Custom Events** - `AuditLog` events with properties
2. **Request Telemetry** - For performance tracking
3. **Structured Logs** - Via ILogger integration

Configure App Insights in `appsettings.json`:
```json
{
  "ApplicationInsights": {
    "ConnectionString": "InstrumentationKey=xxx;..."
  }
}
```

---

## Compliance Use Cases

### 1. SOC 2 Compliance
- Track all data access
- Monitor privileged actions
- Maintain audit trail

### 2. GDPR Compliance
- Track data subject access
- Monitor data exports
- Record consent actions

### 3. Internal Audit
- User activity monitoring
- Change tracking
- Access pattern analysis

### 4. Security Monitoring
- Failed login detection
- Suspicious IP tracking
- Privilege escalation alerts

---

## Error Responses

| Status Code | Error | Description |
|-------------|-------|-------------|
| 400 | Bad Request | Invalid query parameters |
| 401 | Unauthorized | Missing or invalid authentication |
| 403 | Forbidden | Insufficient permissions |
| 404 | Not Found | Audit log not found |
| 500 | Internal Server Error | Server error |

---

## Best Practices

1. **Regular Review** - Review high-risk logs weekly
2. **Alert Configuration** - Set up alerts for critical actions
3. **Retention Policy** - Configure appropriate retention based on compliance needs
4. **Export Schedule** - Regular exports for long-term archival
5. **Access Control** - Limit audit log access to authorized personnel

---

## Change Log

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | 2024-12-18 | Initial release with middleware, service, and cleanup |
