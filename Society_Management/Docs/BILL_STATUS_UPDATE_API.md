# Bill Status Update API Documentation

## Overview
The Bill Status Update API provides comprehensive functionality for automatically managing bill statuses based on payment information, due dates, and administrative actions. It ensures accurate state management while providing read-only access for residents and full administrative control for society management.

## Features
- **🔄 Automatic Status Updates**: Background service automatically updates bill statuses based on payments and due dates
- **💰 Payment-Driven Updates**: Status changes triggered by payment receipts
- **📊 Comprehensive Validation**: Validates bill status correctness and suggests corrections
- **📈 Status Analytics**: Detailed reporting and trend analysis
- **🔒 Role-Based Access**: Read-only access for residents, full control for administrators
- **📋 Audit Trail**: Complete history tracking of all status changes
- **⚡ Bulk Operations**: Efficient bulk status updates for administrative tasks
- **🎯 Smart Logic**: Intelligent status determination based on multiple factors

## Status Logic

### Status Definitions
- **Pending**: Bill is generated but not yet due or fully paid
- **Paid**: Bill is fully paid (payments >= total amount)
- **Overdue**: Bill is past due date (including grace period) and not fully paid
- **Cancelled**: Bill has been administratively cancelled

### Automatic Status Determination
```csharp
Status = DetermineCorrectStatus(bill, totalPaid)
{
    // If cancelled, maintain status
    if (bill.Status == "Cancelled") return "Cancelled";
    
    // If fully paid (within threshold)
    if (totalPaid >= bill.TotalAmount - 0.01m) return "Paid";
    
    // If overdue (past due date + grace period)
    if (DateTime.Now > bill.DueDate.AddDays(gracePeriod)) return "Overdue";
    
    // Default to pending
    return "Pending";
}
```

## API Endpoints

### 1. Update Bill Statuses
**POST** `/api/billstatus/update`

Update bill statuses based on payments and due dates with flexible filtering.

**Authorization:** `[AdminRoles]`

**Request Body:**
```json
{
  "billIds": ["guid1", "guid2"], // Optional: specific bills
  "societyId": "guid", // Optional: filter by society
  "fromDate": "2024-01-01T00:00:00Z", // Optional: date range
  "toDate": "2024-01-31T23:59:59Z",
  "forceUpdate": false, // Force update even if already processed
  "currentStatus": "Pending" // Optional: filter by current status
}
```

**Response:**
```json
{
  "isSuccess": true,
  "totalProcessed": 45,
  "billsUpdated": 12,
  "billsSkipped": 33,
  "results": [
    {
      "billId": "guid",
      "billNumber": "MB-2024-001",
      "unitNumber": "A-101",
      "previousStatus": "Pending",
      "newStatus": "Paid",
      "totalAmount": 5000.00,
      "totalPaid": 5000.00,
      "remainingAmount": 0.00,
      "dueDate": "2024-01-15T00:00:00Z",
      "daysOverdue": 0,
      "wasUpdated": true,
      "updateReason": "Status updated from Pending to Paid: Payment received",
      "updatedAt": "2024-01-20T10:30:00Z"
    }
  ],
  "summary": {
    "totalBills": 45,
    "paidBills": 32,
    "pendingBills": 8,
    "overdueBills": 4,
    "cancelledBills": 1,
    "totalAmount": 225000.00,
    "totalPaid": 160000.00,
    "totalPending": 40000.00,
    "totalOverdue": 20000.00,
    "lastStatusUpdate": "2024-01-20T10:30:00Z"
  }
}
```

### 2. Update Status for Payment
**POST** `/api/billstatus/update-for-payment/{billId}`

Update bill status immediately after a payment is received.

**Parameters:**
- `billId` (path): Bill identifier (GUID)
- `paymentAmount` (query): Payment amount received (decimal)

**Authorization:** `[AdminRoles]`

**Response:** Single bill status update result

### 3. Process Automatic Updates
**POST** `/api/billstatus/process-automatic`

Manually trigger automatic status updates for all bills (normally done by background service).

**Authorization:** `[SuperAdminOnly]`

**Response:** Bulk update results for all processed bills

### 4. Bulk Update Bill Status
**POST** `/api/billstatus/bulk-update`

Update multiple bills with specific status changes.

**Authorization:** `[AdminRoles]`

**Request Body:**
```json
{
  "statusChanges": [
    {
      "billId": "guid",
      "newStatus": "Cancelled",
      "reason": "Unit vacated",
      "forceUpdate": false
    }
  ],
  "reason": "Administrative action",
  "validateBeforeUpdate": true
}
```

### 5. Validate Bill Status
**GET** `/api/billstatus/validate/{billId}`

Check if a bill's current status is correct and get recommendations.

**Authorization:** `[SocietyUser]`

**Response:**
```json
{
  "billId": "guid",
  "isValid": false,
  "validationErrors": [
    "Bill marked as paid but payment amount is insufficient"
  ],
  "warnings": [
    "Current status 'Paid' should be 'Pending'"
  ],
  "recommendedStatus": "Pending",
  "currentStatus": "Paid",
  "totalAmount": 5000.00,
  "totalPaid": 3000.00,
  "dueDate": "2024-01-15T00:00:00Z",
  "isOverdue": true
}
```

### 6. Get Status Summary
**GET** `/api/billstatus/summary`

Get comprehensive bill status summary with filtering options.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)
- `fromDate` (query, optional): Start date for analysis (DateTime)
- `toDate` (query, optional): End date for analysis (DateTime)

**Authorization:** `[SocietyUser]` - Society scoped for non-SuperAdmins

**Response:** Status summary with counts and amounts per status

### 7. Get Status History
**GET** `/api/billstatus/history/{billId}`

Get complete status change history for a specific bill.

**Authorization:** `[SocietyUser]`

**Response:**
```json
[
  {
    "historyId": "guid",
    "billId": "guid",
    "billNumber": "MB-2024-001",
    "previousStatus": "Pending",
    "newStatus": "Paid",
    "updateMethod": "Automatic",
    "updateReason": "Payment received",
    "totalAmount": 5000.00,
    "totalPaid": 5000.00,
    "updatedAt": "2024-01-20T10:30:00Z",
    "updatedBy": "guid",
    "updatedByName": "John Admin"
  }
]
```

### 8. Generate Status Report
**GET** `/api/billstatus/report`

Generate comprehensive status analytics and trends report.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)

**Authorization:** `[AdminRoles]` - Society scoped for non-SuperAdmins

**Response:**
```json
{
  "societyId": "guid",
  "societyName": "Green Valley Society",
  "reportDate": "2024-01-20T10:30:00Z",
  "summary": {
    "totalBills": 120,
    "paidBills": 95,
    "pendingBills": 15,
    "overdueBills": 8,
    "cancelledBills": 2
  },
  "monthlyTrends": [
    {
      "year": 2024,
      "month": 1,
      "monthName": "January 2024",
      "totalBills": 120,
      "paidBills": 95,
      "pendingBills": 15,
      "overdueBills": 8,
      "paymentRate": 79.17,
      "averagePaymentTime": 12.5
    }
  ],
  "statusByUnitType": [
    {
      "unitType": "2BHK",
      "totalBills": 60,
      "paidBills": 50,
      "pendingBills": 8,
      "overdueBills": 2,
      "paymentRate": 83.33
    }
  ],
  "recentStatusChanges": []
}
```

### 9. Get Payment Summary
**GET** `/api/billstatus/payment-summary/{billId}`

Get detailed payment information for a bill including all payment transactions.

**Authorization:** `[SocietyUser]`

**Response:**
```json
{
  "billId": "guid",
  "billNumber": "MB-2024-001",
  "totalAmount": 5000.00,
  "payments": [
    {
      "paymentId": "guid",
      "amount": 3000.00,
      "paymentDate": "2024-01-10T14:30:00Z",
      "paymentMethod": "UPI",
      "status": "Completed",
      "transactionReference": "TXN123456"
    },
    {
      "paymentId": "guid",
      "amount": 2000.00,
      "paymentDate": "2024-01-15T10:20:00Z",
      "paymentMethod": "Bank Transfer",
      "status": "Completed",
      "transactionReference": "TXN789012"
    }
  ],
  "totalPaid": 5000.00,
  "remainingAmount": 0.00,
  "isFullyPaid": true,
  "lastPaymentDate": "2024-01-15T10:20:00Z"
}
```

### 10. Get Personal Summary
**GET** `/api/billstatus/my-summary`

Get bill status summary for current user's society.

**Parameters:**
- `fromDate` (query, optional): Start date (DateTime)
- `toDate` (query, optional): End date (DateTime)

**Authorization:** `[SocietyUser]`

### 11. Get Bills Needing Update
**GET** `/api/billstatus/needs-update`

Identify bills that have incorrect statuses and need updates.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)

**Authorization:** `[AdminRoles]`

**Response:** List of bills with current vs. recommended status

## Resident Endpoints

### Read-Only Access for Residents
**Base URL:** `/api/resident/bill-status`

All resident endpoints provide read-only access to status information:

- **GET** `/summary` - Status summary for resident's society
- **GET** `/payment-summary/{billId}` - Payment details (read-only)
- **GET** `/validate/{billId}` - Status validation (read-only)

**Authorization:** `[SocietyUser]`

## Background Service

### Automatic Processing
The Bill Status Update Background Service runs automatically:
- **Default Schedule:** Every 6 hours
- **Configurable:** Via `BillStatusUpdate:IntervalHours` in appsettings
- **Processing Logic**: 
  - Updates bills based on payments received
  - Marks bills overdue after grace period
  - Maintains audit trail of all changes

### Configuration Options
```json
{
  "BillStatusUpdate": {
    "IntervalHours": 6,
    "GracePeriodDays": 0,
    "PartialPaymentThreshold": 0.01,
    "RetryIntervalMinutes": 30
  }
}
```

## Business Rules

### Grace Period Handling
- Bills are not marked overdue until grace period expires
- Grace period is configurable per society (default: 0 days)
- Automatic status updates respect grace period settings

### Payment Threshold
- Bills are considered "Paid" when payments >= (total - threshold)
- Default threshold: ₹0.01 to handle minor rounding differences
- Prevents issues with partial payments and rounding

### Status Priority
1. **Cancelled**: Once cancelled, status is preserved
2. **Paid**: Full payment received (highest priority)
3. **Overdue**: Past due date + grace period
4. **Pending**: Default status for active bills

### Update Methods
- **Automatic**: Background service updates
- **Payment**: Triggered by payment receipt
- **Manual**: Administrative override
- **System**: Bulk operations and corrections

## Security & Authorization

### Role-Based Access Control
- **SuperAdmin**: Full access to all bills across societies
- **SocietyAdmin**: Full access within their society
- **Resident**: Read-only access to status information
- **Security**: Limited access for verification purposes

### Society Scoping
- All operations automatically scoped to user's society (except SuperAdmin)
- Cross-society access requires SuperAdmin privileges
- Status validation respects society boundaries

### Audit & Compliance
- Complete audit trail in `BillStatusHistory` table
- All status changes logged with user, timestamp, and reason
- Immutable historical records for compliance

## Integration Points

### Payment Processing
- Automatic status updates triggered on payment receipt
- Real-time status changes when payments are processed
- Support for partial payments and payment plans

### Bill Generation
- New bills start with "Pending" status
- Status automatically updated based on due dates
- Integration with late fee calculation system

### Notification System
- Status change notifications for overdue bills
- Payment confirmation with status updates
- Administrative alerts for status anomalies

## Error Handling

### Common Error Scenarios
1. **Bill Not Found**: Returns 404 Not Found
2. **Invalid Status**: Returns 400 Bad Request with validation details
3. **Access Denied**: Returns 403 Forbidden
4. **Payment Mismatch**: Returns 400 with payment validation errors

### Validation Rules
- Status must be one of: Pending, Paid, Overdue, Cancelled
- Payment amounts must be positive
- Due dates must be valid
- Administrative overrides require proper authorization

## Performance Considerations

### Optimization Strategies
- Batch processing for bulk status updates
- Indexed database queries on status and due date fields
- Efficient payment calculation algorithms
- Background service scheduling to avoid peak hours

### Monitoring & Metrics
- Status update success/failure rates
- Processing time metrics
- Payment accuracy validation
- Anomaly detection for status inconsistencies

## Usage Examples

### Update Overdue Bills
```http
POST /api/billstatus/update
{
  "currentStatus": "Pending",
  "forceUpdate": true
}
```

### Bulk Cancel Bills for Vacant Units
```http
POST /api/billstatus/bulk-update
{
  "statusChanges": [
    {
      "billId": "guid1",
      "newStatus": "Cancelled",
      "reason": "Unit vacated"
    }
  ],
  "validateBeforeUpdate": false
}
```

### Check Status After Payment
```http
GET /api/billstatus/validate/guid
```

### Get Society Payment Performance
```http
GET /api/billstatus/report?societyId=guid
```

This Bill Status Update API provides a comprehensive, secure, and intelligent system for maintaining accurate bill status information while ensuring proper access control and complete audit trails for compliance and transparency.