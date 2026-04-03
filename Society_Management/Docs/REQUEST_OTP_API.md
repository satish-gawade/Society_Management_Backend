# Society Management System - Request OTP API Documentation

## Overview
The Request OTP API provides secure OTP-based authentication with built-in rate limiting and attempt tracking.

## Endpoint: POST /api/auth/request-otp

### Description
Request a 6-digit OTP for authentication or registration. The API implements rate limiting to prevent abuse and stores hashed OTP with expiry and attempt counters.

### Request Body
```json
{
  "mobile": "1234567890",
  "email": "user@example.com",  // Optional
  "societyId": "guid-here",     // Optional
  "purpose": "LOGIN"            // LOGIN, REGISTRATION, FORGOT_PASSWORD
}
```

### Validation Rules
- Either `mobile` or `email` is required
- Mobile number must be at least 10 digits
- Email must be in valid format if provided
- Purpose field is required

### Response Format

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "OTP sent successfully",
  "requestId": "guid-here",
  "remainingAttempts": 5
}
```

#### Rate Limited Response (400 Bad Request)
```json
{
  "success": false,
  "message": "Too many attempts. Please try again after 14:30 UTC",
  "cooldownUntil": "2024-01-15T14:30:00Z"
}
```

#### Validation Error Response (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid mobile number format"
}
```

## Features Implemented

### 1. Rate Limiting
- **Cooldown Period**: 30 minutes after maximum attempts exceeded
- **Max Attempts**: 5 OTP generation attempts per cooldown period
- **Active OTP Check**: Prevents multiple active OTPs for same mobile/society

### 2. Security Features
- **OTP Hashing**: OTPs stored as PBKDF2 hash with salt (10,000 iterations, SHA256)
- **6-Digit OTP**: Secure random number generation
- **Expiry**: 5-minute expiry by default (configurable)
- **Attempt Tracking**: Decremental counter for verification attempts

### 3. Data Storage
- **Request ID**: Unique identifier for each OTP request
- **Mobile/Society Indexing**: Supports multi-society architecture
- **Timestamp Tracking**: Created/expired time for audit
- **Status Management**: Active/Used/Expired/Blocked states

### 4. Background Processing
- **Automatic Cleanup**: Background service cleans expired OTPs every 5 minutes
- **Performance Optimization**: Removes stale data automatically

## Configuration

### appsettings.json OTP Settings
```json
{
  "OtpSettings": {
    "ExpiryMinutes": 5,
    "MaxAttempts": 5,
    "CooldownMinutes": 30
  }
}
```

## Database Schema

### OtpRequest Table
- `RequestId` (GUID): Primary key
- `Mobile` (NVARCHAR): Mobile number
- `SocietyId` (GUID): Society identifier (nullable)
- `OtpHash` (VARBINARY): PBKDF2 hash of OTP
- `Salt` (VARBINARY): Random salt for hashing
- `ExpiresAt` (DATETIME2): Expiry timestamp
- `AttemptsRemaining` (INT): Verification attempts left
- `Status` (TINYINT): Current status (0=Active, 1=Used, 2=Expired, 3=Blocked)
- `CreatedAt` (DATETIME2): Creation timestamp

## Usage Examples

### 1. Login OTP Request
```bash
curl -X POST "https://api.societymanagement.com/api/auth/request-otp" \
  -H "Content-Type: application/json" \
  -d '{
    "mobile": "9876543210",
    "societyId": "123e4567-e89b-12d3-a456-426614174000",
    "purpose": "LOGIN"
  }'
```

### 2. Registration OTP Request
```bash
curl -X POST "https://api.societymanagement.com/api/auth/request-otp" \
  -H "Content-Type: application/json" \
  -d '{
    "mobile": "9876543210",
    "email": "newuser@example.com",
    "purpose": "REGISTRATION"
  }'
```

## Error Handling

### Common Error Scenarios
1. **Invalid Mobile Format**: Returns 400 with validation message
2. **Rate Limited**: Returns 400 with cooldown information
3. **User Already Exists** (Registration): Returns 400 with appropriate message
4. **Server Error**: Returns 500 with generic error message

### Logging
- All OTP requests are logged with mobile number (masked in production)
- Rate limiting violations are logged as warnings
- Errors are logged with full exception details

## Security Considerations

1. **No OTP in Logs**: In production, OTP values should not be logged
2. **HTTPS Only**: All API calls should use HTTPS
3. **Input Validation**: All inputs are validated and sanitized
4. **SQL Injection Prevention**: Entity Framework provides parameterized queries
5. **Timing Attacks**: Constant-time comparison for OTP verification

## Next Steps
- Integrate with SMS gateway (Twilio, AWS SNS, etc.)
- Add email OTP support
- Implement server-side rate limiting middleware
- Add monitoring and alerting for suspicious activities