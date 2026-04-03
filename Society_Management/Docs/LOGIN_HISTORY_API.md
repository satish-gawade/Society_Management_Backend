# Login History API

This document describes the Login History APIs that allow administrators to view comprehensive login history and failed attempts for audit and troubleshooting purposes.

## Endpoints Overview

| Method | Endpoint | Description | Authorization |
|--------|----------|-------------|---------------|
| GET | `/auth/logins` | Get paginated login history with filtering | AdminRoles |
| GET | `/auth/logins/stats` | Get login history statistics | AdminRoles |

## Authentication & Authorization

### Required Authorization
- **AdminRoles**: `SuperAdmin`, `SocietyAdmin` roles required for all endpoints

### Society Scoping
- **SuperAdmin**: Can view login history across all societies
- **SocietyAdmin**: Can only view login history for their own society
- All endpoints automatically apply society scoping based on user's role

## API Endpoints

### 1. Get Login History

**GET** `/auth/logins`

Get paginated and filtered login history for audit and troubleshooting purposes.

#### Request

**Query Parameters:**
- `page` (int, optional): Page number (1-based), default: 1
- `pageSize` (int, optional): Records per page (max 100), default: 20
- `userId` (Guid, optional): Filter by specific user ID
- `societyId` (Guid, optional): Filter by society ID (auto-applied for SocietyAdmin)
- `mobile` (string, optional): Filter by mobile number (partial match)
- `email` (string, optional): Filter by email (partial match)
- `loginStatus` (string, optional): Filter by status: SUCCESS, FAILED, BLOCKED, TOKEN_REFRESH, LOGOUT, LOGOUT_ALL
- `loginMethod` (string, optional): Filter by method: OTP, CREDENTIALS, REFRESH_TOKEN
- `deviceType` (string, optional): Filter by device: WEB, MOBILE_ANDROID, MOBILE_IOS
- `fromDate` (DateTime, optional): Start date for date range filter (UTC)
- `toDate` (DateTime, optional): End date for date range filter (UTC)
- `ipAddress` (string, optional): Filter by IP address (exact match)
- `failedAttemptsOnly` (bool, optional): Show only failed attempts, default: false
- `successfulLoginsOnly` (bool, optional): Show only successful logins, default: false

#### Response

**Success Response (200 OK):**
```json
{
  "success": true,
  "message": "Retrieved 15 login history records",
  "page": 1,
  "pageSize": 20,
  "totalRecords": 156,
  "totalPages": 8,
  "loginHistories": [
    {
      "loginHistoryId": "123e4567-e89b-12d3-a456-426614174000",
      "userId": "987fcdeb-51a2-43d7-b789-123456789000",
      "userFullName": "John Doe",
      "societyId": "456e7890-e89b-12d3-a456-426614174001",
      "societyName": "Green Valley Society",
      "mobile": "9876543210",
      "email": "john.doe@email.com",
      "loginStatus": "SUCCESS",
      "failureReason": null,
      "ipAddress": "192.168.1.100",
      "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36",
      "loginMethod": "OTP",
      "deviceType": "WEB",
      "createdAt": "2024-01-15T10:30:00Z",
      "timeAgo": "2 hours ago"
    },
    {
      "loginHistoryId": "234e5678-e89b-12d3-a456-426614174001",
      "userId": null,
      "userFullName": "9876543211",
      "societyId": "456e7890-e89b-12d3-a456-426614174001",
      "societyName": "Green Valley Society",
      "mobile": "9876543211",
      "email": null,
      "loginStatus": "FAILED",
      "failureReason": "Invalid OTP",
      "ipAddress": "192.168.1.101",
      "userAgent": "Mozilla/5.0 (iPhone; CPU iPhone OS 16_0 like Mac OS X)",
      "loginMethod": "OTP",
      "deviceType": "MOBILE_IOS",
      "createdAt": "2024-01-15T10:25:00Z",
      "timeAgo": "2 hours ago"
    }
  ],
  "stats": {
    "totalAttempts": 156,
    "successfulLogins": 120,
    "failedAttempts": 28,
    "blockedAttempts": 8,
    "uniqueUsers": 45,
    "uniqueSocieties": 3,
    "lastSuccessfulLogin": "2024-01-15T10:30:00Z",
    "lastFailedAttempt": "2024-01-15T10:25:00Z",
    "loginMethodBreakdown": {
      "OTP": 140,
      "CREDENTIALS": 12,
      "REFRESH_TOKEN": 4
    },
    "deviceTypeBreakdown": {
      "WEB": 89,
      "MOBILE_ANDROID": 45,
      "MOBILE_IOS": 22
    },
    "loginStatusBreakdown": {
      "SUCCESS": 120,
      "FAILED": 28,
      "BLOCKED": 8
    }
  }
}
```

**Error Response (400 Bad Request):**
```json
{
  "success": false,
  "message": "Invalid society information for current user"
}
```

**Forbidden (403):**
```json
"You can only view login history for your own society"
```

### 2. Get Login History Statistics

**GET** `/auth/logins/stats`

Get comprehensive statistics about login attempts for dashboard displays and reporting.

#### Request

**Query Parameters:**
- `fromDate` (DateTime, optional): Start date for statistics calculation (UTC)
- `toDate` (DateTime, optional): End date for statistics calculation (UTC)

#### Response

**Success Response (200 OK):**
```json
{
  "totalAttempts": 1250,
  "successfulLogins": 980,
  "failedAttempts": 220,
  "blockedAttempts": 50,
  "uniqueUsers": 125,
  "uniqueSocieties": 5,
  "lastSuccessfulLogin": "2024-01-15T10:30:00Z",
  "lastFailedAttempt": "2024-01-15T09:45:00Z",
  "loginMethodBreakdown": {
    "OTP": 1100,
    "CREDENTIALS": 120,
    "REFRESH_TOKEN": 30
  },
  "deviceTypeBreakdown": {
    "WEB": 750,
    "MOBILE_ANDROID": 350,
    "MOBILE_IOS": 150
  },
  "loginStatusBreakdown": {
    "SUCCESS": 980,
    "FAILED": 220,
    "BLOCKED": 50
  }
}
```

## Filter Examples

### Example 1: Get Failed Login Attempts from Last 24 Hours

```bash
GET /auth/logins?failedAttemptsOnly=true&fromDate=2024-01-14T10:00:00Z&pageSize=50
```

### Example 2: Get Login History for Specific User

```bash
GET /auth/logins?userId=987fcdeb-51a2-43d7-b789-123456789000&page=1&pageSize=25
```

### Example 3: Get Mobile App Login Attempts

```bash
GET /auth/logins?deviceType=MOBILE_ANDROID&loginStatus=SUCCESS&fromDate=2024-01-01T00:00:00Z
```

### Example 4: Get Suspicious Login Activity

```bash
GET /auth/logins?loginStatus=BLOCKED&fromDate=2024-01-14T00:00:00Z&pageSize=100
```

### Example 5: Get Credential Login Attempts

```bash
GET /auth/logins?loginMethod=CREDENTIALS&fromDate=2024-01-01T00:00:00Z
```

## Business Rules

### Access Control
1. **SuperAdmin Access**
   - Can view login history across all societies
   - No society scope restrictions applied
   - Can filter by any society ID

2. **SocietyAdmin Access**
   - Can only view login history for their own society
   - Society scope automatically applied to all queries
   - Cannot specify different society ID in filters

### Data Filtering
1. **Date Range Filtering**
   - All dates should be in UTC format
   - `toDate` automatically includes the full day (adds 24 hours)
   - Default range is last 30 days if no dates specified

2. **Text Search**
   - Mobile and email filters support partial matching
   - IP address filter requires exact match
   - All text searches are case-insensitive

3. **Status Filtering**
   - `failedAttemptsOnly` includes FAILED and BLOCKED statuses
   - `successfulLoginsOnly` includes only SUCCESS status
   - These filters are mutually exclusive

### Pagination
1. **Page Size Limits**
   - Maximum page size is 100 records
   - Default page size is 20 records
   - Page numbers are 1-based

2. **Performance Considerations**
   - Queries are optimized with appropriate indexes
   - Large date ranges may have slower response times
   - Statistics are calculated efficiently with aggregations

## Response Data Details

### Login Status Values
- **SUCCESS**: Successful login attempt
- **FAILED**: Failed login due to invalid credentials/OTP
- **BLOCKED**: Login blocked due to account lockout
- **TOKEN_REFRESH**: Token refresh operation
- **LOGOUT**: Single device logout
- **LOGOUT_ALL**: Logout from all devices

### Login Method Values
- **OTP**: Login via OTP verification
- **CREDENTIALS**: Login via username/password
- **REFRESH_TOKEN**: Token refresh operation

### Device Type Values
- **WEB**: Web browser access
- **MOBILE_ANDROID**: Android mobile app
- **MOBILE_IOS**: iOS mobile app
- **MOBILE_OTHER**: Other mobile devices
- **UNKNOWN**: Cannot determine device type

### Time Ago Format
- "Just now" (< 1 minute)
- "5 minutes ago"
- "2 hours ago"
- "3 days ago"
- "2 months ago"
- "1 year ago"

## Statistics Breakdown

### Login Method Breakdown
Shows distribution of login attempts by authentication method, helping identify:
- OTP vs credential usage patterns
- Token refresh frequency
- Authentication method preferences

### Device Type Breakdown
Shows distribution of login attempts by device type, useful for:
- Mobile vs web usage analysis
- Platform-specific security concerns
- User behavior patterns

### Login Status Breakdown
Shows distribution of login attempt outcomes, critical for:
- Security monitoring
- Failed attempt analysis
- System reliability metrics

## Use Cases

### 1. Security Audit
```bash
# Get all failed attempts from suspicious IP
GET /auth/logins?ipAddress=192.168.1.100&failedAttemptsOnly=true&fromDate=2024-01-01T00:00:00Z

# Get blocked attempts for security review
GET /auth/logins?loginStatus=BLOCKED&pageSize=100
```

### 2. Troubleshooting User Issues
```bash
# Get specific user's login history
GET /auth/logins?userId=987fcdeb-51a2-43d7-b789-123456789000

# Get failed attempts for a mobile number
GET /auth/logins?mobile=9876543210&failedAttemptsOnly=true
```

### 3. System Monitoring
```bash
# Get overall statistics for dashboard
GET /auth/logins/stats

# Get statistics for specific time period
GET /auth/logins/stats?fromDate=2024-01-01T00:00:00Z&toDate=2024-01-31T23:59:59Z
```

### 4. User Behavior Analysis
```bash
# Analyze mobile app usage
GET /auth/logins?deviceType=MOBILE_ANDROID&successfulLoginsOnly=true

# Review credential vs OTP usage
GET /auth/logins?loginMethod=CREDENTIALS&fromDate=2024-01-01T00:00:00Z
```

## Error Handling

### Common Error Responses

**Invalid Parameters (400 Bad Request):**
```json
{
  "success": false,
  "message": "Invalid society information for current user"
}
```

**Unauthorized (401):**
```json
{
  "type": "https://tools.ietf.org/html/rfc7235#section-3.1",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Authentication required"
}
```

**Forbidden (403):**
```json
"You can only view login history for your own society"
```

**Internal Server Error (500):**
```json
{
  "success": false,
  "message": "Internal server error occurred"
}
```

## Integration Notes

### Frontend Integration

1. **Admin Dashboard**
   - Display login statistics on dashboard widgets
   - Show recent failed attempts as alerts
   - Implement real-time updates for critical events

2. **Audit Interface**
   - Provide advanced filtering options
   - Export functionality for compliance reporting
   - Visual charts for statistics breakdown

3. **Security Monitoring**
   - Alert mechanisms for suspicious activity
   - Automated reporting for blocked attempts
   - Integration with security incident response

### Backend Integration

1. **Service Dependencies**
   - `ILoginHistoryService` for data operations
   - `IAuthService` for access control
   - Database context for efficient querying

2. **Performance Optimization**
   - Indexed queries on frequently filtered columns
   - Pagination to handle large datasets
   - Caching for statistics calculations

3. **Monitoring Integration**
   - Application Insights for API usage
   - Performance counters for query optimization
   - Alert rules for security events

## Security Considerations

1. **Access Control**
   - Strict role-based authorization
   - Society scope enforcement
   - Audit trail for admin actions

2. **Data Privacy**
   - Sensitive information handling
   - IP address anonymization options
   - GDPR compliance considerations

3. **Rate Limiting**
   - API rate limits for admin endpoints
   - Query complexity restrictions
   - Resource usage monitoring

## Performance Guidelines

1. **Query Optimization**
   - Use appropriate date ranges
   - Avoid overly broad text searches
   - Implement reasonable page sizes

2. **Caching Strategy**
   - Cache statistics for dashboard display
   - Invalidate cache on data updates
   - Use distributed caching for scalability

3. **Resource Management**
   - Monitor query execution times
   - Implement query timeouts
   - Use async operations for large datasets