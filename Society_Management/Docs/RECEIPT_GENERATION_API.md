# Receipt Generation System API Documentation

## Overview
The Receipt Generation system provides comprehensive digital receipt management for completed payments. It automatically generates professional PDF receipts, stores them securely in blob storage, and delivers them via email/SMS notifications.

## Table of Contents
- [Features](#features)
- [Architecture](#architecture)
- [API Endpoints](#api-endpoints)
- [Receipt Generation](#receipt-generation)
- [Bulk Operations](#bulk-operations)
- [Receipt Templates](#receipt-templates)
- [Background Services](#background-services)
- [Error Handling](#error-handling)
- [Security](#security)
- [Configuration](#configuration)

## Features

### Core Capabilities
- **Automated Receipt Generation**: Auto-generate receipts when payments complete
- **Professional PDF Creation**: Generate branded PDF receipts with customizable templates
- **Secure Storage**: Store receipts in Azure Blob Storage with signed download URLs
- **Multi-channel Delivery**: Send receipts via email and SMS
- **Bulk Processing**: Process multiple receipts simultaneously
- **Template Customization**: Customize receipt appearance per society
- **Delivery Tracking**: Track email/SMS delivery status and attempts
- **Analytics**: Comprehensive receipt statistics and reporting

### PDF Features
- Professional layout with company branding
- Payment details and breakdown
- Property and payer information
- QR codes for verification (optional)
- Customizable colors and styling
- Multiple template support

## Architecture

### Components
1. **ReceiptGenerationService**: Core service for receipt operations
2. **ReceiptController**: REST API endpoints
3. **Background Services**: Automated processing and cleanup
4. **PDF Generation**: iText7-based PDF creation
5. **Blob Storage**: Azure Blob Storage integration
6. **Notification Services**: Email/SMS delivery

### Data Flow
```
Payment Complete → Auto Receipt Generation → PDF Creation → 
Blob Storage Upload → Email/SMS Delivery → Delivery Tracking
```

## API Endpoints

### Base URL: `/api/receipts`

#### Receipt Generation

##### Generate Receipt
```http
POST /api/receipts/generate
Authorization: Bearer {token}
Content-Type: application/json

{
  "paymentId": "guid",
  "forceRegenerate": false,
  "customReceiptNumber": "string",
  "notes": "string",
  "sendEmail": true,
  "sendSms": false
}
```

**Response:**
```json
{
  "success": true,
  "message": "Receipt generated successfully",
  "receipt": {
    "receiptId": "guid",
    "receiptNumber": "RCP-2024-01-0001",
    "paymentId": "guid",
    "billId": "guid",
    "societyId": "guid",
    "userId": "guid",
    "unitId": "guid",
    "generatedAt": "2024-01-15T10:30:00Z",
    "status": "Generated",
    "pdfUrl": "https://storage.blob/receipts/...",
    "pdfFileName": "receipt-RCP-2024-01-0001-20240115.pdf",
    "pdfFileSize": 245760,
    "emailSent": true,
    "smsSent": false,
    "emailSentAt": "2024-01-15T10:31:00Z",
    "societyName": "Sunshine Apartments",
    "userFullName": "John Doe",
    "userEmail": "john.doe@example.com",
    "unitNumber": "A-101",
    "paymentMethod": "Credit Card",
    "paymentAmount": 5000.00,
    "formattedAddress": "Unit A-101, Tower A, Sunshine Apartments",
    "timeAgo": "5 minutes ago",
    "receiptDetails": {
      "receiptNumber": "RCP-2024-01-0001",
      "receiptDate": "2024-01-15T10:30:00Z",
      "paymentMethod": "Credit Card",
      "gatewayTransactionId": "txn_123456789",
      "amountPaid": 5000.00,
      "currency": "INR",
      "payerName": "John Doe",
      "payerEmail": "john.doe@example.com",
      "payerMobile": "+91-9876543210",
      "societyName": "Sunshine Apartments",
      "unitNumber": "A-101",
      "buildingName": "Tower A",
      "wingName": "North Wing",
      "fullAddress": "Unit A-101, North Wing, Tower A",
      "billNumber": "BILL-2024-01-0001",
      "billDate": "2024-01-01T00:00:00Z",
      "billDueDate": "2024-01-10T00:00:00Z",
      "billType": "Maintenance",
      "billDescription": "Monthly Maintenance Fee - January 2024",
      "billAmount": 4500.00,
      "lateFeeAmount": 500.00,
      "totalBillAmount": 5000.00,
      "paymentBreakdown": [
        {
          "description": "Monthly Maintenance Fee - January 2024",
          "amount": 4500.00,
          "type": "MaintenanceFee"
        },
        {
          "description": "Late Fee",
          "amount": 500.00,
          "type": "LateFee"
        }
      ]
    }
  }
}
```

##### Bulk Receipt Generation
```http
POST /api/receipts/generate/bulk
Authorization: Bearer {token}
Content-Type: application/json

{
  "paymentIds": ["guid1", "guid2", "guid3"],
  "forceRegenerate": false,
  "sendEmail": true,
  "sendSms": false,
  "continueOnError": true,
  "maxConcurrency": 5
}
```

**Response:**
```json
{
  "success": true,
  "message": "Processed 3 of 3 receipts",
  "totalRequested": 3,
  "generatedSuccessfully": 3,
  "failed": 0,
  "skipped": 0,
  "totalProcessingTime": "00:00:15.123",
  "results": [
    {
      "paymentId": "guid1",
      "success": true,
      "message": "Receipt generated successfully",
      "receipt": { /* receipt object */ }
    }
  ]
}
```

#### Receipt Retrieval

##### Get Receipt by ID
```http
GET /api/receipts/{receiptId}
Authorization: Bearer {token}
```

##### Get Receipt by Number
```http
GET /api/receipts/number/{receiptNumber}
Authorization: Bearer {token}
```

##### Search Receipts
```http
GET /api/receipts/search?societyId=guid&userId=guid&status=Generated&page=1&pageSize=20
Authorization: Bearer {token}
```

Query Parameters:
- `societyId` (optional): Filter by society
- `userId` (optional): Filter by user
- `unitId` (optional): Filter by unit
- `paymentId` (optional): Filter by payment
- `receiptNumber` (optional): Filter by receipt number
- `status` (optional): Filter by status (Generated, Sent, Failed)
- `paymentMethod` (optional): Filter by payment method
- `generatedAfter` (optional): Filter by generation date
- `generatedBefore` (optional): Filter by generation date
- `minAmount` (optional): Minimum payment amount
- `maxAmount` (optional): Maximum payment amount
- `emailSent` (optional): Filter by email delivery status
- `smsSent` (optional): Filter by SMS delivery status
- `sortBy` (optional): Sort field (default: GeneratedAt)
- `sortDescending` (optional): Sort direction (default: true)
- `page` (optional): Page number (default: 1)
- `pageSize` (optional): Page size (default: 20, max: 100)

##### Get My Receipts
```http
GET /api/receipts/my-receipts?page=1&pageSize=20
Authorization: Bearer {token}
```

##### Get User Receipts (Admin)
```http
GET /api/receipts/user/{userId}?page=1&pageSize=20
Authorization: Bearer {token}
Requires: AdminRoles policy
```

#### Receipt Download

##### Download Receipt PDF
```http
GET /api/receipts/{receiptId}/download
Authorization: Bearer {token}
```

Returns the PDF file as a binary stream.

##### Get Download URL
```http
GET /api/receipts/{receiptId}/download-url
Authorization: Bearer {token}
```

**Response:**
```json
{
  "receiptId": "guid",
  "receiptNumber": "RCP-2024-01-0001",
  "fileName": "receipt-RCP-2024-01-0001-20240115.pdf",
  "contentType": "application/pdf",
  "downloadUrl": "https://storage.blob/receipts/...?sig=...",
  "expiresAt": "2024-01-15T11:30:00Z",
  "fileSizeBytes": 245760
}
```

#### Receipt Delivery

##### Send Receipt
```http
POST /api/receipts/send
Authorization: Bearer {token}
Content-Type: application/json

{
  "receiptId": "guid",
  "sendEmail": true,
  "sendSms": false,
  "customEmail": "custom@example.com",
  "customMobile": "+91-9876543210",
  "customMessage": "Your payment receipt is attached."
}
```

#### Statistics and Analytics

##### Get Receipt Statistics
```http
GET /api/receipts/statistics?societyId=guid&userId=guid
Authorization: Bearer {token}
```

**Response:**
```json
{
  "totalReceipts": 150,
  "receiptsThisMonth": 25,
  "receiptsThisYear": 125,
  "totalReceiptAmount": 750000.00,
  "amountThisMonth": 125000.00,
  "amountThisYear": 625000.00,
  "receiptsByPaymentMethod": {
    "Credit Card": 80,
    "UPI": 45,
    "Net Banking": 25
  },
  "receiptsByStatus": {
    "Generated": 145,
    "Failed": 5
  },
  "amountByPaymentMethod": {
    "Credit Card": 400000.00,
    "UPI": 225000.00,
    "Net Banking": 125000.00
  },
  "emailsSent": 140,
  "smssSent": 75,
  "emailDeliveryRate": 93.33,
  "smsDeliveryRate": 50.00,
  "recentReceipts": [ /* array of receipt objects */ ],
  "largestReceipts": [ /* array of receipt objects */ ]
}
```

#### Receipt Templates

##### Get Receipt Template
```http
GET /api/receipts/template
Authorization: Bearer {token}
Requires: AdminRoles policy
```

**Response:**
```json
{
  "templateName": "Default",
  "logoUrl": "https://storage.blob/logos/society-logo.png",
  "companyName": "Sunshine Apartments",
  "companyAddress": "123 Main Street, City, State 12345",
  "companyPhone": "+91-11-12345678",
  "companyEmail": "admin@sunshineapts.com",
  "companyWebsite": "https://sunshineapts.com",
  "headerColor": "#2563eb",
  "accentColor": "#1e40af",
  "footerText": "Thank you for your payment!",
  "includeBillDetails": true,
  "includePaymentBreakdown": true,
  "includeQrCode": false,
  "customFields": {
    "field1": "value1"
  }
}
```

##### Update Receipt Template
```http
PUT /api/receipts/template
Authorization: Bearer {token}
Requires: AdminRoles policy
Content-Type: application/json

{
  "templateName": "Custom",
  "logoUrl": "https://storage.blob/logos/society-logo.png",
  "companyName": "Sunshine Apartments",
  "companyAddress": "123 Main Street, City, State 12345",
  "companyPhone": "+91-11-12345678",
  "companyEmail": "admin@sunshineapts.com",
  "companyWebsite": "https://sunshineapts.com",
  "headerColor": "#2563eb",
  "accentColor": "#1e40af",
  "footerText": "Thank you for your payment!",
  "includeBillDetails": true,
  "includePaymentBreakdown": true,
  "includeQrCode": true,
  "customFields": {
    "gstNumber": "27AABCU9603R1Z1",
    "panNumber": "AABCU9603R"
  }
}
```

#### Utility Endpoints

##### Check Receipt Exists
```http
GET /api/receipts/exists/{paymentId}
Authorization: Bearer {token}
```

**Response:**
```json
{
  "exists": true
}
```

##### Get Next Receipt Number
```http
GET /api/receipts/next-number
Authorization: Bearer {token}
Requires: AdminRoles policy
```

**Response:**
```json
{
  "receiptNumber": "RCP-2024-01-0025"
}
```

##### Health Check
```http
GET /api/receipts/health
```

**Response:**
```json
{
  "service": "ReceiptController",
  "status": "healthy",
  "timestamp": "2024-01-15T10:30:00Z",
  "version": "1.0.0"
}
```

## Receipt Generation

### Automatic Generation
- Receipts are automatically generated when payments complete successfully
- Triggered by the AutoReceiptGenerationService background service
- Runs every 2 minutes to check for new successful payments
- Processes payments from the last 24 hours to catch any missed ones

### Manual Generation
- Admin users can manually generate receipts using the generate endpoint
- Supports custom receipt numbers and notes
- Can force regeneration of existing receipts
- Immediate email/SMS delivery options

### Receipt Numbering
- Format: `RCP-YYYY-MM-NNNN`
- Example: `RCP-2024-01-0001`
- Sequential numbering per society per month
- Automatic generation with uniqueness validation

## Bulk Operations

### Bulk Generation
- Process multiple receipts simultaneously
- Configurable concurrency limits (default: 5)
- Continue processing on errors option
- Detailed results for each receipt
- Processing time tracking

### Performance Considerations
- Maximum 50 receipts per bulk request
- 1-second delay between individual receipts
- Parallel processing with semaphore control
- Memory-efficient streaming for large PDFs

## Receipt Templates

### Template Features
- Society-specific customization
- Company branding (logo, colors, contact info)
- Configurable sections (bill details, breakdown, QR codes)
- Custom fields support
- Professional PDF formatting

### Template Configuration
- JSON-based custom fields
- Color customization (hex codes)
- Optional elements toggle
- Default template fallback
- Version control and audit trails

## Background Services

### AutoReceiptGenerationService
- **Purpose**: Automatically generate receipts for completed payments
- **Frequency**: Every 2 minutes
- **Scope**: Processes payments from last 24 hours
- **Batch Size**: 50 payments per run
- **Features**: Error handling, retry logic, progress tracking

### ReceiptCleanupService
- **Purpose**: Clean up old receipts and failed generations
- **Frequency**: Every 6 hours
- **Functions**:
  - Remove failed receipts older than 7 days
  - Clean up old delivery attempts (30+ days)
  - Delete orphaned blob files
  - Retry failed generations (< 24 hours, max 3 attempts)

### ReceiptDeliveryRetryService
- **Purpose**: Retry failed email/SMS deliveries
- **Frequency**: Every 30 minutes
- **Logic**:
  - Maximum 3 attempts per delivery method
  - 1-hour wait between retry attempts
  - Process 20 receipts per batch
- **Features**: Exponential backoff, delivery tracking

## Error Handling

### Common Error Scenarios
1. **Payment Not Found**: Payment ID doesn't exist
2. **Payment Not Successful**: Only successful payments get receipts
3. **Receipt Already Exists**: Use forceRegenerate to override
4. **PDF Generation Failed**: iText7 errors, template issues
5. **Blob Upload Failed**: Storage connectivity, permissions
6. **Email/SMS Failed**: Provider issues, invalid addresses

### Error Responses
```json
{
  "success": false,
  "message": "Detailed error message",
  "errorCode": "PAYMENT_NOT_FOUND",
  "validationErrors": [
    "Payment must be in Success status to generate receipt"
  ]
}
```

### Retry Logic
- Automatic retries for transient failures
- Maximum 3 attempts per operation
- Exponential backoff for delivery retries
- Failed receipt cleanup after 7 days

## Security

### Authentication & Authorization
- JWT Bearer token authentication required
- Role-based access control
- Society scope validation
- Admin-only operations protected

### Data Security
- Secure blob storage with signed URLs
- URL expiration (1-24 hours)
- No sensitive data in receipt URLs
- Audit trails for all operations

### Privacy
- Personal data encryption at rest
- Secure transmission (HTTPS only)
- GDPR compliance considerations
- Data retention policies

## Configuration

### Required Settings

#### appsettings.json
```json
{
  "BlobStorage": {
    "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...;EndpointSuffix=core.windows.net",
    "ContainerName": "receipts"
  },
  "EmailSettings": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "SmtpUsername": "your-email@gmail.com",
    "SmtpPassword": "your-app-password",
    "FromEmail": "noreply@yourapp.com",
    "FromName": "Society Management"
  },
  "SmsSettings": {
    "Provider": "Twilio",
    "AccountSid": "your-twilio-sid",
    "AuthToken": "your-twilio-token",
    "FromNumber": "+1234567890"
  }
}
```

### Service Registration
```csharp
// Program.cs
builder.Services.AddScoped<IReceiptGenerationService, ReceiptGenerationService>();
builder.Services.AddHostedService<AutoReceiptGenerationService>();
builder.Services.AddHostedService<ReceiptCleanupService>();
builder.Services.AddHostedService<ReceiptDeliveryRetryService>();
```

### Dependencies
- **iText7**: PDF generation library
- **Azure.Storage.Blobs**: Blob storage client
- **Entity Framework Core**: Database operations
- **Background Services**: Automated processing

## Testing

### Unit Tests
```csharp
[Test]
public async Task GenerateReceiptAsync_ValidPayment_ShouldCreateReceipt()
{
    // Arrange
    var paymentId = Guid.NewGuid();
    var generateDto = new GenerateReceiptDto { PaymentId = paymentId };
    
    // Act
    var result = await _receiptService.GenerateReceiptAsync(generateDto);
    
    // Assert
    Assert.That(result.Success, Is.True);
    Assert.That(result.Receipt, Is.Not.Null);
    Assert.That(result.Receipt.ReceiptNumber, Does.StartWith("RCP-"));
}
```

### Integration Tests
```csharp
[Test]
public async Task GenerateReceipt_EndToEnd_ShouldCreatePdfAndSendEmail()
{
    // Test complete workflow from API call to email delivery
}
```

### Performance Tests
- Bulk generation with 100+ receipts
- Concurrent request handling
- Memory usage during PDF generation
- Blob storage upload/download speeds

## Troubleshooting

### Common Issues

#### Receipt Generation Fails
1. Check payment status (must be "Success" or "Completed")
2. Verify blob storage configuration
3. Check iText7 dependencies
4. Review template configuration

#### Email/SMS Not Delivered
1. Verify service provider credentials
2. Check recipient email/mobile validity
3. Review delivery attempt logs
4. Confirm network connectivity

#### PDF Generation Errors
1. Check iText7 library installation
2. Verify template configuration
3. Review image/logo URLs
4. Check memory limits for large PDFs

#### Performance Issues
1. Monitor bulk generation batch sizes
2. Check concurrent processing limits
3. Review blob storage performance
4. Optimize PDF generation templates

### Logging
- All operations logged with structured logging
- Error tracking with stack traces
- Performance metrics collection
- Audit trails for compliance

### Monitoring
- Receipt generation success rates
- Email/SMS delivery rates
- PDF generation times
- Blob storage utilization
- Background service health

## Best Practices

### Receipt Generation
- Always validate payment status before generation
- Use descriptive receipt numbers and metadata
- Include comprehensive payment breakdown
- Provide clear error messages

### Template Design
- Keep templates simple and professional
- Use high-resolution logos (PNG/JPG)
- Test templates with different data scenarios
- Maintain consistent branding

### Performance Optimization
- Process receipts in small batches
- Use async/await for I/O operations
- Implement proper retry logic
- Monitor memory usage during PDF generation

### Security
- Validate all input parameters
- Use signed URLs for downloads
- Implement proper access controls
- Audit all receipt operations

This comprehensive documentation provides everything needed to implement, configure, and maintain the Receipt Generation system effectively.