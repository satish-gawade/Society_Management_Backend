# Society Management System - User Profile CRUD API Documentation

## Overview
The User Profile CRUD API provides comprehensive user management capabilities with both self-service and admin management features. This API supports profile updates, photo uploads, mobile number validation, and user creation/management with proper RBAC enforcement and society-scoped isolation.

## Endpoints

### 1. GET /api/users/{id} - Get User Profile

#### Description
Retrieves a user profile by ID. Users can access their own profile, while admins can access any profile within their society scope.

#### Authorization
- **Self-Access**: Users can access their own profile
- **Admin Access**: Admins can access any profile within their society scope
- **SuperAdmin**: Can access any profile across all societies

#### Request
```http
GET /api/users/{userId}
Authorization: Bearer {access-token}
```

#### Success Response (200 OK)
```json
{
  "userId": "123e4567-e89b-12d3-a456-426614174000",
  "societyId": "987fcdeb-51a2-43d7-8f9e-123456789abc",
  "societyName": "Sunrise Residency",
  "fullName": "John Doe",
  "mobile": "9876543210",
  "email": "john@example.com",
  "username": "johndoe",
  "profilePhotoUrl": "/uploads/profile-photos/123e4567_637812345678901234.jpg",
  "status": 1,
  "createdAt": "2024-01-15T10:30:00Z",
  "lastPasswordChange": "2024-01-10T14:20:00Z",
  "requirePasswordChange": false,
  "roles": ["Resident"]
}
```

#### Error Responses
- **400 Bad Request**: Invalid user ID
- **403 Forbidden**: Insufficient permissions
- **404 Not Found**: User not found

### 2. GET /api/users/me - Get Current User Profile

#### Description
Retrieves the current authenticated user's profile information.

#### Authorization
- **SocietyUser**: Any authenticated user within society scope

#### Request
```http
GET /api/users/me
Authorization: Bearer {access-token}
```

#### Response
Same format as GET /api/users/{id}

### 3. PUT /api/users/me - Update Current User Profile (Self-Service)

#### Description
Allows users to update their own profile information including name, email, and profile photo.

#### Authorization
- **SocietyUser**: Any authenticated user can update their own profile

#### Request
```http
PUT /api/users/me
Authorization: Bearer {access-token}
Content-Type: multipart/form-data

Form Data:
- fullName: "John Updated Doe"
- email: "john.updated@example.com"
- profilePhoto: [image file]
```

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "Profile updated successfully",
  "user": {
    "userId": "123e4567-e89b-12d3-a456-426614174000",
    "fullName": "John Updated Doe",
    "email": "john.updated@example.com",
    "profilePhotoUrl": "/uploads/profile-photos/123e4567_637812345678901234.jpg",
    ...
  },
  "errors": []
}
```

#### Error Response (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid image file. Only JPG, PNG, and WEBP files under 5MB are allowed.",
  "user": null,
  "errors": ["Invalid file format"]
}
```

### 4. PUT /api/users/{id} - Admin Update User Profile

#### Description
Allows administrators to update any user profile within their society scope. Includes additional fields like mobile, username, and status.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin within society scope

#### Request
```http
PUT /api/users/{userId}
Authorization: Bearer {access-token}
Content-Type: multipart/form-data

Form Data:
- fullName: "John Admin Updated"
- mobile: "9876543211"
- email: "john.admin@example.com"
- username: "johndoe_updated"
- status: 1
- requirePasswordChange: false
- profilePhoto: [image file]
```

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "User updated successfully",
  "user": {
    "userId": "123e4567-e89b-12d3-a456-426614174000",
    "mobile": "9876543211",
    "username": "johndoe_updated",
    ...
  },
  "errors": []
}
```

#### Error Response (400 Bad Request)
```json
{
  "success": false,
  "message": "Validation failed",
  "user": null,
  "errors": [
    "Mobile number already exists in this society",
    "Username already exists"
  ]
}
```

### 5. POST /api/users - Create New User (Admin Only)

#### Description
Allows administrators to create new users within their society scope.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin
- **Society Scope**: SocietyAdmin can only create users within their society

#### Request
```http
POST /api/users
Authorization: Bearer {access-token}
Content-Type: multipart/form-data

Form Data:
- societyId: "987fcdeb-51a2-43d7-8f9e-123456789abc"
- fullName: "Jane Doe"
- mobile: "9876543212"
- email: "jane@example.com"
- username: "janedoe"
- status: 1
- requirePasswordChange: false
- roles: ["Resident"]
- profilePhoto: [image file]
```

#### Success Response (201 Created)
```json
{
  "success": true,
  "message": "User created successfully",
  "user": {
    "userId": "456e7890-e89b-12d3-a456-426614174000",
    "societyId": "987fcdeb-51a2-43d7-8f9e-123456789abc",
    "fullName": "Jane Doe",
    "mobile": "9876543212",
    "email": "jane@example.com",
    "status": 1,
    "roles": ["Resident"],
    ...
  },
  "errors": []
}
```

### 6. GET /api/users - Search and List Users

#### Description
Search and filter users with pagination. Admins can search users within their society scope.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin

#### Request
```http
GET /api/users?searchTerm=john&status=1&page=1&pageSize=10&sortBy=fullName&sortDescending=false
Authorization: Bearer {access-token}
```

#### Query Parameters
- `searchTerm`: Search in name, mobile, email, username
- `societyId`: Filter by society (SuperAdmin only)
- `status`: Filter by user status (0=Inactive, 1=Active, etc.)
- `roles`: Filter by roles (array)
- `page`: Page number (default: 1)
- `pageSize`: Items per page (default: 10, max: 100)
- `sortBy`: Sort field (fullName, mobile, email, createdAt)
- `sortDescending`: Sort direction (default: false)

#### Success Response (200 OK)
```json
{
  "users": [
    {
      "userId": "123e4567-e89b-12d3-a456-426614174000",
      "fullName": "John Doe",
      "mobile": "9876543210",
      "email": "john@example.com",
      "status": 1,
      "roles": ["Resident"],
      ...
    }
  ],
  "totalCount": 45,
  "page": 1,
  "pageSize": 10,
  "totalPages": 5,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

### 7. PATCH /api/users/{id}/status - Update User Status

#### Description
Updates user status (admin only). Used for activating/deactivating users.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin within society scope

#### Request
```http
PATCH /api/users/{userId}/status
Authorization: Bearer {access-token}
Content-Type: application/json

{
  "status": 0,
  "reason": "User violation of terms"
}
```

#### Status Values
- `0`: Inactive
- `1`: Active
- `2`: Suspended
- `3`: Pending

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "User status updated successfully",
  "user": {
    "userId": "123e4567-e89b-12d3-a456-426614174000",
    "status": 0,
    ...
  },
  "errors": []
}
```

### 8. PATCH /api/users/me/mobile - Update Mobile Number with OTP

#### Description
Allows users to update their mobile number after OTP verification.

#### Authorization
- **SocietyUser**: Authenticated user updating their own mobile

#### Request
```http
PATCH /api/users/me/mobile
Authorization: Bearer {access-token}
Content-Type: application/json

{
  "mobile": "9876543213",
  "otp": "123456"
}
```

#### Process Flow
1. User requests OTP for new mobile number (using existing OTP API)
2. User submits new mobile with received OTP
3. System verifies OTP and updates mobile if unique within society

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "Mobile number updated successfully",
  "user": {
    "userId": "123e4567-e89b-12d3-a456-426614174000",
    "mobile": "9876543213",
    ...
  },
  "errors": []
}
```

#### Error Responses
- **400 Bad Request**: Invalid OTP or mobile already exists

### 9. DELETE /api/users/{id} - Delete User (Soft Delete)

#### Description
Soft deletes a user by setting their status to inactive.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin within society scope

#### Request
```http
DELETE /api/users/{userId}
Authorization: Bearer {access-token}
```

#### Success Response (200 OK)
```json
{
  "success": true,
  "message": "User updated successfully",
  "user": {
    "userId": "123e4567-e89b-12d3-a456-426614174000",
    "status": 0,
    ...
  },
  "errors": []
}
```

### 10. GET /api/users/check-mobile - Check Mobile Availability

#### Description
Checks if a mobile number is available within a specific society.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin

#### Request
```http
GET /api/users/check-mobile?mobile=9876543214&societyId=987fcdeb-51a2-43d7-8f9e-123456789abc
Authorization: Bearer {access-token}
```

#### Success Response (200 OK)
```json
{
  "mobile": "9876543214",
  "societyId": "987fcdeb-51a2-43d7-8f9e-123456789abc",
  "isAvailable": true,
  "message": "Mobile number is available"
}
```

### 11. GET /api/users/check-username - Check Username Availability

#### Description
Checks if a username is available system-wide.

#### Authorization
- **AdminRoles**: SuperAdmin or SocietyAdmin

#### Request
```http
GET /api/users/check-username?username=newuser123
Authorization: Bearer {access-token}
```

#### Success Response (200 OK)
```json
{
  "username": "newuser123",
  "isAvailable": false,
  "message": "Username already exists"
}
```

## Features Implemented

### 1. Self-Service Profile Management
- **Profile Updates**: Users can update their own name, email, and photo
- **Mobile Updates**: Secure mobile number changes with OTP verification
- **Profile Photos**: Upload and manage profile pictures
- **View Profile**: Access to own profile information

### 2. Admin User Management
- **Complete CRUD**: Create, read, update, and delete users
- **Status Management**: Activate, deactivate, suspend users
- **Bulk Operations**: Search, filter, and manage multiple users
- **Role Assignment**: Assign and manage user roles

### 3. Society-Scoped Operations
- **Multi-Tenant Isolation**: Users isolated by society boundaries
- **Mobile Uniqueness**: Validate mobile numbers are unique per society
- **Admin Scope**: SocietyAdmin can only manage users in their society
- **Cross-Society Access**: SuperAdmin can access all societies

### 4. File Upload Management
- **Profile Photos**: Support for JPG, PNG, WEBP formats
- **File Validation**: Size limits (5MB) and format validation
- **Automatic Cleanup**: Delete old photos when uploading new ones
- **URL Generation**: Automatic URL generation for uploaded photos

### 5. Validation and Security
- **Input Validation**: Comprehensive validation for all fields
- **RBAC Integration**: Role-based access control for all operations
- **Society Validation**: Ensure operations stay within society scope
- **Audit Logging**: Complete logging of all profile operations

## Data Validation Rules

### Mobile Number
- **Format**: Must be a valid phone number
- **Length**: Maximum 30 characters
- **Uniqueness**: Must be unique within the same society
- **OTP Required**: Changes require OTP verification

### Email
- **Format**: Must be valid email format if provided
- **Length**: Maximum 200 characters
- **Optional**: Can be null or empty

### Full Name
- **Length**: 2-150 characters for creation, up to 150 for updates
- **Required**: Required for user creation
- **Trimming**: Automatically trimmed of whitespace

### Username
- **Length**: Maximum 100 characters
- **Uniqueness**: Must be unique system-wide
- **Optional**: Not required for all users
- **Admin Only**: Typically used for admin accounts

### Profile Photo
- **Formats**: JPG, JPEG, PNG, WEBP
- **Size Limit**: Maximum 5MB
- **Processing**: Automatic file handling and URL generation

### Status Values
- **0**: Inactive - User cannot log in
- **1**: Active - Normal user status
- **2**: Suspended - Temporary restriction
- **3**: Pending - Awaiting approval/verification

## Authorization Matrix

| Endpoint | Self-Access | SocietyAdmin | SuperAdmin | Notes |
|----------|-------------|--------------|------------|-------|
| GET /users/{id} | Own profile only | Society scope | All users | Resource ownership |
| GET /users/me | Yes | Yes | Yes | Current user |
| PUT /users/me | Yes | Yes | Yes | Self-service |
| PUT /users/{id} | No | Society scope | All users | Admin only |
| POST /users | No | Society scope | All societies | User creation |
| GET /users | No | Society scope | All societies | User listing |
| PATCH /users/{id}/status | No | Society scope | All users | Status updates |
| PATCH /users/me/mobile | Yes | Yes | Yes | With OTP |
| DELETE /users/{id} | No | Society scope | All users | Soft delete |
| GET /users/check-* | No | Yes | Yes | Availability checks |

## Error Handling

### Common Error Codes
- **400 Bad Request**: Invalid input, validation failures
- **401 Unauthorized**: Missing or invalid authentication
- **403 Forbidden**: Insufficient permissions, society scope violations
- **404 Not Found**: User or resource not found
- **409 Conflict**: Duplicate mobile/username
- **413 Payload Too Large**: File size exceeds limit
- **415 Unsupported Media Type**: Invalid file format
- **500 Internal Server Error**: System errors

### Validation Error Response Format
```json
{
  "success": false,
  "message": "Validation failed",
  "user": null,
  "errors": [
    "Mobile number already exists in this society",
    "Email format is invalid",
    "Profile photo file is too large"
  ]
}
```

## File Upload Configuration

### Supported Formats
- **Image Types**: JPEG, JPG, PNG, WEBP
- **MIME Types**: image/jpeg, image/jpg, image/png, image/webp
- **File Extensions**: .jpg, .jpeg, .png, .webp

### Storage Configuration
- **Upload Path**: `wwwroot/uploads/profile-photos/`
- **File Naming**: `{userId}_{timestamp}{extension}`
- **URL Pattern**: `/uploads/profile-photos/{filename}`
- **Cleanup**: Automatic deletion of old photos

### File Validation
- **Size Limit**: 5MB maximum
- **Format Check**: MIME type and extension validation
- **Security**: File content validation
- **Error Handling**: Graceful failure with meaningful messages

## Performance Considerations

### Database Optimization
- **Indexes**: Optimized queries on mobile, username, society
- **Pagination**: Efficient pagination with proper sorting
- **Relationships**: Proper include strategies for related data
- **Lazy Loading**: Minimal data loading where appropriate

### File Handling
- **Async Operations**: Non-blocking file upload/delete operations
- **Directory Management**: Automatic directory creation
- **Cleanup**: Background cleanup of unused files
- **Caching**: Proper HTTP caching headers for images

### Search Performance
- **Query Optimization**: Efficient search across multiple fields
- **Index Usage**: Leverages database indexes for fast searches
- **Result Limiting**: Pagination prevents large result sets
- **Filtering**: Pre-filters before sorting and pagination

## Integration Examples

### Frontend Integration (React/JavaScript)
```javascript
class UserProfileManager {
    async updateProfile(profileData, photo) {
        const formData = new FormData();
        formData.append('fullName', profileData.fullName);
        formData.append('email', profileData.email);
        if (photo) {
            formData.append('profilePhoto', photo);
        }

        const response = await fetch('/api/users/me', {
            method: 'PUT',
            headers: {
                'Authorization': `Bearer ${this.getAccessToken()}`
            },
            body: formData
        });

        return await response.json();
    }

    async updateMobile(newMobile, otp) {
        const response = await fetch('/api/users/me/mobile', {
            method: 'PATCH',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${this.getAccessToken()}`
            },
            body: JSON.stringify({
                mobile: newMobile,
                otp: otp
            })
        });

        return await response.json();
    }

    async searchUsers(filters) {
        const params = new URLSearchParams(filters);
        const response = await fetch(`/api/users?${params}`, {
            headers: {
                'Authorization': `Bearer ${this.getAccessToken()}`
            }
        });

        return await response.json();
    }
}
```

### Mobile App Integration (Flutter/Dart)
```dart
class UserProfileService {
  Future<UserProfile?> updateProfile(
    String fullName, 
    String email, 
    File? photo
  ) async {
    var request = http.MultipartRequest('PUT', Uri.parse('$baseUrl/api/users/me'));
    request.headers['Authorization'] = 'Bearer ${await getAccessToken()}';
    
    request.fields['fullName'] = fullName;
    request.fields['email'] = email;
    
    if (photo != null) {
      var multipartFile = await http.MultipartFile.fromPath(
        'profilePhoto', 
        photo.path
      );
      request.files.add(multipartFile);
    }

    var response = await request.send();
    var responseData = await response.stream.bytesToString();
    
    if (response.statusCode == 200) {
      var jsonResponse = jsonDecode(responseData);
      return UserProfile.fromJson(jsonResponse['user']);
    }
    
    throw Exception('Failed to update profile');
  }
}
```

This comprehensive User Profile CRUD API provides complete user management capabilities with proper security, validation, and society-scoped multi-tenant isolation for the Society Management System.