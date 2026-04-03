# Society Management System - Refresh Token API Documentation

## Overview
The Refresh Token API provides secure token rotation functionality for session continuity. This API implements industry-standard refresh token patterns with automatic token rotation, secure storage, and comprehensive audit trails.

## Endpoints

### 1. POST /api/auth/refresh - Refresh Access Token

#### Description
Refreshes an expired access token using a valid refresh token. Implements token rotation by invalidating the used refresh token and issuing new tokens (both access and refresh tokens).

#### Request
```http
POST /api/auth/refresh
Content-Type: application/json

{
  "refreshToken": "base64-encoded-refresh-token",    // Required
  "ipAddress": "192.168.1.1",                       // Optional (auto-detected)
  "userAgent": "Mozilla/5.0...",                    // Optional (auto-detected)
  "deviceType": "WEB"                               // Optional (auto-detected)
}
```

#### Request Validation
- `refreshToken`: Required, must be a valid non-expired, non-revoked refresh token
- `ipAddress`: Optional, auto-detected from HTTP headers if not provided
- `userAgent`: Optional, auto-detected from HTTP headers if not provided  
- `deviceType`: Optional, auto-detected from User-Agent if not provided (WEB, MOBILE_ANDROID, MOBILE_IOS, MOBILE_OTHER)

#### Success Response (200 OK)
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "new-base64-encoded-refresh-token",
  "user": {
    "userId": "guid-here",
    "fullName": "John Doe",
    "mobile": "9876543210",
    "email": "john@example.com",
    "societyId": "guid-here",
    "societyName": "Sunrise Residency",
    "roles": ["Resident"]
  },
  "message": "Tokens refreshed successfully"
}
```

#### Error Responses

##### Invalid Refresh Token (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid or expired refresh token"
}
```

##### User Account Inactive (400 Bad Request)
```json
{
  "success": false,
  "message": "User account is not active"
}
```

##### User Not Found (400 Bad Request)
```json
{
  "success": false,
  "message": "User not found"
}
```

### 2. POST /api/auth/revoke-token - Revoke Refresh Token

#### Description
Immediately revokes a specific refresh token, effectively logging out from a specific device/session. This is useful for selective logout functionality.

#### Request
```http
POST /api/auth/revoke-token
Content-Type: application/json

{
  "refreshToken": "base64-encoded-refresh-token"     // Required
}
```

#### Request Validation
- `refreshToken`: Required, must be a valid refresh token (can be expired but must exist)

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "Token revoked successfully"
}
```

#### Error Response (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid refresh token or token not found"
}
```

## Security Features

### 1. Token Rotation
- **Automatic Rotation**: Each refresh operation invalidates the old refresh token and issues new tokens
- **Replay Attack Prevention**: Used refresh tokens cannot be reused
- **Token Binding**: Refresh tokens are tied to specific users and devices

### 2. Secure Token Storage
- **Hashed Storage**: Refresh tokens are stored as SHA-256 hashes, never in plain text
- **Metadata Tracking**: IP address, user agent, and device type are tracked for security auditing
- **Expiry Management**: Tokens have configurable expiry periods (default: 7 days)

### 3. Security Validations
- **User Status Check**: Inactive users cannot refresh tokens
- **Token Expiry Check**: Expired tokens are automatically rejected
- **Revocation Status**: Revoked tokens are permanently invalidated

### 4. Audit Trail
- **Login History Integration**: Token refresh operations are logged in login history
- **Device Tracking**: Device and location information is captured for security monitoring
- **Automatic Cleanup**: Expired tokens are automatically purged by background service

## Database Schema

### RefreshToken Table
```sql
CREATE TABLE RefreshToken (
    RefreshTokenId UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    Token NVARCHAR(500) NOT NULL,           -- Temporary for development, will be removed
    TokenHash NVARCHAR(500) NOT NULL,       -- SHA-256 hash of the token
    IpAddress NVARCHAR(100),                -- Client IP address
    UserAgent NVARCHAR(500),                -- Browser/app information
    DeviceType NVARCHAR(50),                -- WEB, MOBILE_ANDROID, MOBILE_IOS, MOBILE_OTHER
    ExpiresAt DATETIME2 NOT NULL,           -- Token expiry timestamp
    IsRevoked BIT NOT NULL DEFAULT 0,       -- Manual revocation flag
    IsUsed BIT NOT NULL DEFAULT 0,          -- Usage tracking flag
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME(),
    UsedAt DATETIME2,                       -- Timestamp when token was used
    RevokedAt DATETIME2,                    -- Timestamp when token was revoked
    FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

-- Indexes for performance
CREATE INDEX IX_RefreshToken_TokenHash ON RefreshToken(TokenHash);
CREATE INDEX IX_RefreshToken_User_CreatedAt ON RefreshToken(UserId, CreatedAt);
```

## Configuration Settings

### JWT Settings (appsettings.json)
```json
{
  "JwtSettings": {
    "SecretKey": "your-secret-key-here",
    "Issuer": "Society.Management.System",
    "Audience": "Society.Management.Users",
    "ExpiryMinutes": 60,
    "RefreshTokenExpiryDays": 7
  }
}
```

## Background Services

### RefreshTokenCleanupService
- **Purpose**: Automatically cleans up expired refresh tokens
- **Schedule**: Runs every 6 hours
- **Retention**: Keeps expired tokens for 7 days for audit purposes
- **Logging**: Comprehensive logging of cleanup operations

## API Usage Examples

### 1. Token Refresh Flow
```bash
# Step 1: Use expired access token (gets 401 Unauthorized)
curl -X GET "https://api.societymanagement.com/api/auth/me" \
  -H "Authorization: Bearer expired-jwt-token"

# Step 2: Refresh the token
curl -X POST "https://api.societymanagement.com/api/auth/refresh" \
  -H "Content-Type: application/json" \
  -d '{
    "refreshToken": "your-refresh-token-here"
  }'

# Step 3: Use new access token
curl -X GET "https://api.societymanagement.com/api/auth/me" \
  -H "Authorization: Bearer new-jwt-token"
```

### 2. Device-Specific Logout
```bash
# Revoke refresh token for specific device
curl -X POST "https://api.societymanagement.com/api/auth/revoke-token" \
  -H "Content-Type: application/json" \
  -d '{
    "refreshToken": "device-specific-refresh-token"
  }'
```

### 3. Client-Side Token Management
```javascript
// JavaScript example for automatic token refresh
class AuthManager {
    constructor() {
        this.accessToken = localStorage.getItem('accessToken');
        this.refreshToken = localStorage.getItem('refreshToken');
    }

    async makeAuthenticatedRequest(url, options = {}) {
        try {
            return await this.makeRequest(url, {
                ...options,
                headers: {
                    ...options.headers,
                    'Authorization': `Bearer ${this.accessToken}`
                }
            });
        } catch (error) {
            if (error.status === 401) {
                // Access token expired, try to refresh
                const refreshed = await this.refreshTokens();
                if (refreshed) {
                    // Retry original request with new token
                    return await this.makeRequest(url, {
                        ...options,
                        headers: {
                            ...options.headers,
                            'Authorization': `Bearer ${this.accessToken}`
                        }
                    });
                }
            }
            throw error;
        }
    }

    async refreshTokens() {
        try {
            const response = await fetch('/api/auth/refresh', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    refreshToken: this.refreshToken
                })
            });

            if (response.ok) {
                const data = await response.json();
                this.accessToken = data.token;
                this.refreshToken = data.refreshToken;
                
                // Update localStorage
                localStorage.setItem('accessToken', data.token);
                localStorage.setItem('refreshToken', data.refreshToken);
                
                return true;
            } else {
                // Refresh failed, redirect to login
                this.logout();
                return false;
            }
        } catch (error) {
            console.error('Token refresh failed:', error);
            this.logout();
            return false;
        }
    }

    async logout() {
        // Revoke refresh token
        if (this.refreshToken) {
            try {
                await fetch('/api/auth/revoke-token', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json'
                    },
                    body: JSON.stringify({
                        refreshToken: this.refreshToken
                    })
                });
            } catch (error) {
                console.error('Token revocation failed:', error);
            }
        }

        // Clear local storage
        localStorage.removeItem('accessToken');
        localStorage.removeItem('refreshToken');
        
        // Redirect to login
        window.location.href = '/login';
    }
}
```

## Error Handling

### Common Error Scenarios
1. **Token Expired**: Returns 400 with "Invalid or expired refresh token"
2. **Token Already Used**: Returns 400 with "Invalid or expired refresh token"
3. **Token Revoked**: Returns 400 with "Invalid or expired refresh token"
4. **User Inactive**: Returns 400 with "User account is not active"
5. **Token Not Found**: Returns 400 with "Invalid refresh token or token not found"
6. **Server Error**: Returns 500 with "Internal server error occurred"

### Best Practices for Error Handling
1. **Graceful Degradation**: Always handle token refresh failures gracefully
2. **User Experience**: Don't expose technical error details to end users
3. **Automatic Retry**: Implement exponential backoff for network-related failures
4. **Logout on Failure**: Redirect to login when refresh tokens are invalid
5. **Security Logging**: Log suspicious token refresh patterns

## Performance Considerations

### Database Optimizations
1. **Indexes**: Optimized indexes on TokenHash and UserId for fast lookups
2. **Background Cleanup**: Regular cleanup prevents table bloat
3. **Connection Pooling**: EF Core connection pooling for scalability

### Memory Management
1. **Token Hashing**: Uses SHA-256 for consistent memory usage
2. **Garbage Collection**: Proper disposal of cryptographic objects
3. **Background Services**: Scoped service creation prevents memory leaks

## Monitoring and Metrics

### Key Metrics to Monitor
1. **Token Refresh Rate**: Number of refresh operations per minute
2. **Token Failure Rate**: Percentage of failed refresh attempts
3. **Token Lifetime**: Average time between token issue and refresh
4. **Device Distribution**: Distribution of device types using tokens
5. **Cleanup Efficiency**: Number of tokens cleaned up per cycle

### Recommended Alerts
1. **High Failure Rate**: Alert when refresh failure rate > 10%
2. **Suspicious Activity**: Alert on unusual device/IP patterns
3. **Database Growth**: Alert when token table grows unexpectedly
4. **Cleanup Failures**: Alert when background cleanup fails

## Security Recommendations

### Production Deployment
1. **HTTPS Only**: Never transmit refresh tokens over HTTP
2. **Secure Storage**: Store refresh tokens securely on client side
3. **Token Binding**: Consider binding tokens to device fingerprints
4. **Rate Limiting**: Implement rate limiting on refresh endpoints
5. **Monitoring**: Set up comprehensive security monitoring

### Development vs Production
1. **Token Storage**: Remove plain token storage in production
2. **Logging Level**: Reduce verbose logging in production
3. **Token Expiry**: Use shorter expiry in production (24-48 hours)
4. **Secret Management**: Use Azure Key Vault or similar for secrets
5. **Database Security**: Enable encryption at rest and in transit