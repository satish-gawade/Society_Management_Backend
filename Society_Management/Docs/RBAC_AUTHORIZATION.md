# Society Management System - RBAC Policies & Authorization Documentation

## Overview
The Society Management System implements comprehensive Role-Based Access Control (RBAC) with society-scoped authorization. This system provides fine-grained access control with four distinct roles, custom authorization policies, and multi-tenant society isolation.

## Roles Definition

### 1. SuperAdmin
- **Scope**: Global system access
- **Permissions**: 
  - Cross-society operations
  - System-wide configuration
  - Manage all societies and users
  - Access all resources regardless of society
  - Credential login enabled by default

### 2. SocietyAdmin  
- **Scope**: Single society management
- **Permissions**:
  - Manage society settings and users
  - Manage residents and security personnel
  - View society-wide reports and analytics
  - Credential login enabled (if configured)
  - Cannot access other societies

### 3. Resident
- **Scope**: Individual resident access within society
- **Permissions**:
  - View own profile and data
  - Access society amenities and services
  - Submit complaints and requests
  - View own bills and payments
  - OTP-based authentication only

### 4. Security
- **Scope**: Security operations within society
- **Permissions**:
  - Visitor management and gate operations
  - Emergency response and SOS handling
  - Security incident reporting
  - View resident information for security purposes
  - OTP-based authentication primarily

## Authorization Policies

### Core Policies

#### 1. SuperAdminOnly
- **Requirement**: User must have SuperAdmin role
- **Usage**: System administration, cross-society operations
- **Implementation**: `[SuperAdminOnly]` attribute

```csharp
[SuperAdminOnly]
public async Task<IActionResult> SystemConfiguration() { }
```

#### 2. SocietyAdmin
- **Requirement**: SuperAdmin OR SocietyAdmin within same society
- **Usage**: Society management operations
- **Implementation**: `[SocietyAdmin]` attribute

```csharp
[SocietyAdmin]
public async Task<IActionResult> ManageResidents() { }
```

#### 3. AdminRoles
- **Requirement**: SuperAdmin OR SocietyAdmin (any society)
- **Usage**: General administrative operations
- **Implementation**: `[AdminRoles]` attribute

```csharp
[AdminRoles]
public async Task<IActionResult> ViewReports() { }
```

#### 4. SocietyScope
- **Requirement**: User must be authenticated and belong to a society (SuperAdmin exempt)
- **Usage**: Society-specific resource access
- **Implementation**: `[SocietyScope]` attribute

```csharp
[SocietyScope]
public async Task<IActionResult> SocietyDashboard() { }
```

#### 5. SecurityPersonnel
- **Requirement**: Security role OR Admin roles within society
- **Usage**: Security operations and visitor management
- **Implementation**: `[SecurityPersonnel]` attribute

```csharp
[SecurityPersonnel]
public async Task<IActionResult> ManageVisitors() { }
```

#### 6. ResourceOwnerOrAdmin
- **Requirement**: Resource owner OR Admin with society scope
- **Usage**: Personal data access or admin oversight
- **Implementation**: `[ResourceOwnerOrAdmin]` attribute

```csharp
[ResourceOwnerOrAdmin]
public async Task<IActionResult> ViewProfile(Guid userId) { }
```

### Advanced Policies

#### 7. CrossSociety
- **Requirement**: SuperAdmin only for operations across societies
- **Usage**: Multi-tenant operations
- **Implementation**: `[CrossSociety]` attribute

#### 8. SocietyUser
- **Requirement**: Any authenticated user within society scope
- **Usage**: Basic society access
- **Implementation**: `[SocietyUser]` attribute

#### 9. AdminOrOwnerScoped
- **Requirement**: Resource owner OR admin with society validation
- **Usage**: Data modification operations
- **Implementation**: `[AdminOrOwnerScoped]` attribute

## JWT Claims Structure

### Standard Claims
```json
{
  "sub": "user-guid",           // NameIdentifier
  "name": "John Doe",           // Name
  "phone": "+1234567890",       // MobilePhone
  "email": "john@example.com",  // Email
  "jti": "token-guid"           // JWT ID
}
```

### Custom Claims
```json
{
  "society_id": "society-guid",
  "society_name": "Sunrise Residency",
  "society_scope": "society-guid",
  "user_id": "user-guid",
  "role": ["SocietyAdmin"],
  "permission": [
    "society_admin",
    "manage_residents",
    "manage_security"
  ],
  "scope": "society"
}
```

### Permission Claims by Role

#### SuperAdmin Permissions
```json
{
  "permission": [
    "cross_society_access",
    "system_admin"
  ],
  "scope": "global"
}
```

#### SocietyAdmin Permissions
```json
{
  "permission": [
    "society_admin",
    "manage_residents", 
    "manage_security"
  ],
  "scope": "society"
}
```

#### Security Permissions
```json
{
  "permission": [
    "security_operations",
    "visitor_management"
  ],
  "scope": "society"
}
```

#### Resident Permissions
```json
{
  "permission": [
    "resident_access",
    "view_own_data"
  ],
  "scope": "society"
}
```

## Authorization Handlers

### 1. RoleAuthorizationHandler
Validates user roles against required roles for the operation.

### 2. SocietyScopeAuthorizationHandler  
Ensures users can only access resources within their society (SuperAdmin exempt).

### 3. SocietyAdminAuthorizationHandler
Validates society admin permissions with optional SuperAdmin access.

### 4. ResourceOwnershipAuthorizationHandler
Validates resource ownership or admin override permissions.

### 5. CrossSocietyAuthorizationHandler
Validates cross-society operation permissions (SuperAdmin only).

### 6. SecurityPersonnelAuthorizationHandler
Validates security personnel access with optional admin inclusion.

## Society Authorization Service

### ISocietyAuthorizationService Methods

```csharp
// Check if user belongs to specific society
Task<bool> UserBelongsToSocietyAsync(Guid userId, Guid societyId);

// Validate society scope for resource access
Task<bool> ValidateSocietyScopeAsync(ClaimsPrincipal user, Guid? resourceSocietyId);

// Check if user can access specific resource
Task<bool> CanAccessResourceAsync(ClaimsPrincipal user, Guid resourceUserId, Guid? resourceSocietyId);

// Check admin status
Task<bool> IsUserAdminAsync(Guid userId);
Task<bool> IsUserSuperAdminAsync(Guid userId);

// Extract claims
string? GetUserSocietyId(ClaimsPrincipal user);
string? GetUserId(ClaimsPrincipal user);  
List<string> GetUserRoles(ClaimsPrincipal user);
```

## Usage Examples

### Controller Implementation

```csharp
[ApiController]
[Route("api/[controller]")]
public class ResidentsController : ControllerBase
{
    // Only society admins can create residents
    [HttpPost]
    [SocietyAdmin]
    public async Task<IActionResult> CreateResident(CreateResidentDto request) { }

    // Residents can view own profile, admins can view any
    [HttpGet("{id}")]
    [ResourceOwnerOrAdmin]
    public async Task<IActionResult> GetResident(Guid id) { }

    // Only society users can list residents in their society
    [HttpGet]
    [SocietyUser]
    public async Task<IActionResult> ListResidents() { }

    // Only SuperAdmin can perform cross-society operations
    [HttpGet("cross-society")]
    [CrossSociety]
    public async Task<IActionResult> GetAllSocietyResidents() { }
}
```

### Service Layer Authorization

```csharp
public class ResidentService
{
    private readonly ISocietyAuthorizationService _authService;

    public async Task<bool> UpdateResidentAsync(Guid residentId, UpdateResidentDto dto, ClaimsPrincipal user)
    {
        // Validate society scope
        var resident = await GetResidentAsync(residentId);
        if (!await _authService.ValidateSocietyScopeAsync(user, resident.SocietyId))
        {
            return false;
        }

        // Check resource access
        if (!await _authService.CanAccessResourceAsync(user, residentId, resident.SocietyId))
        {
            return false;
        }

        // Proceed with update
        return await PerformUpdateAsync(residentId, dto);
    }
}
```

### Policy-Based Authorization

```csharp
// In controller action
[HttpPost("assign-parking")]
[Authorize(Policy = "SocietyAdmin")]
public async Task<IActionResult> AssignParking(AssignParkingDto request) 
{
    // Policy automatically validates:
    // 1. User is authenticated
    // 2. User has SuperAdmin or SocietyAdmin role  
    // 3. User belongs to the correct society (SuperAdmin exempt)
    // 4. All custom requirements are met
}

// Manual policy check
public async Task<IActionResult> CustomOperation()
{
    var authResult = await _authService.AuthorizeAsync(User, "SocietyAdmin");
    if (!authResult.Succeeded)
    {
        return Forbid();
    }
    
    // Proceed with operation
}
```

## API Endpoint Authorization Matrix

| Endpoint | Role Requirements | Society Scope | Notes |
|----------|------------------|---------------|-------|
| `POST /auth/request-otp` | None | No | Public endpoint |
| `POST /auth/verify-otp` | None | No | Public endpoint |
| `POST /auth/login` | None | No | Public endpoint |
| `POST /auth/refresh` | Authenticated | No | Token refresh |
| `GET /auth/me` | SocietyUser | Yes | Own profile |
| `GET /auth/login-history` | ResourceOwnerOrAdmin | Yes | Own/admin access |
| `POST /auth/set-password` | SocietyAdmin | Yes | Admin function |
| `GET /auth/lockout-status` | AdminRoles | Yes | Admin monitoring |
| `GET /auth/active-sessions` | SocietyUser | Yes | Own sessions |
| `POST /auth/logout-secure` | SocietyUser | Conditional | Logout operations |

## Security Considerations

### 1. Society Isolation
- Users cannot access resources from other societies (except SuperAdmin)
- All operations are scoped to user's society unless explicitly allowed
- Cross-society access requires explicit SuperAdmin authorization

### 2. Role Elevation
- No automatic role elevation within society
- Role changes require admin intervention
- SuperAdmin role cannot be assigned by society admins

### 3. Token Security
- JWT contains society scope claims for validation
- Refresh tokens are society-scoped
- Token revocation respects society boundaries

### 4. Resource Protection
- All resources include society ownership
- Access validation at both policy and service levels
- Audit trails include society information

## Configuration

### appsettings.json
```json
{
  "CredentialLoginSettings": {
    "EnableCredentialLogin": true,
    "AdminOnlyCredentialLogin": true,
    "PasswordMinLength": 8,
    "RequireUppercase": true,
    "RequireLowercase": true,
    "RequireNumbers": true,
    "RequireSpecialChars": true
  }
}
```

### Program.cs Registration
```csharp
// Authorization services
builder.Services.AddScoped<ISocietyAuthorizationService, SocietyAuthorizationService>();

// Authorization handlers
builder.Services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, SocietyScopeAuthorizationHandler>();
// ... other handlers

// Authorization policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdminOnly", policy => /* ... */);
    options.AddPolicy("SocietyAdmin", policy => /* ... */);
    // ... other policies
});
```

## Testing Authorization

### Unit Tests
```csharp
[Test]
public async Task SocietyScopeHandler_AllowsSuperAdmin_ReturnsSuccess()
{
    // Arrange
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, "user-id"),
        new Claim(ClaimTypes.Role, "SuperAdmin")
    };
    var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    var context = new AuthorizationHandlerContext(
        new[] { new SocietyScopeRequirement() }, user, null);

    // Act
    await _handler.HandleAsync(context);

    // Assert
    Assert.That(context.HasSucceeded, Is.True);
}
```

### Integration Tests
```csharp
[Test]
public async Task GetResident_WithSocietyAdmin_ReturnsResident()
{
    // Arrange
    var token = GenerateTokenForRole("SocietyAdmin", societyId);
    _client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", token);

    // Act
    var response = await _client.GetAsync($"/api/residents/{residentId}");

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
}
```

## Monitoring and Auditing

### Authorization Metrics
- Failed authorization attempts by policy
- Cross-society access patterns  
- Role-based access patterns
- Society scope violations

### Security Events
- Unauthorized access attempts
- Role escalation attempts
- Cross-society access violations
- Policy bypass attempts

This RBAC system provides enterprise-grade authorization with proper society isolation, role-based access control, and comprehensive security measures for the Society Management System.