# Profile Photo Upload API Documentation

## Overview
The Profile Photo Upload system provides secure, Azure Blob Storage-based profile photo management with comprehensive image validation, processing, and SAS URL generation for secure access.

## Features
- **Azure Blob Storage Integration**: Cloud-based storage for scalability and reliability
- **Image Validation & Processing**: Comprehensive validation with automatic resizing and optimization
- **SAS URL Generation**: Secure, time-limited access URLs for profile photos
- **RBAC Authorization**: Users can manage their own photos, admins can manage any photo within society scope
- **Image Optimization**: Automatic resizing and compression for optimal performance
- **Multiple Format Support**: JPEG, PNG, and WebP formats supported

## API Endpoints

### 1. Upload Profile Photo
Upload or update a user's profile photo.

**Endpoint**: `POST /api/users/{id}/photo`

**Authorization**: `[ResourceOwnerOrAdmin]` - Users can upload their own photo, admins can upload for any user in their society

**Parameters**:
- `id` (path, required): User ID (GUID)
- `photoFile` (form-data, required): Image file to upload

**Request**:
```http
POST /api/users/123e4567-e89b-12d3-a456-426614174000/photo
Authorization: Bearer {jwt_token}
Content-Type: multipart/form-data

Form Data:
photoFile: [binary image file]
```

**Response**:
```json
{
  "success": true,
  "message": "Profile photo updated successfully",
  "photoUrl": "https://storageaccount.blob.core.windows.net/profile-photos/123e4567-e89b-12d3-a456-426614174000/photo_20240315_143022.jpg?sv=2022-11-02&ss=b&srt=o&sp=r&se=2024-03-16T14:30:22Z&st=2024-03-15T14:30:22Z&spr=https&sig=signature",
  "errors": []
}
```

**Error Response**:
```json
{
  "success": false,
  "message": "File validation failed",
  "photoUrl": null,
  "errors": [
    "Image dimensions must be at least 100x100 pixels",
    "File size must not exceed 10 MB"
  ]
}
```

### 2. Get Profile Photo URL
Retrieve a secure SAS URL for a user's profile photo.

**Endpoint**: `GET /api/users/{id}/photo`

**Authorization**: `[ResourceOwnerOrAdmin]` - Users can access their own photo URL, admins can access any photo URL in their society

**Parameters**:
- `id` (path, required): User ID (GUID)

**Request**:
```http
GET /api/users/123e4567-e89b-12d3-a456-426614174000/photo
Authorization: Bearer {jwt_token}
```

**Response**:
```json
{
  "success": true,
  "photoUrl": "https://storageaccount.blob.core.windows.net/profile-photos/123e4567-e89b-12d3-a456-426614174000/photo_20240315_143022.jpg?sv=2022-11-02&ss=b&srt=o&sp=r&se=2024-03-16T14:30:22Z&st=2024-03-15T14:30:22Z&spr=https&sig=signature",
  "message": "Profile photo retrieved successfully"
}
```

**Not Found Response**:
```json
{
  "success": false,
  "message": "Profile photo not found"
}
```

## Configuration

### appsettings.json Configuration
```json
{
  "BlobStorage": {
    "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=yourstorageaccount;AccountKey=yourkey==;EndpointSuffix=core.windows.net",
    "ProfilePhotosContainer": "profile-photos",
    "SasTokenExpiryHours": 24,
    "MaxFileSizeMB": 10,
    "MaxImageWidth": 2048,
    "MaxImageHeight": 2048,
    "MinImageWidth": 100,
    "MinImageHeight": 100,
    "ImageQuality": 85,
    "ProcessedImageMaxWidth": 800,
    "ProcessedImageMaxHeight": 800,
    "AllowedMimeTypes": ["image/jpeg", "image/jpg", "image/png", "image/webp"],
    "AllowedExtensions": [".jpg", ".jpeg", ".png", ".webp"]
  }
}
```

### Development Configuration
For local development, you can use the Azure Storage Emulator:
```json
{
  "BlobStorage": {
    "ConnectionString": "UseDevelopmentStorage=true"
  }
}
```

## Image Validation Rules

### File Size
- **Maximum**: 10 MB (configurable)
- **Validation**: File size checked before processing

### Image Dimensions
- **Minimum**: 100x100 pixels (configurable)
- **Maximum**: 2048x2048 pixels (configurable)
- **Processed Size**: Automatically resized to max 800x800 pixels (configurable)

### Supported Formats
- **JPEG** (.jpg, .jpeg)
- **PNG** (.png)
- **WebP** (.webp)

### Image Processing
- **Automatic Resizing**: Large images are automatically resized to optimal dimensions
- **Compression**: JPEG quality compression (85% by default)
- **Format Preservation**: Original format is maintained where possible

## Security Features

### Authorization
- **Self-Service**: Users can manage their own profile photos
- **Admin Management**: Society admins can manage photos for users in their society
- **Cross-Society Protection**: Admins cannot access photos from other societies

### Secure Access
- **SAS URLs**: Time-limited, signed URLs for secure photo access
- **No Public Access**: All photos require authentication to view
- **Token Expiry**: SAS URLs expire after 24 hours by default

### Data Protection
- **Unique File Names**: Photos stored with timestamped, unique filenames
- **User Isolation**: Each user's photos stored in separate blob prefix
- **Automatic Cleanup**: Old photos automatically removed when new ones uploaded

## Error Handling

### Common Error Scenarios

1. **File Too Large**
   - Status: 400 Bad Request
   - Message: "File size must not exceed 10 MB"

2. **Invalid File Type**
   - Status: 400 Bad Request
   - Message: "Invalid file type. Allowed types: image/jpeg, image/jpg, image/png, image/webp"

3. **Image Too Small**
   - Status: 400 Bad Request
   - Message: "Image dimensions must be at least 100x100 pixels"

4. **Unauthorized Access**
   - Status: 403 Forbidden
   - Message: Access denied due to insufficient permissions

5. **User Not Found**
   - Status: 404 Not Found
   - Message: "User not found"

6. **Photo Not Found**
   - Status: 404 Not Found
   - Message: "Profile photo not found"

## Usage Examples

### Upload Profile Photo (JavaScript/Fetch)
```javascript
const uploadPhoto = async (userId, photoFile) => {
  const formData = new FormData();
  formData.append('photoFile', photoFile);

  const response = await fetch(`/api/users/${userId}/photo`, {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${authToken}`
    },
    body: formData
  });

  return await response.json();
};
```

### Get Profile Photo URL (JavaScript/Fetch)
```javascript
const getProfilePhotoUrl = async (userId) => {
  const response = await fetch(`/api/users/${userId}/photo`, {
    headers: {
      'Authorization': `Bearer ${authToken}`
    }
  });

  const result = await response.json();
  return result.photoUrl;
};
```

### Upload Photo (C# Client)
```csharp
public async Task<ProfilePhotoResponseDto> UploadProfilePhotoAsync(Guid userId, IFormFile photoFile)
{
    using var client = new HttpClient();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

    using var content = new MultipartFormDataContent();
    using var fileContent = new StreamContent(photoFile.OpenReadStream());
    fileContent.Headers.ContentType = new MediaTypeHeaderValue(photoFile.ContentType);
    content.Add(fileContent, "photoFile", photoFile.FileName);

    var response = await client.PostAsync($"/api/users/{userId}/photo", content);
    var result = await response.Content.ReadFromJsonAsync<ProfilePhotoResponseDto>();
    
    return result;
}
```

## Performance Considerations

### Image Processing
- **Async Operations**: All image processing operations are asynchronous
- **Memory Management**: Images processed in streams to minimize memory usage
- **Automatic Optimization**: Large images automatically resized for optimal performance

### Caching
- **SAS URL Caching**: Consider caching SAS URLs on client side (respect expiry)
- **CDN Integration**: Azure Blob Storage can be integrated with CDN for global distribution

### Scalability
- **Azure Blob Storage**: Highly scalable cloud storage solution
- **Container Organization**: Photos organized by user ID for optimal access patterns
- **Parallel Processing**: Multiple photos can be processed concurrently

## Monitoring and Logging

### Application Logs
- Photo upload attempts (success/failure)
- File validation results
- Image processing operations
- SAS URL generation
- Error conditions and exceptions

### Azure Storage Logs
- Blob access patterns
- Storage account metrics
- Cost optimization insights

## Best Practices

### Client-Side
1. **File Size Check**: Validate file size before upload to provide immediate feedback
2. **Format Validation**: Check file extension and MIME type client-side
3. **Progress Indication**: Show upload progress for better user experience
4. **Error Handling**: Provide clear error messages for validation failures

### Server-Side
1. **Comprehensive Validation**: Always validate on server regardless of client validation
2. **Async Operations**: Use async/await for all I/O operations
3. **Error Logging**: Log all errors for debugging and monitoring
4. **Resource Cleanup**: Properly dispose of streams and temporary resources

### Security
1. **Regular Token Rotation**: Ensure SAS tokens have appropriate expiry times
2. **Access Monitoring**: Monitor blob access patterns for unusual activity
3. **HTTPS Only**: Always use HTTPS for photo uploads and access
4. **Input Sanitization**: Validate all input parameters

## Troubleshooting

### Common Issues

1. **Azure Storage Connection Issues**
   - Verify connection string in configuration
   - Check storage account access keys
   - Ensure storage account is accessible from application network

2. **Image Processing Failures**
   - Check if SixLabors.ImageSharp package is installed
   - Verify image file is not corrupted
   - Ensure sufficient memory for image processing

3. **SAS URL Generation Failures**
   - Verify blob exists in storage
   - Check storage account permissions
   - Ensure system clock is synchronized

4. **Upload Timeouts**
   - Check file size limits
   - Verify network connectivity
   - Consider increasing request timeout limits

## Conclusion

The Profile Photo Upload system provides a comprehensive, secure, and scalable solution for managing user profile photos. With Azure Blob Storage integration, comprehensive validation, and RBAC authorization, it ensures both security and performance while providing a smooth user experience.

For additional support or questions about implementation, refer to the Azure Blob Storage documentation or contact the development team.