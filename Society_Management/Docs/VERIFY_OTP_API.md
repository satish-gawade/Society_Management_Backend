# Society Management System - Verify OTP API Documentation

## Overview
The Verify OTP API provides complete authentication flow including OTP verification, user creation/update, JWT token generation, attempt counter reset, and comprehensive login history logging.

## Endpoint: POST /api/auth/verify-otp

### Description
Verify the 6-digit OTP and complete the authentication process. This endpoint handles user creation, profile updates, token generation, and comprehensive logging.

### Request Body
```json
{
  "mobile": "9876543210",                    // Required
  "societyId": "guid-here",                  // Optional
  "otp": "123456",                          // Required (6 digits)
  "fullName": "John Doe",                   // Optional (for profile completion)
  "email": "john@example.com",              // Optional (for profile completion)
  "ipAddress": "192.168.1.1",              // Optional (auto-detected if not provided)
  "userAgent": "Mozilla/5.0...",            // Optional (auto-detected if not provided)
  "deviceType": "WEB"                       // Optional (auto-detected if not provided)
}
```

### Request Validation
- `mobile`: Required, must match the mobile number used for OTP request
- `otp`: Required, must be exactly 6 digits
- `fullName`: Optional, used for new user registration or profile completion
- `email`: Optional, must be valid email format if provided
- `deviceType`: Optional, values: WEB, MOBILE_ANDROID, MOBILE_IOS, MOBILE_OTHER

### Response Format

#### Success Response (200 OK)
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "base64-encoded-refresh-token",
  "user": {
    "userId": "guid-here",
    "fullName": "John Doe",
    "mobile": "9876543210",
    "email": "john@example.com",
    "societyId": "guid-here",
    "societyName": "Sunrise Residency",
    "roles": ["Resident"]
  },
  "message": "Login successful"
}
```

#### Failed OTP Verification (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid OTP",
  "remainingAttempts": 3
}
```

#### OTP Attempts Exceeded (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid OTP. No attempts remaining.",
  "remainingAttempts": 0
}
```

#### User Account Inactive (400 Bad Request)
```json
{
  "success": false,
  "message": "User account is not active"
}
```

## Features Implemented

### 1. Complete OTP Verification Flow
- **OTP Validation**: Secure verification with attempt tracking
- **Automatic User Creation**: Creates new users for valid OTP verifications
- **Profile Updates**: Updates user profile with provided information
- **Role Assignment**: Automatically assigns "Resident" role to new users

### 2. User Management
- **User Creation**: Automatically creates users if they don't exist
- **Profile Completion**: Updates fullName and email if provided and not already set
- **Status Validation**: Checks user account status before allowing login
- **Role Management**: Loads and returns user roles in JWT token

### 3. JWT Token Generation
- **Access Token**: Contains user information and roles
- **Refresh Token**: Generated but not yet implemented for storage
- **Claims**: User ID, name, mobile, society info, and roles
- **Expiry**: Configurable token expiry (default: 60 minutes)

### 4. Comprehensive Login History Logging
- **Successful Logins**: Logs with user info, device details, and timestamp
- **Failed Attempts**: Logs with failure reason and client information
- **Device Tracking**: Captures and categorizes device types
- **IP Tracking**: Records client IP addresses for security monitoring
- **User Agent Logging**: Stores browser/app information

### 5. Security Features
- **Attempt Counter Reset**: Resets user-level security counters on successful login
- **Input Validation**: Comprehensive validation of all input parameters
- **SQL Injection Prevention**: Uses Entity Framework parameterized queries
- **Secure Logging**: Logs security events for monitoring and auditing

## Database Changes

### LoginHistory Table
```sql
CREATE TABLE LoginHistory (
    LoginHistoryId UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    UserId UNIQUEIDENTIFIER NULL,
    SocietyId UNIQUEIDENTIFIER NULL,
    Mobile NVARCHAR(30),
    Email NVARCHAR(200),
    LoginStatus NVARCHAR(50), -- SUCCESS, FAILED, BLOCKED
    FailureReason NVARCHAR(100),
    IpAddress NVARCHAR(100),
    UserAgent NVARCHAR(500),
    LoginMethod NVARCHAR(50) DEFAULT 'OTP',
    DeviceType NVARCHAR(50), -- WEB, MOBILE_ANDROID, MOBILE_IOS
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME()
)
```

## API Examples

### 1. First-time User Login (Registration)
```bash
curl -X POST "https://api.societymanagement.com/api/auth/verify-otp" \
  -H "Content-Type: application/json" \
  -d '{
    "mobile": "9876543210",
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "otp": "123456",
    "fullName": "John Doe",
    "email": "john@example.com"
  }'
```

### 2. Returning User Login
```bash
curl -X POST "https://api.societymanagement.com/api/auth/verify-otp" \
  -H "Content-Type: application/json" \
  -d '{
    "mobile": "9876543210",
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "otp": "654321"
  }'
```

### 3. Get User Login History
```bash
curl -X GET "https://api.societymanagement.com/api/auth/login-history?take=5" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

## Login History Response
```json
[
  {
    "loginHistoryId": "guid-here",
    "userId": "guid-here",
    "mobile": "9876543210",
    "loginStatus": "SUCCESS",
    "ipAddress": "192.168.1.1",
    "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64)...",
    "loginMethod": "OTP",
    "deviceType": "WEB",
    "createdAt": "2024-01-15T10:30:00Z"
  }
]
```

## Error Handling

### Common Error Scenarios
1. **Invalid OTP**: Returns 400 with remaining attempts
2. **OTP Expired**: Returns 400 with appropriate message
3. **User Creation Failed**: Returns 400 with error message
4. **Account Inactive**: Returns 400 with status message
5. **Server Error**: Returns 500 with generic error message

### Logging Levels
- **Information**: Successful logins, user creation, profile updates
- **Warning**: Invalid OTP attempts, rate limiting violations
- **Error**: System errors, database failures, exception details

## Security Considerations

1. **Comprehensive Logging**: All authentication attempts are logged
2. **Device Fingerprinting**: Tracks device types and user agents
3. **IP Address Tracking**: Records client IP for security monitoring
4. **Failed Attempt Tracking**: Detailed logging of failure reasons
5. **Automatic Role Assignment**: New users get "Resident" role by default

## Performance Optimizations

1. **Single Database Transaction**: User creation and role assignment in one transaction
2. **Efficient Queries**: Uses Entity Framework with proper includes
3. **Background Logging**: Login history logging doesn't block the response
4. **Indexed Lookups**: Optimized database queries for user and role lookups

## Integration Notes

- **Auto-IP Detection**: Handles X-Forwarded-For and X-Real-IP headers
- **Device Type Detection**: Automatically categorizes devices from User-Agent
- **Role-Based Authorization**: JWT contains roles for downstream authorization
- **Refresh Token Ready**: Infrastructure ready for refresh token implementation