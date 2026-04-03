# Data Retention Policies API Documentation

## Overview

The Data Retention Policies API provides comprehensive data lifecycle management for regulatory compliance, including 15-year retention for financial/compliance records, blob storage lifecycle rules, and legal hold capabilities.

## Key Features

- **Policy-based retention** with configurable retention periods (up to 15+ years)
- **Legal/compliance holds** to prevent deletion during investigations
- **Blob storage lifecycle rules** for tiered storage management
- **Automatic enforcement** via background service
- **Manual execution** with preview capability
- **Compliance reporting** and dashboard analytics

## Standard Retention Periods

| Category | Default Period | Regulatory Reference |
|----------|----------------|---------------------|
| Financial Records | 15 years (5475 days) | Financial Records Act |
| Compliance Records | 15 years (5475 days) | Compliance Requirements |
| Audit Logs | 7 years (2555 days) | Security Audit Requirements |
| Operational Records | 3 years (1095 days) | - |
| Visitor Records | 2 years (730 days) | - |
| Session Data | 90 days | - |
| Temporary Files | 7 days | - |

## Configuration

### appsettings.json

```json
{
  "DataRetentionSettings": {
    "EnableAutomaticEnforcement": true,
    "EnforcementSchedule": "0 2 * * *",
    "BatchSize": 1000,
    "MaxConcurrentPolicies": 3,
    "EnableNotifications": true,
    "DefaultArchiveContainer": "retention-archive",
    "EnableAuditLogging": true,
    "DefaultPeriods": {
      "FinancialRecordsDays": 5475,
      "ComplianceRecordsDays": 5475,
      "AuditLogsDays": 2555,
      "OperationalRecordsDays": 1095,
      "VisitorRecordsDays": 730,
      "SessionDataDays": 90,
      "TemporaryFilesDays": 7
    }
  }
}
```

## API Endpoints

### Policy Management

#### Create Policy
```http
POST /api/DataRetention/policies
Authorization: Bearer {token}
Content-Type: application/json

{
  "societyId": "guid-optional",
  "policyName": "Financial Records Retention",
  "description": "Retain all financial records for 15 years",
  "entityType": "Bill",
  "category": "Financial",
  "retentionDays": 5475,
  "regulatoryReference": "Financial Records Act",
  "actionAfterRetention": "Archive",
  "archiveLocation": "retention-archive/financial",
  "createBackupBeforeAction": true,
  "notificationDaysBeforeAction": 30,
  "notificationRecipients": "admin@society.com",
  "dateFieldName": "CreatedAt",
  "priority": 100
}
```

**Response (201 Created):**
```json
{
  "policyId": "guid",
  "policyName": "Financial Records Retention",
  "entityType": "Bill",
  "category": "Financial",
  "retentionDays": 5475,
  "retentionYears": 15.0,
  "actionAfterRetention": "Archive",
  "isActive": true,
  "isSystemDefault": false,
  "createdAt": "2024-01-15T10:00:00Z"
}
```

#### Get Policies
```http
GET /api/DataRetention/policies?category=Financial&isActive=true&page=1&pageSize=20
Authorization: Bearer {token}
```

**Response:**
```json
{
  "policies": [
    {
      "policyId": "guid",
      "policyName": "Financial Records Retention",
      "entityType": "Bill",
      "category": "Financial",
      "retentionDays": 5475,
      "retentionYears": 15.0,
      "lastExecutedAt": "2024-01-15T02:00:00Z",
      "lastExecutionRecordCount": 150,
      "nextScheduledExecution": "2024-01-16T02:00:00Z"
    }
  ],
  "totalCount": 15,
  "page": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

#### Update Policy
```http
PUT /api/DataRetention/policies/{policyId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "retentionDays": 5840,
  "notificationDaysBeforeAction": 45
}
```

#### Delete Policy
```http
DELETE /api/DataRetention/policies/{policyId}
Authorization: Bearer {token}
```

#### Toggle Policy Status
```http
PATCH /api/DataRetention/policies/{policyId}/status?isActive=false
Authorization: Bearer {token}
```

### Blob Lifecycle Rules

#### Create Blob Lifecycle Rule
```http
POST /api/DataRetention/blob-rules
Authorization: Bearer {token}
Content-Type: application/json

{
  "ruleName": "Document Archive Rule",
  "containerName": "documents",
  "blobPrefix": "financial/",
  "moveToCoolAfterDays": 90,
  "moveToArchiveAfterDays": 365,
  "deleteAfterDays": 5475,
  "enableVersioning": true,
  "deleteVersionsAfterDays": 365,
  "enableSoftDelete": true,
  "softDeleteRetentionDays": 30
}
```

**Response (201 Created):**
```json
{
  "ruleId": "guid",
  "ruleName": "Document Archive Rule",
  "containerName": "documents",
  "moveToCoolAfterDays": 90,
  "moveToArchiveAfterDays": 365,
  "deleteAfterDays": 5475,
  "isActive": true
}
```

#### Get Blob Lifecycle Rules
```http
GET /api/DataRetention/blob-rules?societyId=guid
Authorization: Bearer {token}
```

### Legal Holds

#### Create Legal Hold
```http
POST /api/DataRetention/holds
Authorization: Bearer {token}
Content-Type: application/json

{
  "holdName": "Audit Investigation 2024",
  "holdType": "Legal",
  "entityType": "Bill",
  "entityIds": "[\"guid1\", \"guid2\"]",
  "reason": "Tax audit investigation pending",
  "caseReference": "AUDIT-2024-001",
  "endDate": "2025-12-31T23:59:59Z"
}
```

**Response (201 Created):**
```json
{
  "holdId": "guid",
  "holdName": "Audit Investigation 2024",
  "holdType": "Legal",
  "entityType": "Bill",
  "caseReference": "AUDIT-2024-001",
  "startDate": "2024-01-15T10:00:00Z",
  "endDate": "2025-12-31T23:59:59Z",
  "isActive": true,
  "placedByName": "Admin User",
  "daysActive": 0
}
```

#### Release Legal Hold
```http
POST /api/DataRetention/holds/{holdId}/release
Authorization: Bearer {token}
Content-Type: application/json

{
  "releaseReason": "Investigation completed, no issues found"
}
```

#### Check Entity Hold Status
```http
GET /api/DataRetention/holds/check?entityType=Bill&entityId=guid
Authorization: Bearer {token}
```

**Response:**
```json
{
  "entityType": "Bill",
  "entityId": "guid",
  "isOnHold": true
}
```

### Manual Execution

#### Execute Policy (Preview or Actual)
```http
POST /api/DataRetention/execute
Authorization: Bearer {token}
Content-Type: application/json

{
  "policyId": "guid",
  "previewOnly": true,
  "maxRecords": 100,
  "customCutoffDate": "2022-01-01T00:00:00Z"
}
```

**Response:**
```json
{
  "executionId": "guid",
  "policyId": "guid",
  "policyName": "Audit Log Retention",
  "isPreview": true,
  "startedAt": "2024-01-15T10:00:00Z",
  "status": "PreviewCompleted",
  "recordsFound": 1250,
  "recordsProcessed": 0,
  "bytesProcessed": 0,
  "message": "Preview completed. Found 1250 records eligible for deletion.",
  "previewRecords": [
    {
      "entityId": "guid",
      "entityType": "AuditLog",
      "recordDate": "2020-01-15T10:00:00Z",
      "ageInDays": 1461,
      "action": "Delete",
      "description": "Login - Authentication"
    }
  ]
}
```

#### Get Execution Logs
```http
GET /api/DataRetention/executions?status=Completed&page=1&pageSize=20
Authorization: Bearer {token}
```

**Response:**
```json
{
  "logs": [
    {
      "executionId": "guid",
      "policyName": "Audit Log Retention",
      "startedAt": "2024-01-15T02:00:00Z",
      "completedAt": "2024-01-15T02:15:00Z",
      "duration": "00:15:00",
      "status": "Completed",
      "totalRecordsProcessed": 5000,
      "recordsDeleted": 5000,
      "bytesProcessed": 15000000,
      "bytesProcessedFormatted": "14.31 MB"
    }
  ],
  "totalCount": 30,
  "summary": {
    "totalExecutions": 30,
    "successfulExecutions": 28,
    "failedExecutions": 2,
    "totalRecordsProcessed": 125000,
    "totalRecordsDeleted": 100000,
    "totalRecordsArchived": 25000,
    "totalBytesProcessed": 500000000
  }
}
```

### Dashboard & Analytics

#### Get Retention Dashboard
```http
GET /api/DataRetention/dashboard?societyId=guid
Authorization: Bearer {token}
```

**Response:**
```json
{
  "totalPolicies": 20,
  "activePolicies": 18,
  "activeHolds": 2,
  "blobLifecycleRules": 5,
  "categorySummary": {
    "financialPolicies": 6,
    "compliancePolicies": 4,
    "operationalPolicies": 5,
    "auditPolicies": 2,
    "personalDataPolicies": 2,
    "documentPolicies": 1
  },
  "upcomingActions": [
    {
      "policyId": "guid",
      "policyName": "Visitor Records Cleanup",
      "entityType": "Visitor",
      "action": "Delete",
      "scheduledDate": "2024-01-20T02:00:00Z",
      "estimatedRecordCount": 500,
      "daysUntilAction": 5
    }
  ],
  "recentExecutions": [
    {
      "executionId": "guid",
      "policyName": "Session Cleanup",
      "executedAt": "2024-01-15T02:00:00Z",
      "status": "Completed",
      "recordsProcessed": 1500
    }
  ],
  "complianceStatus": {
    "isCompliant": false,
    "totalRequirements": 10,
    "metRequirements": 8,
    "issues": [
      {
        "severity": "High",
        "category": "Financial",
        "description": "No active retention policy for Payments",
        "recommendation": "Create a retention policy for Payment with 15 year retention."
      }
    ]
  }
}
```

#### Get Supported Entity Types
```http
GET /api/DataRetention/entity-types
Authorization: Bearer {token}
```

**Response:**
```json
{
  "entityTypes": [
    {
      "entityType": "Bill",
      "displayName": "Bills",
      "category": "Financial",
      "defaultRetentionDays": 5475,
      "regulatoryRequirement": "Financial Records Act",
      "hasActivePolicy": true,
      "isOnHold": false,
      "totalRecords": 15000,
      "recordsEligibleForRetention": 150
    },
    {
      "entityType": "AuditLog",
      "displayName": "Audit Logs",
      "category": "Audit",
      "defaultRetentionDays": 2555,
      "regulatoryRequirement": "Compliance Audit Requirements",
      "hasActivePolicy": true,
      "isOnHold": false
    }
  ]
}
```

#### Generate Compliance Report
```http
POST /api/DataRetention/reports/compliance
Authorization: Bearer {token}
Content-Type: application/json

{
  "societyId": "guid",
  "startDate": "2024-01-01T00:00:00Z",
  "endDate": "2024-01-31T23:59:59Z",
  "category": "Financial",
  "includeDetails": true
}
```

**Response:**
```json
{
  "generatedAt": "2024-01-15T10:00:00Z",
  "reportPeriodStart": "2024-01-01T00:00:00Z",
  "reportPeriodEnd": "2024-01-31T23:59:59Z",
  "societyName": "Sunrise Apartments",
  "overview": {
    "totalPolicies": 6,
    "compliantPolicies": 5,
    "nonCompliantPolicies": 1,
    "compliancePercentage": 83.3,
    "totalExecutions": 30,
    "successfulExecutions": 28,
    "failedExecutions": 2,
    "totalRecordsProcessed": 5000,
    "totalBytesReclaimed": 50000000
  },
  "policyDetails": [
    {
      "policyId": "guid",
      "policyName": "Bills Retention",
      "entityType": "Bill",
      "category": "Financial",
      "retentionDays": 5475,
      "isCompliant": true,
      "complianceStatus": "Compliant",
      "lastExecution": "2024-01-15T02:00:00Z"
    }
  ],
  "activeHolds": [
    {
      "holdId": "guid",
      "holdName": "Tax Audit 2024",
      "holdType": "Legal",
      "entityType": "Bill",
      "startDate": "2024-01-10T00:00:00Z",
      "daysActive": 5
    }
  ],
  "recommendations": [
    "Review and address non-compliant policies immediately.",
    "Review active legal holds - consider releasing holds that are no longer needed."
  ]
}
```

### System Operations

#### Get Standard Retention Periods
```http
GET /api/DataRetention/standard-periods
Authorization: Bearer {token}
```

**Response:**
```json
{
  "periods": {
    "financialRecordsDays": 5475,
    "complianceRecordsDays": 5475,
    "auditLogsDays": 2555,
    "operationalRecordsDays": 1095,
    "visitorRecordsDays": 730,
    "sessionDataDays": 90,
    "temporaryFilesDays": 7
  },
  "summary": {
    "financialRecordsYears": 15,
    "complianceRecordsYears": 15,
    "auditLogsYears": 7,
    "operationalRecordsYears": 3,
    "visitorRecordsYears": 2
  }
}
```

#### Seed Default Policies
```http
POST /api/DataRetention/seed-defaults
Authorization: Bearer {token}
```

## Supported Entity Types

| Entity Type | Category | Default Retention | Actions |
|------------|----------|-------------------|---------|
| Bill | Financial | 15 years | Archive |
| Payment | Financial | 15 years | Archive |
| Receipt | Financial | 15 years | Archive |
| Expense | Financial | 15 years | Archive |
| UnitLedger | Financial | 15 years | Archive |
| OfflinePayment | Financial | 15 years | Archive |
| AuditLog | Audit | 7 years | Delete |
| LoginHistory | Audit | 7 years | Delete |
| Complaint | Compliance | 15 years | Archive |
| Visitor | Operational | 2 years | Delete/Anonymize |
| Delivery | Operational | 2 years | Delete |
| Announcement | Operational | 3 years | Delete |
| EmergencyAlert | Compliance | 15 years | Archive |
| RefreshToken | Session | 90 days | Delete |
| FailedLoginAttempt | Session | 90 days | Delete |

## Retention Actions

| Action | Description |
|--------|-------------|
| Delete | Permanently remove records |
| Archive | Move to archive storage (blob) |
| Anonymize | Replace PII with anonymized values |

## Hold Types

| Type | Purpose |
|------|---------|
| Legal | Court orders, litigation holds |
| Compliance | Regulatory investigations |
| Investigation | Internal investigations |
| Audit | External/internal audits |

## Background Services

### DataRetentionBackgroundService
- Runs daily at 2:00 AM UTC
- Enforces all active retention policies
- Respects legal holds
- Sends notifications before major actions
- Logs all executions for audit trail

### DataRetentionPolicySeedingService
- Runs once at startup
- Creates default retention policies for all entity types
- Ensures baseline compliance

## Security

| Endpoint | Required Policy |
|----------|-----------------|
| Policy CRUD | SuperAdminOnly |
| Blob Rules CRUD | SuperAdminOnly |
| Legal Holds | SuperAdminOnly |
| Execute Policy | SuperAdminOnly |
| Dashboard/Reports | AdminRoles |
| Entity Types | AdminRoles |

## Error Codes

| Code | Description |
|------|-------------|
| 400 | Invalid request or policy validation failed |
| 401 | Authentication required |
| 403 | Insufficient permissions |
| 404 | Policy/Hold/Rule not found |
| 409 | Cannot delete system default policy |

## Best Practices

1. **Always use preview mode** before executing policies on production data
2. **Enable backups** for financial and compliance records before deletion
3. **Set notification days** to alert stakeholders before major retention actions
4. **Use legal holds** proactively when litigation is anticipated
5. **Review compliance reports** monthly to identify gaps
6. **Configure blob lifecycle rules** to optimize storage costs
7. **Monitor execution logs** for failures and address promptly

## Compliance Notes

- Financial records require 15-year retention per regulatory requirements
- Audit logs should be retained for at least 7 years
- Personal data (visitor records) can be anonymized instead of deleted
- Legal holds override all retention policies
- All retention actions are logged in the audit trail
