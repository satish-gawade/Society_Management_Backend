# Society Management System - Failed Attempt Lockout Documentation

## Overview
The Failed Attempt Lockout system provides brute-force protection by automatically locking user accounts after 5 failed login attempts for 30 minutes. This system tracks failed attempts, manages lockout periods, and provides remaining attempt information.

## Key Features

### 1. **Lockout Configuration**
- **Maximum Failed Attempts**: 5 attempts before lockout
- **Lockout Duration**: 30 minutes
- **Tracking Window**: 60 minutes (attempts within this window count toward lockout)
- **Auto Reset**: Failed attempts are automatically reset on successful login

### 2. **Protection Scope**
- **OTP Verification Failures**: Invalid or expired OTP attempts
- **User Account Issues**: Inactive accounts, user creation failures
- **System Errors**: Database failures, service errors
- **All Authentication Methods**: OTP-based login (extensible for password-based auth)

## Database Schema

### FailedLoginAttempt Table
```sql
CREATE TABLE FailedLoginAttempt (
    FailedAttemptId UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    Mobile NVARCHAR(30),
    SocietyId UNIQUEIDENTIFIER NULL,
    AttemptType NVARCHAR(50) DEFAULT 'LOGIN',
    FailureReason NVARCHAR(200),
    IpAddress NVARCHAR(100),
    UserAgent NVARCHAR(500),
    IsResolved BIT DEFAULT 0,
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME(),
    
    INDEX IX_FailedLoginAttempt_Mobile_Society_CreatedAt (Mobile, SocietyId, CreatedAt)
)
```

## API Integration

### 1. Request OTP API Enhancement
**Endpoint**: `POST /api/auth/request-otp`

Now includes lockout checks before sending OTP:

```json
// Response when account is locked
{
  "success": false,
  "message": "Account is locked due to multiple failed attempts. Try again after 14:30 UTC",
  "isLockedOut": true,
  "lockoutUntil": "2024-01-15T14:30:00Z",
  "remainingAttempts": 0
}
```

### 2. Verify OTP API Enhancement  
**Endpoint**: `POST /api/auth/verify-otp`

Enhanced with comprehensive lockout management:

```json
// Response when account gets locked after failed attempt
{
  "success": false,
  "message": "Invalid OTP. Account locked until 14:30 UTC due to multiple failed attempts",
  "isLockedOut": true,
  "lockoutUntil": "2024-01-15T14:30:00Z",
  "remainingAttempts": 0
}

// Response when account is already locked
{
  "success": false,
  "message": "Account is locked due to multiple failed attempts. Try again after 14:30 UTC",
  "isLockedOut": true,
  "lockoutUntil": "2024-01-15T14:30:00Z",
  "remainingAttempts": 0
}

// Response showing remaining attempts
{
  "success": false,
  "message": "Invalid OTP",
  "isLockedOut": false,
  "remainingAttempts": 3
}
```

### 3. New Lockout Status API
**Endpoint**: `GET /api/auth/lockout-status?mobile=1234567890&societyId=guid`

Check lockout status for any mobile number:

```json
{
  "isLocked": false,
  "remainingAttempts": 3,
  "lockoutUntil": null,
  "message": "Account is not locked. 3 attempts remaining."
}
```

## Service Architecture

### 1. FailedAttemptLockoutService
```csharp
public interface IFailedAttemptLockoutService
{
    Task<(bool IsLocked, int RemainingAttempts, DateTime? LockoutUntil)> CheckLockoutStatusAsync(string mobile, Guid? societyId);
    Task RecordFailedAttemptAsync(string mobile, Guid? societyId, string reason, string? ipAddress = null);
    Task ResetFailedAttemptsAsync(string mobile, Guid? societyId);
    Task<List<FailedLoginAttempt>> GetFailedAttemptsAsync(string mobile, Guid? societyId, DateTime since);
}
```

**Key Methods**:
- `CheckLockoutStatusAsync`: Determines if account is locked and returns remaining attempts
- `RecordFailedAttemptAsync`: Records a failed login attempt with reason and IP
- `ResetFailedAttemptsAsync`: Clears failed attempts on successful login
- `GetFailedAttemptsAsync`: Retrieves failed attempt history for analysis

### 2. Integration Points

#### AuthService Integration
- **Pre-authentication checks**: Verify lockout status before processing login requests
- **Post-failure recording**: Record failed attempts with detailed reasons
- **Success handling**: Reset failed attempts on successful authentication
- **Comprehensive logging**: Track all authentication attempts for security monitoring

#### Background Services
- **FailedAttemptsCleanupService**: Removes old failed attempts (7+ days) every 6 hours
- **Retention Policy**: Maintains audit trail while managing database size

## Security Features

### 1. **Brute Force Protection**
- **Rate Limiting**: Maximum 5 attempts per 60-minute window
- **Progressive Lockout**: 30-minute lockout after max attempts exceeded
- **IP Tracking**: Records source IP addresses for security analysis

### 2. **Audit Trail**
- **Detailed Logging**: Every failed attempt recorded with reason and context
- **Failure Categorization**: Different failure types (Invalid OTP, Account Inactive, System Error)
- **Forensic Data**: IP addresses, user agents, timestamps for security investigation

### 3. **Smart Reset Logic**
- **Success-Based Reset**: Failed attempts cleared only on successful login
- **Partial Resolution**: Attempts marked as resolved but retained for audit
- **Retention Management**: Automatic cleanup of old data

## Usage Examples

### 1. Check Lockout Status
```bash
curl -X GET "https://api.societymanagement.com/api/auth/lockout-status?mobile=9876543210&societyId=123e4567-e89b-12d3-a456-426614174000"
```

### 2. Login with Lockout Protection
```bash
# This will automatically check lockout status and handle accordingly
curl -X POST "https://api.societymanagement.com/api/auth/verify-otp" \
  -H "Content-Type: application/json" \
  -d '{
    "mobile": "9876543210",
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "otp": "123456"
  }'
```

## Configuration

### Default Settings (Configurable)
```csharp
// In FailedAttemptLockoutService
private const int MaxFailedAttempts = 5;        // Failed attempts before lockout
private const int LockoutMinutes = 30;          // Lockout duration in minutes
private const int TrackingWindowMinutes = 60;   // Window to count attempts

// In FailedAttemptsCleanupService  
private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6);  // Cleanup frequency
private readonly int _retentionDays = 7;        // Keep records for 7 days
```

### Customization Options
These settings can be moved to `appsettings.json` for easy configuration:

```json
{
  "LockoutSettings": {
    "MaxFailedAttempts": 5,
    "LockoutMinutes": 30,
    "TrackingWindowMinutes": 60,
    "RetentionDays": 7,
    "CleanupIntervalHours": 6
  }
}
```

## Error Handling & Resilience

### 1. **Graceful Degradation**
- Service failures don't block legitimate users
- Lockout checks fail open (allow access) if service is unavailable
- Comprehensive error logging for troubleshooting

### 2. **Database Resilience**
- Efficient queries with proper indexing
- Batch operations for cleanup processes
- Connection timeout handling

### 3. **Monitoring & Alerting Ready**
- Structured logging with levels (Information, Warning, Error)
- Key metrics exposed for monitoring:
  - Failed attempt rates
  - Lockout frequency
  - Service performance metrics

## Security Considerations

### 1. **Privacy Protection**
- Mobile numbers masked in logs (production)
- IP addresses stored for security, not tracking
- GDPR-compliant data retention and deletion

### 2. **Attack Mitigation**
- **Distributed Attacks**: IP-based tracking helps identify attack patterns
- **Account Enumeration**: Consistent response times prevent user enumeration
- **Timing Attacks**: Constant-time operations where applicable

### 3. **Legitimate User Experience**
- **Clear Messages**: Users know exactly why access is denied and when it will be restored
- **Remaining Attempts**: Users can see how many attempts they have left
- **Reasonable Timeouts**: 30-minute lockout balances security with usability

## Performance Optimizations

### 1. **Database Performance**
- **Composite Index**: `(Mobile, SocietyId, CreatedAt)` for efficient lookups
- **Query Optimization**: Minimal data retrieval with proper filtering
- **Background Cleanup**: Maintains database performance over time

### 2. **Service Efficiency**
- **Single Database Calls**: Batch operations where possible
- **Caching Ready**: Architecture supports Redis caching for high-volume scenarios
- **Async Operations**: Non-blocking I/O throughout the service

## Compliance & Audit

### 1. **Security Standards**
- **OWASP Compliance**: Follows OWASP guidelines for authentication security
- **Industry Standards**: Meets standard brute-force protection requirements
- **Audit Trail**: Complete history of all security events

### 2. **Monitoring Integration**
- **SIEM Ready**: Structured logs can be ingested by security information systems
- **Alerting**: Failed attempt spikes can trigger security alerts
- **Reporting**: Historical data for security reporting and compliance

This implementation provides enterprise-grade brute-force protection while maintaining excellent user experience and system performance.