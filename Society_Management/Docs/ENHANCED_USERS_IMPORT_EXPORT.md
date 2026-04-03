# Enhanced Users Import/Export System

This document describes the enhanced Users Import/Export system with comprehensive tracking, history management, and monitoring capabilities for the Society Management platform.

## Overview

The enhanced import/export system provides:
- **Comprehensive Import History Tracking** - Complete audit trail of all import operations
- **Background Processing** - Efficient handling of large datasets
- **Statistical Analytics** - Detailed insights into import patterns and success rates
- **Automated Cleanup** - Maintenance of historical data
- **Enhanced Error Reporting** - Detailed error tracking and analysis
- **Progress Monitoring** - Real-time import progress tracking

## New Endpoints

### Import History Management

| Method | Endpoint | Description | Authorization |
|--------|----------|-------------|---------------|
| GET | `/users/import/history` | Get import history | AdminRoles |
| GET | `/users/import/history/{importId}` | Get detailed import record | AdminRoles |
| GET | `/users/import/stats` | Get import statistics | AdminRoles |

## Enhanced Features

### 1. Import History Tracking

Every import operation is now comprehensively tracked with:

**Database Entity: `ImportHistory`**
- **ImportId**: Unique identifier for tracking operations
- **SocietyId**: Society scope for the import
- **ImportedBy**: Admin who performed the import
- **ImportType**: Type of operation (USER_IMPORT, USER_EXPORT)
- **Status**: Current status (PROCESSING, COMPLETED, FAILED, CANCELLED)
- **File Information**: Original filename and file size
- **Record Counts**: Total, processed, successful, and failed records
- **Timing**: Start time, completion time, and duration
- **Detailed Results**: JSON storage of import results and errors
- **Import Settings**: Configuration used for the import

### 2. Statistical Analytics

**Import Statistics Include:**
```json
{
  "totalImports": 150,
  "successfulImports": 142,
  "failedImports": 8,
  "totalUsersImported": 12450,
  "totalErrors": 235,
  "successRate": 94.67,
  "averageDurationMinutes": 3.2,
  "largestImport": {
    "totalRecords": 500,
    "fileName": "bulk_users_tower_a.csv",
    "importedAt": "2024-01-15T10:00:00Z"
  },
  "recentActivity": [
    {
      "importId": "abc123",
      "status": "COMPLETED", 
      "totalRecords": 45,
      "importedAt": "2024-01-15T14:30:00Z"
    }
  ]
}
```

### 3. Enhanced Progress Tracking

**Real-time Progress Updates:**
- Processing status with detailed progress percentage
- Live count updates for successful/failed imports
- Error accumulation during processing
- Estimated completion time
- Memory usage optimization for large files

### 4. Background Cleanup Service

**Automated Maintenance:**
- Configurable retention period (default: 90 days)
- Daily cleanup of old import history records
- Performance optimization to prevent database bloat
- Comprehensive logging of cleanup operations

### 5. Advanced Error Handling

**Multi-level Error Reporting:**
- **Row-level errors**: Specific field validation failures
- **System-level errors**: Database or service failures
- **Configuration errors**: Invalid import settings
- **Permission errors**: Access control violations

**Error Storage:**
```json
{
  "errors": [
    {
      "rowNumber": 5,
      "fieldName": "Mobile",
      "fieldValue": "123",
      "errorMessage": "Mobile number must be at least 10 digits",
      "record": { "fullName": "John Doe", "mobile": "123" }
    }
  ],
  "systemErrors": [
    "Database connection timeout",
    "File parsing error"
  ]
}
```

## API Documentation

### Get Import History

**GET** `/users/import/history?take=20`

Returns paginated list of import operations for the current user's scope.

**Response:**
```json
[
  {
    "importHistoryId": "guid",
    "importId": "abc123-def456",
    "societyId": "guid", 
    "societyName": "Green Valley Society",
    "importedBy": "guid",
    "importedByUserName": "admin@society.com",
    "importType": "USER_IMPORT",
    "fileName": "users_batch_1.csv",
    "fileSize": 15360,
    "status": "COMPLETED",
    "totalRecords": 25,
    "successfulRecords": 23,
    "failedRecords": 2,
    "startedAt": "2024-01-15T10:00:00Z",
    "completedAt": "2024-01-15T10:02:30Z",
    "duration": "00:02:30"
  }
]
```

### Get Import Details

**GET** `/users/import/history/{importId}`

Returns comprehensive details for a specific import operation.

**Response:**
```json
{
  "importHistoryId": "guid",
  "importId": "abc123-def456",
  "status": "COMPLETED",
  "importSettings": {
    "updateExistingUsers": true,
    "sendWelcomeNotifications": false,
    "assignDefaultRole": true
  },
  "importResults": {
    "message": "Import completed successfully",
    "updatedUsers": 5,
    "importedUsers": [
      {
        "rowNumber": 2,
        "userId": "guid",
        "fullName": "John Doe",
        "mobile": "9876543210",
        "isUpdate": false,
        "assignedRoles": ["Resident"]
      }
    ],
    "totalImportedUsers": 23
  },
  "errorDetails": [
    {
      "rowNumber": 5,
      "fieldName": "Email",
      "fieldValue": "invalid-email",
      "errorMessage": "Invalid email format"
    }
  ]
}
```

### Get Import Statistics

**GET** `/users/import/stats?fromDate=2024-01-01&toDate=2024-01-31`

Returns comprehensive statistics for import operations within the specified period.

**Query Parameters:**
- `fromDate` (optional): Start date for statistics
- `toDate` (optional): End date for statistics

## Business Rules

### Access Control
1. **SuperAdmin**: Can view import history across all societies
2. **SocietyAdmin**: Can view only their society's import history
3. **Data Isolation**: Complete separation between societies
4. **Audit Trail**: All access is logged for compliance

### Data Retention
1. **History Retention**: 90 days by default (configurable)
2. **Detailed Results**: Limited to prevent excessive storage
3. **Error Details**: Up to 50 errors per import stored
4. **Progress Cleanup**: In-memory progress data cleaned after completion

### Performance Optimization
1. **Batch Processing**: Large imports processed in chunks
2. **Memory Management**: Streaming for large CSV files  
3. **Database Indexing**: Optimized queries for history retrieval
4. **Background Processing**: Non-blocking import operations

## Integration Examples

### Frontend Dashboard Integration

**Import History Widget:**
```javascript
// Get recent import history
fetch('/users/import/history?take=5')
  .then(response => response.json())
  .then(history => {
    // Display recent imports with status indicators
    history.forEach(import => {
      displayImportCard(import);
    });
  });

// Get import statistics for dashboard
fetch('/users/import/stats?fromDate=2024-01-01')
  .then(response => response.json())
  .then(stats => {
    updateDashboardMetrics(stats);
  });
```

**Real-time Progress Tracking:**
```javascript
// Monitor import progress
function trackImportProgress(importId) {
  const interval = setInterval(async () => {
    const response = await fetch(`/users/import/${importId}/progress`);
    const progress = await response.json();
    
    updateProgressBar(progress.progressPercentage);
    updateStatusText(progress.status);
    
    if (progress.status === 'COMPLETED' || progress.status === 'FAILED') {
      clearInterval(interval);
      showFinalResult(progress);
    }
  }, 2000); // Poll every 2 seconds
}
```

### Administrative Monitoring

**Daily Import Summary:**
```bash
# Get daily statistics
curl -X GET "/users/import/stats?fromDate=2024-01-15&toDate=2024-01-15" \
  -H "Authorization: Bearer ${TOKEN}"

# Monitor failed imports
curl -X GET "/users/import/history?take=50" \
  -H "Authorization: Bearer ${TOKEN}" | \
  jq '.[] | select(.status == "FAILED")'
```

### Error Analysis

**Common Error Patterns:**
```sql
-- Query to analyze common import errors (database admin tool)
SELECT 
  JSON_VALUE(ErrorDetails, '$.errors[0].fieldName') as ErrorField,
  COUNT(*) as ErrorCount,
  AVG(FailedRecords) as AvgFailedRecords
FROM ImportHistory 
WHERE Status = 'COMPLETED' 
  AND ErrorDetails IS NOT NULL
  AND StartedAt >= '2024-01-01'
GROUP BY JSON_VALUE(ErrorDetails, '$.errors[0].fieldName')
ORDER BY ErrorCount DESC;
```

## Monitoring & Alerts

### Key Metrics to Monitor

1. **Success Rate**: Should remain above 95%
2. **Processing Time**: Average should be under 5 minutes for 100 records
3. **Error Rate**: Sudden spikes indicate data quality issues
4. **File Size Trends**: Monitor for unusually large imports
5. **Failed Import Frequency**: Multiple failures may indicate system issues

### Recommended Alerts

```yaml
# Example monitoring alerts (pseudo-YAML)
alerts:
  - name: "High Import Failure Rate"
    condition: "import_failure_rate > 10% in last hour"
    action: "notify_admin_team"
  
  - name: "Long Running Import"
    condition: "import_duration > 30 minutes"
    action: "check_system_resources"
    
  - name: "Large Error Count"
    condition: "failed_records > 50 in single import"
    action: "review_data_quality"
```

## Troubleshooting Guide

### Common Issues and Solutions

**1. High Memory Usage During Import**
- **Cause**: Large CSV files being loaded entirely into memory
- **Solution**: Implemented streaming CSV parser in enhanced version
- **Monitor**: Track memory usage during import operations

**2. Import Timeout**
- **Cause**: Processing large datasets synchronously
- **Solution**: Enhanced version uses background processing
- **Monitor**: Track import duration and set appropriate timeouts

**3. Database Lock Issues**
- **Cause**: Multiple concurrent imports affecting same society
- **Solution**: Implement import queuing (future enhancement)
- **Workaround**: Stagger import operations

**4. Failed Unit Assignment**
- **Cause**: Missing building/wing references
- **Solution**: Enhanced validation in import preprocessing
- **Prevention**: Include building validation in CSV template

## Future Enhancements

### Planned Features

1. **Asynchronous Processing Queue**
   - Background job processing for large imports
   - Priority queuing for admin operations
   - Retry mechanism for failed imports

2. **Advanced Data Validation**
   - Custom validation rules per society
   - Data quality scoring
   - Duplicate detection across imports

3. **Enhanced Notifications**
   - Email/SMS notifications for import completion
   - Slack/Teams integration for admin teams
   - Customizable notification preferences

4. **Data Migration Tools**
   - Export/import between societies
   - Data transformation utilities
   - Backup and restore functionality

5. **Reporting Dashboard**
   - Visual analytics for import trends
   - Data quality metrics
   - Performance optimization recommendations

## Security Considerations

### Data Protection
- **PII Handling**: Personal data is handled according to privacy policies
- **Access Logging**: All import operations are audited
- **Data Encryption**: Import files are processed securely
- **Retention Policies**: Historical data follows retention guidelines

### Access Control
- **Role-based Permissions**: Only admin users can perform imports
- **Society Isolation**: Complete data separation between societies
- **Activity Monitoring**: All admin actions are tracked
- **Session Management**: Import operations tied to authenticated sessions

This enhanced import/export system provides enterprise-grade capabilities for managing user data at scale while maintaining security, performance, and comprehensive audit trails.