# Bill History API Documentation

## Overview
The Bill History API provides comprehensive functionality for residents and administrators to access bill history, download PDFs, view payment details, and track billing analytics for units in the Society Management system.

## Features
- **📋 Complete Bill History**: Access to all historical bills with detailed information
- **📄 PDF Downloads**: Direct download links with automatic generation capabilities
- **💰 Payment Tracking**: Complete payment history and remaining balances
- **📊 Analytics & Statistics**: Monthly trends, summaries, and overdue tracking
- **🔒 Secure Access Control**: Residents can only access their own unit's bills
- **⚡ Performance Optimized**: Paginated results with intelligent caching
- **📱 Mobile-Friendly**: Responsive design with efficient data structures

## Base URL Structure
- **Resident Access**: `/api/units/{unitId}/bills`
- **Admin Access**: `/api/admin/bills`

## Authentication & Authorization
- All endpoints require authentication
- Residents can only access their own unit's bill history
- Society Admins can access all bills within their society
- Super Admins have unrestricted access

## API Endpoints

### 1. Get Unit Bill History
**GET** `/api/units/{unitId:guid}/bills`

Get paginated bill history for a specific unit with filtering and sorting options.

**Parameters:**
- `unitId` (path): Unit identifier (GUID)
- `fromDate` (query, optional): Start date filter (DateTime)
- `toDate` (query, optional): End date filter (DateTime)
- `status` (query, optional): Bill status filter ("Pending", "Paid", "Overdue", "Cancelled")
- `billType` (query, optional): Bill type filter ("Maintenance", "Penalty", "Other")
- `page` (query, optional): Page number (int, default: 1)
- `pageSize` (query, optional): Items per page (int, default: 20, max: 50)
- `sortBy` (query, optional): Sort field ("DueDate", "GeneratedAt", "Amount", "Status", "BillNumber", default: "DueDate")
- `sortOrder` (query, optional): Sort direction ("asc", "desc", default: "desc")

**Authorization:** `[SocietyUser]` - Unit access verification required

**Response:**
```json
{
  "bills": [
    {
      "billId": "guid",
      "billNumber": "MB-2024-001",
      "amount": 5000.00,
      "lateFeeAmount": 250.00,
      "totalAmount": 5250.00,
      "dueDate": "2024-02-15T00:00:00Z",
      "lateFeeApplicableDate": "2024-02-22T00:00:00Z",
      "status": "Pending",
      "billType": "Maintenance",
      "description": "Monthly maintenance charges",
      "generatedAt": "2024-02-01T10:00:00Z",
      "paidAt": null,
      "daysOverdue": 5,
      "isOverdue": true,
      "hasPdf": true,
      "pdfDownloadUrl": "https://storage.blob.core.windows.net/bills/MB-2024-001.pdf?sv=...",
      "pdfFileName": "MB-2024-001.pdf",
      "pdfGeneratedAt": "2024-02-01T10:05:00Z",
      "payments": [
        {
          "paymentId": "guid",
          "amount": 2000.00,
          "paymentDate": "2024-02-10T14:30:00Z",
          "paymentMethod": "UPI",
          "transactionReference": "TXN123456789",
          "status": "Completed"
        }
      ],
      "totalPaid": 2000.00,
      "remainingAmount": 3250.00,
      "hasLateFee": true,
      "lateFeeReason": "Late fee applied - 5 days overdue"
    }
  ],
  "totalCount": 48,
  "page": 1,
  "pageSize": 20,
  "totalPages": 3,
  "hasNextPage": true,
  "hasPreviousPage": false,
  "summary": {
    "totalBills": 48,
    "paidBills": 42,
    "pendingBills": 4,
    "overdueBills": 2,
    "totalAmount": 240000.00,
    "totalPaid": 210000.00,
    "totalPending": 30000.00,
    "totalLateFees": 1250.00,
    "lastPaymentDate": "2024-01-25T10:30:00Z",
    "nextDueDate": "2024-02-15T00:00:00Z"
  }
}
```

### 2. Get Unit Bill Statistics
**GET** `/api/units/{unitId:guid}/bills/stats`

Get comprehensive billing statistics and analytics for a unit.

**Authorization:** `[SocietyUser]` - Unit access verification required

**Response:**
```json
{
  "unitId": "guid",
  "unitNumber": "A-101",
  "currentPeriodSummary": {
    "totalBills": 12,
    "paidBills": 10,
    "pendingBills": 2,
    "overdueBills": 0,
    "totalAmount": 60000.00,
    "totalPaid": 50000.00,
    "totalPending": 10000.00,
    "totalLateFees": 0.00,
    "lastPaymentDate": "2024-01-25T10:30:00Z",
    "nextDueDate": "2024-02-15T00:00:00Z"
  },
  "lastYearSummary": {
    "totalBills": 12,
    "paidBills": 12,
    "pendingBills": 0,
    "overdueBills": 0,
    "totalAmount": 60000.00,
    "totalPaid": 60000.00,
    "totalPending": 0.00,
    "totalLateFees": 500.00,
    "lastPaymentDate": "2023-12-28T15:20:00Z",
    "nextDueDate": null
  },
  "monthlyStats": [
    {
      "year": 2024,
      "month": 1,
      "monthName": "January 2024",
      "totalAmount": 5000.00,
      "totalPaid": 5000.00,
      "lateFees": 0.00,
      "billCount": 1,
      "allPaid": true
    }
  ]
}
```

### 3. Get Overdue Bills for Unit
**GET** `/api/units/{unitId:guid}/bills/overdue`

Get all overdue bills for a specific unit, ordered by due date.

**Authorization:** `[SocietyUser]` - Unit access verification required

**Response:**
```json
[
  {
    "billId": "guid",
    "billNumber": "MB-2024-002",
    "amount": 5000.00,
    "lateFeeAmount": 250.00,
    "totalAmount": 5250.00,
    "dueDate": "2024-01-15T00:00:00Z",
    "status": "Pending",
    "daysOverdue": 15,
    "isOverdue": true,
    "hasPdf": true,
    "pdfDownloadUrl": "https://storage.blob.core.windows.net/bills/MB-2024-002.pdf?sv=...",
    "remainingAmount": 5250.00,
    "hasLateFee": true,
    "lateFeeReason": "Late fee applied - 15 days overdue"
  }
]
```

### 4. Get Bill Summary
**GET** `/api/units/{unitId:guid}/bills/summary`

Get bill summary for a unit with optional date range filtering.

**Parameters:**
- `fromDate` (query, optional): Start date for summary (DateTime)
- `toDate` (query, optional): End date for summary (DateTime)

**Authorization:** `[SocietyUser]` - Unit access verification required

### 5. Get Bill Details
**GET** `/api/units/{unitId:guid}/bills/{billId:guid}`

Get detailed information for a specific bill.

**Authorization:** `[SocietyUser]` - Unit access verification required

**Response:** Single bill object (same structure as in bill history array)

### 6. Get Bill Download Link
**GET** `/api/units/{unitId:guid}/bills/{billId:guid}/download`

Get a secure download link for a bill PDF.

**Parameters:**
- `regeneratePdf` (query, optional): Force PDF regeneration (boolean, default: false)

**Authorization:** `[SocietyUser]` - Unit access verification required

**Response:**
```json
{
  "isSuccess": true,
  "downloadUrl": "https://storage.blob.core.windows.net/bills/MB-2024-001.pdf?sv=...",
  "fileName": "MB-2024-001.pdf",
  "fileSize": 245760,
  "expiryTime": "2024-02-01T11:00:00Z",
  "wasRegenerated": false
}
```

### 7. Download Bill PDF (Direct)
**GET** `/api/units/{unitId:guid}/bills/{billId:guid}/pdf`

Direct download/redirect to bill PDF file.

**Parameters:**
- `regeneratePdf` (query, optional): Force PDF regeneration (boolean, default: false)

**Authorization:** `[SocietyUser]` - Unit access verification required

**Response:** HTTP 302 Redirect to blob storage download URL

## Admin Endpoints

### 8. Get Bill Details (Admin)
**GET** `/api/admin/bills/{billId:guid}`

Administrative access to any bill details.

**Authorization:** `[AdminRoles]`

### 9. Get Bill Download Link (Admin)
**GET** `/api/admin/bills/{billId:guid}/download`

Administrative access to bill PDF download links.

**Authorization:** `[AdminRoles]`

### 10. Download Bill PDF (Admin)
**GET** `/api/admin/bills/{billId:guid}/pdf`

Administrative direct download access to bill PDFs.

**Authorization:** `[AdminRoles]`

## Access Control Logic

### Unit Access Verification
The system verifies unit access through multiple methods:

1. **Super Admin**: Unrestricted access to all bills
2. **Society Admin**: Access to all bills within their society
3. **Unit Owner**: Access to bills for units they own (PrimaryOwnerId)
4. **Unit Tenant**: Access to bills for units they rent (CurrentTenantId)
5. **Unit Member**: Access to bills for units where they're registered as active family members

### Security Implementation
```csharp
private async Task<bool> CanAccessUnit(Guid unitId)
{
    // Check user identity and society context
    var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var societyIdClaim = User.FindFirst("SocietyId")?.Value;

    // Super Admin bypass
    if (User.IsInRole("SuperAdmin")) return true;

    // Society Admin verification
    if (User.IsInRole("SocietyAdmin"))
    {
        var unit = await _unitService.GetUnitByIdAsync(unitId);
        return unit != null && unit.SocietyId == societyId;
    }

    // Resident access verification
    return await _unitService.HasUserAccessToUnitAsync(unitId, userId);
}
```

## PDF Management

### Automatic PDF Generation
- PDFs are generated automatically during bill creation
- Missing PDFs are generated on-demand during download requests
- Failed PDF generations are retried automatically

### PDF Storage
- Bills are stored in Azure Blob Storage
- Download URLs include SAS tokens with 1-hour expiry
- PDF files include bill details, payment history, and society branding

### PDF Regeneration
- Users can force PDF regeneration with `regeneratePdf=true`
- Useful when bill details have been updated
- New PDF replaces existing file with updated information

## Performance Considerations

### Pagination
- Default page size: 20 bills
- Maximum page size: 50 bills
- Efficient database queries with proper indexing

### Caching Strategy
- PDF download URLs are cached for 1 hour
- Bill summaries use efficient aggregation queries
- Minimal database calls through strategic includes

### Database Optimization
- Proper indexes on UnitId, DueDate, Status, and BillType
- Efficient joins using Entity Framework navigation properties
- Optimized queries for statistics and summary calculations

## Error Handling

### Common Error Scenarios
1. **Unit Not Found**: Returns 404 Not Found
2. **Access Denied**: Returns 403 Forbidden with specific message
3. **PDF Generation Failed**: Returns 400 Bad Request with error details
4. **Invalid Parameters**: Returns 400 Bad Request with validation errors

### Error Response Format
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Access Denied",
  "status": 403,
  "detail": "Access denied to this unit's bill history",
  "traceId": "0HMVB9A8N5S7J:00000001"
}
```

## Usage Examples

### Get Recent Bills
```javascript
GET /api/units/123e4567-e89b-12d3-a456-426614174000/bills?page=1&pageSize=10&sortBy=DueDate&sortOrder=desc
```

### Get Overdue Bills with PDFs
```javascript
GET /api/units/123e4567-e89b-12d3-a456-426614174000/bills/overdue
```

### Download Specific Bill
```javascript
GET /api/units/123e4567-e89b-12d3-a456-426614174000/bills/456e7890-e12b-34d5-a678-901234567890/pdf
```

### Get Year-to-Date Summary
```javascript
GET /api/units/123e4567-e89b-12d3-a456-426614174000/bills/summary?fromDate=2024-01-01&toDate=2024-12-31
```

## Integration Points

### Bill Generation System
- Seamlessly integrates with automatic bill generation
- New bills appear immediately in history
- PDF generation triggers during bill creation

### Payment Processing
- Payment records are automatically included
- Real-time balance calculations
- Payment method tracking and transaction references

### Late Fee System
- Late fees are displayed as separate line items
- Historical late fee calculations preserved
- Overdue tracking with day-by-day accuracy

### Notification System
- Overdue bill notifications include download links
- Payment reminders reference specific bills
- Administrative alerts for system issues

## Mobile App Considerations

### Optimized Data Transfer
- Minimal payload sizes with essential data only
- Optional fields excluded when not needed
- Efficient pagination for mobile scrolling

### Offline Support
- Downloaded PDFs can be cached locally
- Bill summaries support offline viewing
- Progressive data loading for poor connections

### User Experience
- Direct PDF downloads for mobile apps
- Responsive date filtering
- Touch-friendly pagination controls

This Bill History API provides a comprehensive, secure, and performant solution for residents to access their billing information with complete transparency and administrative control.