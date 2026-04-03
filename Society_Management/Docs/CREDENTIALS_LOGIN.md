# Society Management System - Credentials Login Documentation

## Overview
The Credentials Login feature provides an optional username/password authentication method, primarily designed as an admin backdoor when OTP-based authentication is not feasible. This feature integrates with the existing lockout and audit systems.

## Key Features

### 1. **Optional & Configurable**
- **Disabled by default** - Must be explicitly enabled in configuration
- **Admin-only restriction** - Can be restricted to SuperAdmin and SocietyAdmin roles only
- **Full lockout integration** - Uses the same failed attempt lockout system as OTP login
- **Comprehensive audit logging** - All credential login attempts are logged

### 2. **Security Features**
- **Strong password requirements** - Configurable password complexity rules
- **Secure password storage** - PBKDF2 hashing with salt (100,000 iterations)
- **Username uniqueness** - Prevents duplicate usernames across the system
- **Password expiry** - Configurable password expiration policies
- **Brute-force protection** - Integrated with existing lockout mechanism

### 3. **Admin Management**
- **Role-based access** - Set password endpoint restricted to admins
- **Flexible configuration** - Enable/disable through appsettings.json
- **Password strength validation** - Enforces password complexity rules
- **Audit trail** - Complete logging of all authentication attempts

## Configuration

### appsettings.json Configuration
```json
{
  "CredentialLoginSettings": {
    "EnableCredentialLogin": true,        // Enable/disable feature
    "AdminOnlyCredentialLogin": true,     // Restrict to admin roles only
    "PasswordMinLength": 8,               // Minimum password length
    "RequireUppercase": true,             // Require uppercase letters
    "RequireLowercase": true,             // Require lowercase letters
    "RequireNumbers": true,               // Require numbers
    "RequireSpecialChars": true,          // Require special characters
    "PasswordExpiryDays": 90,             // Password expiration (0 = no expiry)
    "MaxPasswordHistory": 5               // Prevent password reuse (future feature)
  }
}
```

### Security Settings Explanation
- **EnableCredentialLogin**: Master switch to enable/disable the feature
- **AdminOnlyCredentialLogin**: When true, only users with SuperAdmin or SocietyAdmin roles can use credential login
- **Password Complexity**: Multiple rules to ensure strong passwords
- **Password Expiry**: Automatic password expiration with configurable duration

## Database Schema Changes

### User Table Additions
```sql
-- New columns added to existing User table
ALTER TABLE [User] ADD
    Username NVARCHAR(100) NULL,           -- Unique username for login
    PasswordHash VARBINARY(MAX) NULL,      -- PBKDF2 hashed password
    PasswordSalt VARBINARY(MAX) NULL,      -- Random salt for password
    LastPasswordChange DATETIME2 NULL,     -- Track password changes
    RequirePasswordChange BIT DEFAULT 0    -- Force password change flag

-- Add unique constraint for username
CREATE UNIQUE NONCLUSTERED INDEX IX_User_Username 
    ON [User] (Username) 
    WHERE Username IS NOT NULL
```

## API Endpoints

### 1. Credential Login
**Endpoint**: `POST /api/auth/login`

**Request Body**:
```json
{
  "username": "admin",
  "password": "SecurePass123!",
  "societyId": "guid-here",              // Optional
  "ipAddress": "192.168.1.1",           // Auto-detected if not provided
  "userAgent": "Mozilla/5.0...",        // Auto-detected if not provided
  "deviceType": "WEB"                   // Auto-detected if not provided
}
```

**Success Response (200 OK)**:
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "base64-encoded-refresh-token",
  "user": {
    "userId": "guid-here",
    "fullName": "System Administrator",
    "mobile": "1234567890",
    "email": "admin@society.com",
    "societyId": "guid-here",
    "societyName": "Sunrise Residency",
    "roles": ["SuperAdmin"]
  },
  "message": "Login successful",
  "isLockedOut": false
}
```

**Failed Response Examples**:
```json
// Feature disabled
{
  "success": false,
  "message": "Credential login is not enabled"
}

// Invalid credentials
{
  "success": false,
  "message": "Invalid username or password",
  "remainingAttempts": 3
}

// Account locked
{
  "success": false,
  "message": "Account is locked until 14:30 UTC due to multiple failed attempts",
  "isLockedOut": true,
  "lockoutUntil": "2024-01-15T14:30:00Z",
  "remainingAttempts": 0
}

// Non-admin user (when AdminOnlyCredentialLogin is true)
{
  "success": false,
  "message": "Credential login is restricted to admin users"
}

// Password change required
{
  "success": true,
  "token": "...",
  "user": {...},
  "message": "Login successful. Password change required."
}
```

### 2. Set User Password
**Endpoint**: `POST /api/auth/set-password`
**Authorization**: Requires SuperAdmin or SocietyAdmin role

**Request Body**:
```json
{
  "userId": "guid-here",
  "username": "admin123",
  "password": "NewSecurePass123!",
  "confirmPassword": "NewSecurePass123!"
}
```

**Success Response (200 OK)**:
```json
{
  "success": true,
  "message": "Password set successfully"
}
```

**Validation Error Examples**:
```json
// Weak password
{
  "success": false,
  "message": "Password validation failed: Password must contain at least one uppercase letter, Password must contain at least one special character"
}

// Username taken
{
  "success": false,
  "message": "Username is already taken"
}

// Feature disabled
{
  "success": false,
  "message": "Credential login is not enabled"
}
```

## Service Architecture

### 1. PasswordService
```csharp
public interface IPasswordService
{
    (byte[] hash, byte[] salt) HashPassword(string password);
    bool VerifyPassword(string password, byte[] hash, byte[] salt);
    bool ValidatePasswordStrength(string password, out List<string> errors);
    string GenerateSecurePassword(int length = 12);
}
```

**Key Features**:
- **PBKDF2 Hashing**: 100,000 iterations with SHA256
- **Random Salt Generation**: 32-byte cryptographically secure random salt
- **Constant-time Comparison**: Prevents timing attacks during verification
- **Password Strength Validation**: Configurable complexity rules
- **Secure Password Generation**: Creates strong passwords automatically

### 2. AuthService Integration
The credential login functionality is seamlessly integrated into the existing AuthService with:

- **Lockout Integration**: Uses the same FailedAttemptLockoutService as OTP login
- **Audit Logging**: Records all attempts in LoginHistory with "CREDENTIALS" method
- **Role Validation**: Checks user roles for admin-only restrictions
- **Token Generation**: Uses the same JWT service as OTP login

## Usage Examples

### 1. Enable Credential Login for Admins
```bash
# 1. Update appsettings.json to enable the feature
# 2. Set password for an admin user
curl -X POST "https://api.societymanagement.com/api/auth/set-password" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer admin-jwt-token" \
  -d '{
    "userId": "admin-user-guid",
    "username": "superadmin",
    "password": "SecureAdminPass123!",
    "confirmPassword": "SecureAdminPass123!"
  }'
```

### 2. Login with Credentials
```bash
curl -X POST "https://api.societymanagement.com/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "superadmin",
    "password": "SecureAdminPass123!"
  }'
```

### 3. Check if Feature is Available
```bash
# Try login - if disabled, will return appropriate error
curl -X POST "https://api.societymanagement.com/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "test",
    "password": "test"
  }'
```

## Security Considerations

### 1. **Password Security**
- **Strong Hashing**: PBKDF2 with 100,000 iterations and SHA256
- **Unique Salts**: Each password gets a cryptographically secure random salt
- **Constant-time Comparison**: Prevents timing attacks during verification
- **Memory Protection**: Passwords cleared from memory after hashing

### 2. **Access Control**
- **Role-based Restrictions**: Admin-only mode prevents credential login for regular users
- **Username Uniqueness**: Prevents account confusion and ensures proper access control
- **Configuration Control**: Feature can be completely disabled via configuration

### 3. **Audit & Monitoring**
- **Complete Logging**: All login attempts logged with detailed context
- **Failed Attempt Tracking**: Integrated with existing lockout mechanism
- **Device Tracking**: Records IP addresses, user agents, and device types
- **Security Events**: Password changes and admin actions are logged

### 4. **Attack Prevention**
- **Brute-force Protection**: Same 5-attempt lockout as OTP login
- **Username Enumeration**: Generic error messages prevent user discovery
- **Timing Attacks**: Constant-time operations throughout authentication
- **Password History**: (Future) Prevent password reuse

## Operational Guidelines

### 1. **Initial Setup**
1. **Enable Feature**: Set `EnableCredentialLogin: true` in appsettings.json
2. **Configure Policies**: Set password complexity and expiry rules
3. **Create Admin Credentials**: Use `/set-password` endpoint for admin users
4. **Test Access**: Verify login works and lockout functions properly

### 2. **Password Management**
- **Regular Rotation**: Enforce password changes based on expiry policy
- **Strong Passwords**: Use password strength validation to ensure security
- **Admin Oversight**: Only admins can set passwords for other users
- **Emergency Access**: Provides backup when OTP systems are unavailable

### 3. **Monitoring & Maintenance**
- **Failed Attempts**: Monitor for unusual failed login patterns
- **Password Expiry**: Track and manage password expiration
- **Usage Patterns**: Analyze credential vs OTP login usage
- **Security Alerts**: Set up alerts for admin credential usage

## Integration with Existing Systems

### 1. **Lockout System**
- **Shared Logic**: Uses same FailedAttemptLockoutService as OTP login
- **Unified Tracking**: Failed attempts count toward same lockout threshold
- **Consistent Timing**: Same 30-minute lockout period
- **Cross-method Protection**: Lockout applies to both OTP and credential attempts

### 2. **Audit System**
- **Login History**: All attempts recorded in same LoginHistory table
- **Method Tracking**: "CREDENTIALS" vs "OTP" method distinction
- **Complete Context**: IP, user agent, device type, and failure reasons
- **Unified Reporting**: Same reporting tools work for both authentication methods

### 3. **Role System**
- **Existing Roles**: Works with existing SuperAdmin, SocietyAdmin, Resident, Security roles
- **Permission Integration**: Respects existing role-based access controls
- **JWT Claims**: Same token structure and claims as OTP authentication

## Troubleshooting

### Common Issues

1. **"Credential login is not enabled"**
   - Check `EnableCredentialLogin` setting in appsettings.json
   - Restart application after configuration changes

2. **"Credential login is restricted to admin users"**
   - User doesn't have SuperAdmin or SocietyAdmin role
   - Check `AdminOnlyCredentialLogin` setting

3. **"Username is already taken"**
   - Choose a different username
   - Check existing usernames in database

4. **"Password validation failed"**
   - Review password complexity requirements
   - Ensure password meets all configured rules

5. **"Account is locked"**
   - Wait for lockout period to expire (30 minutes)
   - Check failed attempt logs for patterns

### Monitoring Queries

```sql
-- Check users with credential login enabled
SELECT UserId, FullName, Username, LastPasswordChange, RequirePasswordChange
FROM [User] 
WHERE Username IS NOT NULL;

-- Recent credential login attempts
SELECT TOP 50 *
FROM LoginHistory 
WHERE LoginMethod = 'CREDENTIALS'
ORDER BY CreatedAt DESC;

-- Failed credential attempts in last 24 hours
SELECT Mobile, COUNT(*) as FailedAttempts
FROM LoginHistory 
WHERE LoginMethod = 'CREDENTIALS' 
  AND LoginStatus = 'FAILED'
  AND CreatedAt > DATEADD(hour, -24, GETUTCDATE())
GROUP BY Mobile
ORDER BY FailedAttempts DESC;
```

This credential login system provides a secure, auditable, and configurable backup authentication method while maintaining the same high security standards as the primary OTP-based system.