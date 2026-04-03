# Society Management System - Logout/Revoke Token API Documentation

## Overview
The Logout/Revoke Token API provides comprehensive session management and device-level sign-out capabilities. This API implements industry-standard logout patterns with selective token revocation, all-devices logout, and active session management for enhanced security hygiene.

## Endpoints

### 1. POST /api/auth/logout - Basic Logout (Client-Side)

#### Description
Performs basic client-side logout. This endpoint only provides a confirmation response and expects the client to discard the JWT token. **WARNING: This does not revoke refresh tokens on the server-side.**

#### Request
```http
POST /api/auth/logout
Authorization: Bearer {access-token}
```

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "Logged out successfully",
  "warning": "For enhanced security, use POST /auth/logout-secure to revoke refresh tokens"
}
```

### 2. POST /api/auth/logout-secure - Comprehensive Logout

#### Description
Performs comprehensive logout with server-side refresh token revocation. Supports both single device logout and all devices logout with detailed session management.

#### Request Body
```json
{
  "refreshToken": "base64-encoded-refresh-token",    // Optional (required for single device logout)
  "logoutFromAllDevices": false                      // Boolean (true for all devices logout)
}
```

#### Request Validation
- For **single device logout**: `refreshToken` is required, `logoutFromAllDevices` must be false
- For **all devices logout**: `logoutFromAllDevices` must be true, requires valid authorization header
- Cannot specify both refresh token and all devices logout

#### Success Response - Single Device (200 OK)
```json
{
  "success": true,
  "message": "Successfully logged out from this device.",
  "tokensRevoked": 1,
  "activeSessions": null
}
```

#### Success Response - All Devices (200 OK)
```json
{
  "success": true,
  "message": "Successfully logged out from all devices. 3 sessions terminated.",
  "tokensRevoked": 3,
  "activeSessions": [
    {
      "deviceType": "WEB",
      "ipAddress": "192.168.1.1",
      "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64)...",
      "createdAt": "2024-01-15T10:30:00Z",
      "lastUsed": "2024-01-15T14:45:00Z",
      "isCurrent": false
    },
    {
      "deviceType": "MOBILE_ANDROID",
      "ipAddress": "192.168.1.105",
      "userAgent": "Society Management App/1.0 (Android 12)",
      "createdAt": "2024-01-14T08:15:00Z",
      "lastUsed": "2024-01-15T12:20:00Z",
      "isCurrent": false
    }
  ]
}
```

#### Error Responses

##### Invalid Request (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid logout request. Specify either a refresh token for single device logout or use logout from all devices.",
  "tokensRevoked": 0
}
```

##### Invalid Refresh Token (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid or expired refresh token",
  "tokensRevoked": 0
}
```

##### Authorization Required (400 Bad Request)
```json
{
  "success": false,
  "message": "Authorization required for all devices logout",
  "tokensRevoked": 0
}
```

### 3. GET /api/auth/active-sessions - Get Active Sessions

#### Description
Retrieves all active sessions (refresh tokens) for the current user. Useful for displaying active devices and allowing selective logout.

#### Request
```http
GET /api/auth/active-sessions
Authorization: Bearer {access-token}
```

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "Found 2 active sessions",
  "tokensRevoked": 0,
  "activeSessions": [
    {
      "deviceType": "WEB",
      "ipAddress": "192.168.1.1",
      "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64)...",
      "createdAt": "2024-01-15T10:30:00Z",
      "lastUsed": "2024-01-15T14:45:00Z",
      "isCurrent": false
    },
    {
      "deviceType": "MOBILE_ANDROID",
      "ipAddress": "192.168.1.105",
      "userAgent": "Society Management App/1.0 (Android 12)",
      "createdAt": "2024-01-14T08:15:00Z",
      "lastUsed": "2024-01-15T12:20:00Z",
      "isCurrent": false
    }
  ]
}
```

#### No Active Sessions (200 OK)
```json
{
  "success": true,
  "message": "Found 0 active sessions",
  "tokensRevoked": 0,
  "activeSessions": []
}
```

### 4. POST /api/auth/revoke-token - Single Token Revocation

#### Description
Revokes a specific refresh token. This is a simpler endpoint for revoking individual tokens without logout confirmation.

#### Request
```http
POST /api/auth/revoke-token
Content-Type: application/json

{
  "refreshToken": "base64-encoded-refresh-token"
}
```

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

### 1. Multi-Level Logout Options
- **Client-Side Logout**: Basic token discard (maintains backward compatibility)
- **Single Device Logout**: Revokes specific refresh token
- **All Devices Logout**: Revokes all refresh tokens for the user

### 2. Session Management
- **Active Session Tracking**: Shows all devices/sessions with metadata
- **Device Identification**: Categorizes devices (WEB, MOBILE_ANDROID, MOBILE_IOS, etc.)
- **Location Tracking**: Records IP addresses for security monitoring
- **Usage Tracking**: Records creation and last used timestamps

### 3. Security Hygiene
- **Token Rotation**: Refresh tokens are invalidated after use
- **Immediate Revocation**: Tokens are immediately invalidated on revocation
- **Audit Trail**: All logout activities are logged in login history
- **Background Cleanup**: Expired tokens are automatically cleaned up

### 4. Authorization Levels
- **Public Revocation**: Anyone with a refresh token can revoke it
- **Authenticated All-Device Logout**: Requires valid access token
- **Session Listing**: Requires authentication to view active sessions

## Database Changes

### LoginHistory Updates
The logout operations are logged with the following statuses:
- `LOGOUT`: Single device logout
- `LOGOUT_ALL`: All devices logout

```sql
-- Example logout entries
INSERT INTO LoginHistory (
    UserId, SocietyId, Mobile, Email,
    LoginStatus, FailureReason, 
    LoginMethod, DeviceType,
    CreatedAt
) VALUES (
    'user-guid', 'society-guid', '9876543210', 'user@example.com',
    'LOGOUT', 'Single device logout',
    'LOGOUT', 'WEB',
    SYSUTCDATETIME()
);
```

## API Usage Examples

### 1. Basic Client-Side Logout
```bash
curl -X POST "https://api.societymanagement.com/api/auth/logout" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

### 2. Single Device Logout
```bash
curl -X POST "https://api.societymanagement.com/api/auth/logout-secure" \
  -H "Content-Type: application/json" \
  -d '{
    "refreshToken": "your-refresh-token-here",
    "logoutFromAllDevices": false
  }'
```

### 3. All Devices Logout
```bash
curl -X POST "https://api.societymanagement.com/api/auth/logout-secure" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..." \
  -d '{
    "logoutFromAllDevices": true
  }'
```

### 4. View Active Sessions
```bash
curl -X GET "https://api.societymanagement.com/api/auth/active-sessions" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

### 5. Revoke Specific Token
```bash
curl -X POST "https://api.societymanagement.com/api/auth/revoke-token" \
  -H "Content-Type: application/json" \
  -d '{
    "refreshToken": "specific-refresh-token-to-revoke"
  }'
```

## Client-Side Implementation Examples

### 1. React/JavaScript Implementation
```javascript
class LogoutManager {
    constructor(authToken, refreshToken) {
        this.authToken = authToken;
        this.refreshToken = refreshToken;
    }

    // Basic logout (client-side only)
    async basicLogout() {
        try {
            await fetch('/api/auth/logout', {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${this.authToken}`
                }
            });

            // Clear local storage
            localStorage.removeItem('accessToken');
            localStorage.removeItem('refreshToken');
            
            // Redirect to login
            window.location.href = '/login';
        } catch (error) {
            console.error('Basic logout failed:', error);
            // Still clear local storage and redirect
            this.clearTokensAndRedirect();
        }
    }

    // Secure single device logout
    async logoutThisDevice() {
        try {
            const response = await fetch('/api/auth/logout-secure', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    refreshToken: this.refreshToken,
                    logoutFromAllDevices: false
                })
            });

            const result = await response.json();
            
            if (result.success) {
                console.log(`Logged out successfully. ${result.tokensRevoked} session terminated.`);
                this.clearTokensAndRedirect();
            } else {
                console.error('Logout failed:', result.message);
                // Fall back to basic logout
                this.basicLogout();
            }
        } catch (error) {
            console.error('Secure logout failed:', error);
            // Fall back to basic logout
            this.basicLogout();
        }
    }

    // Logout from all devices
    async logoutAllDevices() {
        try {
            const response = await fetch('/api/auth/logout-secure', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Authorization': `Bearer ${this.authToken}`
                },
                body: JSON.stringify({
                    logoutFromAllDevices: true
                })
            });

            const result = await response.json();
            
            if (result.success) {
                console.log(`Logged out from all devices. ${result.tokensRevoked} sessions terminated.`);
                this.clearTokensAndRedirect();
            } else {
                console.error('All devices logout failed:', result.message);
            }
        } catch (error) {
            console.error('All devices logout failed:', error);
        }
    }

    // Get and display active sessions
    async getActiveSessions() {
        try {
            const response = await fetch('/api/auth/active-sessions', {
                headers: {
                    'Authorization': `Bearer ${this.authToken}`
                }
            });

            const result = await response.json();
            
            if (result.success) {
                return result.activeSessions;
            } else {
                console.error('Failed to get active sessions:', result.message);
                return [];
            }
        } catch (error) {
            console.error('Error getting active sessions:', error);
            return [];
        }
    }

    clearTokensAndRedirect() {
        localStorage.removeItem('accessToken');
        localStorage.removeItem('refreshToken');
        sessionStorage.clear();
        window.location.href = '/login';
    }
}

// Usage example
const authToken = localStorage.getItem('accessToken');
const refreshToken = localStorage.getItem('refreshToken');
const logoutManager = new LogoutManager(authToken, refreshToken);

// Basic logout button
document.getElementById('logout-btn').addEventListener('click', () => {
    logoutManager.logoutThisDevice();
});

// All devices logout button
document.getElementById('logout-all-btn').addEventListener('click', () => {
    if (confirm('This will log you out from all devices. Continue?')) {
        logoutManager.logoutAllDevices();
    }
});
```

### 2. Mobile App Implementation (Flutter/Dart)
```dart
class LogoutService {
  final String baseUrl;
  final String? authToken;
  final String? refreshToken;

  LogoutService({
    required this.baseUrl,
    this.authToken,
    this.refreshToken,
  });

  // Single device logout
  Future<bool> logoutThisDevice() async {
    try {
      final response = await http.post(
        Uri.parse('$baseUrl/api/auth/logout-secure'),
        headers: {
          'Content-Type': 'application/json',
        },
        body: jsonEncode({
          'refreshToken': refreshToken,
          'logoutFromAllDevices': false,
        }),
      );

      if (response.statusCode == 200) {
        final result = jsonDecode(response.body);
        if (result['success']) {
          await _clearTokens();
          return true;
        }
      }
      
      return false;
    } catch (e) {
      print('Logout error: $e');
      return false;
    }
  }

  // All devices logout
  Future<bool> logoutAllDevices() async {
    try {
      final response = await http.post(
        Uri.parse('$baseUrl/api/auth/logout-secure'),
        headers: {
          'Content-Type': 'application/json',
          'Authorization': 'Bearer $authToken',
        },
        body: jsonEncode({
          'logoutFromAllDevices': true,
        }),
      );

      if (response.statusCode == 200) {
        final result = jsonDecode(response.body);
        if (result['success']) {
          await _clearTokens();
          return true;
        }
      }
      
      return false;
    } catch (e) {
      print('All devices logout error: $e');
      return false;
    }
  }

  Future<void> _clearTokens() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove('access_token');
    await prefs.remove('refresh_token');
  }
}
```

## Error Handling Best Practices

### Client-Side Error Handling
1. **Graceful Degradation**: Always fall back to basic logout if secure logout fails
2. **User Experience**: Provide clear feedback about logout status
3. **Token Cleanup**: Always clear client-side tokens regardless of server response
4. **Network Errors**: Handle network failures gracefully

### Server-Side Error Scenarios
1. **Invalid Tokens**: Return 400 with clear error message
2. **Expired Tokens**: Treat as successful logout since goal is achieved
3. **Network Issues**: Log errors but don't block logout process
4. **Database Errors**: Log for monitoring but allow client-side cleanup

## Security Considerations

### Production Deployment
1. **HTTPS Only**: All logout operations must be over HTTPS
2. **Rate Limiting**: Implement rate limiting on logout endpoints
3. **Audit Logging**: Comprehensive logging of all logout activities
4. **Token Binding**: Consider device fingerprinting for enhanced security

### Monitoring and Alerts
1. **Suspicious Patterns**: Monitor for unusual logout patterns
2. **Failed Requests**: Alert on high failure rates
3. **Mass Logouts**: Monitor for potential security incidents
4. **Token Revocation**: Track token revocation patterns

## Performance Considerations

### Database Optimization
1. **Bulk Revocation**: Efficient bulk updates for all-device logout
2. **Index Usage**: Optimized queries for token lookups
3. **Background Cleanup**: Async cleanup of revoked tokens

### Response Time
1. **Fast Response**: Logout operations should complete quickly
2. **Async Logging**: Don't block response on audit logging
3. **Client Timeout**: Handle slow server responses gracefully

## Integration with Other Systems

### Single Sign-On (SSO)
- Logout can be extended to revoke SSO sessions
- Consider federated logout patterns
- Implement proper redirect chains

### Mobile Push Notifications
- Notify other devices when all-device logout occurs
- Send security alerts for suspicious logout patterns
- Implement device-specific logout notifications

### Session Management
- Integration with Redis/caching layers
- Distributed session invalidation
- Cross-service token revocation

This comprehensive logout system provides enterprise-grade security hygiene with flexible logout options, detailed session management, and robust error handling for the Society Management System.