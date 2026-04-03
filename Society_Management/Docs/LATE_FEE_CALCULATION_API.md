# Late Fee Calculation API Documentation

## Overview
The Late Fee Calculation API provides comprehensive functionality for automated and manual late fee processing, penalty compliance, and audit trail management in the Society Management system.

## Features
- **Automated Daily Processing**: Background service runs daily to calculate and apply late fees
- **Manual Calculations**: On-demand late fee calculations for specific bills or societies  
- **Multiple Fee Types**: Support for fixed amounts, percentages, daily calculations
- **Grace Periods**: Configurable grace periods before late fees apply
- **Maximum Limits**: Optional maximum late fee caps
- **Audit Trail**: Complete history tracking of all late fee calculations
- **Manual Adjustments**: Administrative override capabilities
- **Statistics & Reporting**: Comprehensive analytics and overdue bill tracking

## API Endpoints

### 1. Calculate Late Fee for Specific Bill
**POST** `/api/latefee/calculate/bill/{billId}`

Calculate and optionally apply late fee for a specific bill.

**Parameters:**
- `billId` (path): Bill identifier (GUID)
- `forceRecalculation` (query, optional): Force recalculation even if already processed today (boolean, default: false)

**Response:**
```json
{
  "isSuccess": true,
  "result": {
    "billId": "guid",
    "billNumber": "MB-2024-001",
    "unitNumber": "A-101",
    "originalAmount": 5000.00,
    "previousLateFee": 0.00,
    "calculatedLateFee": 250.00,
    "newTotalAmount": 5250.00,
    "daysOverdue": 10,
    "dueDate": "2024-01-15T00:00:00Z",
    "calculationDate": "2024-01-25T10:30:00Z",
    "lateFeeType": "Fixed",
    "lateFeeRate": 250.00,
    "maxLateFee": 1000.00,
    "calculationNotes": "Late fee calculated and applied for 3 overdue days",
    "wasUpdated": true
  },
  "totalProcessed": 1,
  "billsUpdated": 1,
  "billsSkipped": 0,
  "totalLateFees": 250.00
}
```

### 2. Calculate Late Fees for Society
**POST** `/api/latefee/calculate/society/{societyId}`

Calculate late fees for all overdue bills in a specific society.

**Parameters:**
- `societyId` (path): Society identifier (GUID)
- `calculationDate` (query, optional): Specific calculation date (DateTime, default: current date)

**Authorization:** Requires society access

### 3. Process Daily Calculation
**POST** `/api/latefee/calculate/daily`

Process daily late fee calculation for all societies with enabled late fee settings.

**Authorization:** Requires `LateFee.ProcessDaily` permission

### 4. Generic Late Fee Calculation
**POST** `/api/latefee/calculate`

Calculate late fees based on flexible request parameters.

**Request Body:**
```json
{
  "billId": "guid",                    // Optional: specific bill
  "societyId": "guid",                 // Optional: specific society
  "calculationDate": "2024-01-25T00:00:00Z", // Optional: calculation date
  "forceRecalculation": false          // Optional: force recalculation
}
```

### 5. Apply Manual Late Fee Adjustment
**POST** `/api/latefee/adjust`

Apply manual late fee adjustment to a bill (administrative override).

**Request Body:**
```json
{
  "billId": "guid",
  "lateFeeAmount": 500.00,
  "reason": "Administrative adjustment - exceptional circumstances",
  "replaceExistingLateFee": true
}
```

**Authorization:** Requires `LateFee.ManualAdjust` permission

### 6. Get Late Fee Statistics
**GET** `/api/latefee/statistics`

Get comprehensive late fee statistics and analytics.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)
- `fromDate` (query, optional): Start date for analytics (DateTime)
- `toDate` (query, optional): End date for analytics (DateTime)

**Response:**
```json
{
  "totalOverdueBills": 45,
  "billsWithLateFees": 32,
  "totalLateFeeAmount": 15600.00,
  "averageLateFeeAmount": 487.50,
  "billsProcessedToday": 8,
  "lateFeeCollectedToday": 2100.00,
  "lateFeesByDaysOverdue": {
    "1-7 days": 12,
    "8-30 days": 18,
    "31-60 days": 8,
    "61-90 days": 3,
    "90+ days": 4
  },
  "lateFeeAmountsByType": {
    "Fixed": 8500.00,
    "Percentage": 7100.00
  },
  "topOverdueBills": [
    {
      "billId": "guid",
      "billNumber": "MB-2024-003",
      "unitNumber": "B-205",
      "ownerName": "John Doe",
      "originalAmount": 6000.00,
      "lateFeeAmount": 800.00,
      "totalAmount": 6800.00,
      "daysOverdue": 45,
      "dueDate": "2023-12-10T00:00:00Z",
      "lastLateFeeCalculation": "2024-01-25T02:00:00Z"
    }
  ],
  "lastProcessedAt": "2024-01-25T02:00:00Z"
}
```

### 7. Get Personal Society Statistics
**GET** `/api/latefee/statistics/my-society`

Get late fee statistics for the current user's society.

**Parameters:**
- `fromDate` (query, optional): Start date (DateTime)
- `toDate` (query, optional): End date (DateTime)

### 8. Get Late Fee History
**GET** `/api/latefee/history/{billId}`

Get complete late fee calculation history for a specific bill.

**Response:**
```json
[
  {
    "historyId": "guid",
    "billId": "guid",
    "previousLateFee": 0.00,
    "calculatedLateFee": 250.00,
    "lateFeeApplied": 250.00,
    "daysOverdue": 10,
    "calculationDate": "2024-01-25T02:00:00Z",
    "calculationMethod": "Automatic Calculation",
    "notes": "Late fee calculated for 3 overdue days",
    "isManualAdjustment": false,
    "processedBy": null
  },
  {
    "historyId": "guid",
    "billId": "guid",
    "previousLateFee": 250.00,
    "calculatedLateFee": 500.00,
    "lateFeeApplied": 400.00,
    "daysOverdue": 15,
    "calculationDate": "2024-01-20T14:30:00Z",
    "calculationMethod": "Manual Adjustment",
    "notes": "Reduced due to resident's financial hardship request",
    "isManualAdjustment": true,
    "processedBy": "Admin User"
  }
]
```

### 9. Get Processing Schedules
**GET** `/api/latefee/schedules`

Get late fee processing schedules for maintenance settings.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)

**Response:**
```json
[
  {
    "settingId": "guid",
    "settingName": "Monthly Maintenance",
    "societyId": "guid",
    "societyName": "Green Valley Society",
    "enableLateFee": true,
    "lateFeeType": "Fixed",
    "lateFeeAmount": 200.00,
    "lateFeePercentage": null,
    "maxLateFee": 1000.00,
    "gracePeriodDays": 7,
    "overdueBillsCount": 12,
    "estimatedLateFees": 2400.00
  }
]
```

### 10. Get Personal Society Schedules
**GET** `/api/latefee/schedules/my-society`

Get late fee processing schedules for current user's society.

### 11. Simulate Late Fee Calculation
**POST** `/api/latefee/simulate`

Perform a dry run of late fee calculation without applying changes.

**Request Body:** Same as generic calculation request

**Response:** Calculation results marked as simulation (not applied)

### 12. Get Overdue Bills Summary
**GET** `/api/latefee/overdue-bills`

Get paginated list of overdue bills with filtering options.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)
- `minDaysOverdue` (query, optional): Minimum days overdue filter (int)
- `maxDaysOverdue` (query, optional): Maximum days overdue filter (int)
- `page` (query, optional): Page number (int, default: 1)
- `pageSize` (query, optional): Items per page (int, default: 50, max: 100)

### 13. Export Late Fee Report
**GET** `/api/latefee/report/export`

Export comprehensive late fee report in various formats.

**Parameters:**
- `societyId` (query, optional): Filter by society (GUID)
- `fromDate` (query, optional): Start date (DateTime)
- `toDate` (query, optional): End date (DateTime)
- `format` (query, optional): Export format ("csv", "excel", "pdf", default: "csv")

## Late Fee Calculation Types

### 1. Fixed Amount
- **Type:** "Fixed"
- **Logic:** Fixed amount per overdue bill
- **Configuration:** `LateFeeAmount` field
- **Example:** ₹200 per overdue bill

### 2. Percentage of Bill Amount
- **Type:** "Percentage"
- **Logic:** Percentage of original bill amount
- **Configuration:** `LateFeePercentage` field
- **Example:** 5% of bill amount

### 3. Daily Fixed Amount
- **Type:** "Daily_Fixed"
- **Logic:** Fixed amount per day overdue
- **Configuration:** `LateFeeAmount` field
- **Example:** ₹10 per day overdue

### 4. Daily Percentage
- **Type:** "Daily_Percentage"
- **Logic:** Percentage per day overdue
- **Configuration:** `LateFeePercentage` field
- **Example:** 0.1% per day overdue

## Background Service Configuration

### Automatic Processing
The Late Fee Calculation Background Service runs automatically:
- **Default Schedule:** Daily at 2:00 AM
- **Configurable:** Via `LateFeeCalculation:IntervalHours` in appsettings
- **Retry Logic:** 30-minute retry intervals on errors
- **Processing:** All societies with `EnableLateFee = true`

### Configuration Options
```json
{
  "LateFeeCalculation": {
    "IntervalHours": 24,
    "StartTime": "02:00:00",
    "RetryIntervalMinutes": 30,
    "MaxRetryAttempts": 3
  }
}
```

## Business Rules

### Grace Period Handling
- Late fees only apply after the grace period expires
- Grace period is configured per maintenance setting
- Default grace period: 7 days

### Maximum Late Fee Limits
- Optional maximum late fee caps per maintenance setting
- Prevents excessive penalty accumulation
- Applied after calculation regardless of method

### Calculation Frequency
- Prevents duplicate processing on the same day
- Can be overridden with `forceRecalculation` parameter
- Tracks last modification date on bills

### Society Scoping
- All operations respect society boundaries
- Users can only access data for their assigned society
- Cross-society operations require special permissions

## Security & Authorization

### Required Permissions
- `LateFee.Calculate` - Calculate late fees
- `LateFee.ProcessDaily` - Run daily processing
- `LateFee.ManualAdjust` - Apply manual adjustments
- `LateFee.ViewStats` - View statistics
- `LateFee.ViewHistory` - View calculation history
- `LateFee.ViewSchedules` - View processing schedules
- `LateFee.Simulate` - Run simulations
- `LateFee.ViewOverdue` - View overdue bills
- `LateFee.Export` - Export reports

### Society Access Control
- Automatic society scoping for all operations
- `[RequireSocietyAccess]` attribute enforcement
- Personal society endpoints for resident access

## Error Handling

### Common Error Scenarios
1. **Bill Not Found**: Returns 400 Bad Request
2. **Society Access Denied**: Returns 403 Forbidden
3. **Invalid Parameters**: Returns 400 Bad Request with validation details
4. **Calculation Errors**: Returns 500 Internal Server Error with safe error message
5. **Permission Denied**: Returns 401 Unauthorized or 403 Forbidden

### Error Response Format
```json
{
  "isSuccess": false,
  "errorMessage": "Bill not found",
  "validationErrors": [],
  "timestamp": "2024-01-25T10:30:00Z"
}
```

## Integration Points

### Bill Notification Service
- Automatic notifications for bills with new late fees
- Overdue notice integration
- Escalation notifications for long overdue bills

### Bill Generation Service
- Coordinates with auto bill generation
- Late fee calculations after bill creation
- PDF regeneration with updated amounts

### Payment Processing
- Late fee amounts included in total bill calculations
- Separate line items for transparency
- Payment allocation tracking

## Audit & Compliance

### Complete Audit Trail
- Every calculation recorded in `LateFeeHistory`
- Manual adjustments tracked with user information
- Calculation method and notes preserved
- Immutable historical records

### Compliance Features
- Transparent penalty calculation
- Grace period compliance
- Maximum fee limit enforcement
- Detailed reporting for regulatory requirements

## Performance Considerations

### Optimization Strategies
- Batch processing for society-wide calculations
- Indexed database queries on due dates and status
- Efficient background service scheduling
- Paginated results for large data sets

### Monitoring & Logging
- Comprehensive logging for all operations
- Performance metrics tracking
- Error rate monitoring
- Daily processing success/failure reporting

This API provides a complete, compliant, and auditable late fee calculation system that supports both automated daily processing and manual administrative control, ensuring penalty compliance while maintaining transparency and accountability.