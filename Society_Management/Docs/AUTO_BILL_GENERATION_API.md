# Auto Bill Generation Job API Documentation

## Overview
The Auto Bill Generation Job system provides automated billing capabilities for societies, generating maintenance bills based on configured maintenance settings, schedules, and business rules. The system includes automatic scheduling, event processing, and notification management.

## Base URL
```
/api/bill-generation
```

## Authentication
All endpoints require JWT authentication and appropriate role-based authorization.

## System Components

### 1. **AutoBillGenerationService** (Background Service)
- **Purpose**: Automated bill generation based on maintenance settings schedules
- **Schedule**: Runs hourly, performs bill generation at configured time (default: 9 AM UTC)
- **Features**: 
  - Automatic bill generation for all active societies
  - Event processing and notification handling
  - Error handling and retry logic

### 2. **BillGenerationService** (Core Service)  
- **Purpose**: Core bill generation logic and calculation
- **Features**:
  - Smart date calculation for different frequencies (Monthly/Quarterly/Yearly)
  - Unit eligibility determination based on occupancy rules
  - Bill amount calculation with late fee handling
  - Duplicate bill prevention

### 3. **BillNotificationService** (Notification Service)
- **Purpose**: Handle bill-related notifications and communications
- **Features**:
  - Bill generation notifications
  - Due date reminders
  - Overdue payment notices
  - Admin alerts for failures

## API Endpoints

| Method | Endpoint | Description | Roles |
|--------|----------|-------------|--------|
| POST | `/maintenance-settings/{id}/generate` | Generate bills for maintenance setting | Admin, Manager |
| POST | `/societies/{id}/generate` | Generate bills for entire society | Admin, Manager |
| POST | `/manual` | Manual bill generation with parameters | Admin, Manager |
| POST | `/scheduled` | Run scheduled generation (testing) | SuperAdmin |
| GET | `/statistics` | Get bill generation statistics | All Society Users |
| GET | `/schedule` | Get upcoming generation schedule | All Society Users |
| GET | `/maintenance-settings/{id}/should-generate` | Check generation requirement | All Society Users |
| GET | `/maintenance-settings/{id}/eligible-units` | Get eligible units for billing | All Society Users |
| POST | `/notifications/due-reminders` | Send due reminders manually | Admin, Manager |
| POST | `/notifications/overdue` | Send overdue notices manually | Admin, Manager |
| POST | `/events/process` | Process pending events manually | Admin, Manager |

---

## 1. Generate Bills for Maintenance Setting

Generates bills for all eligible units under a specific maintenance setting.

### Request
```http
POST /api/bill-generation/maintenance-settings/{maintenanceSettingId}/generate
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Successfully generated 45 bills",
    "generatedCount": 45,
    "skippedCount": 3,
    "failedCount": 0,
    "totalAmount": 112500.00,
    "bills": [
        {
            "billId": "123e4567-e89b-12d3-a456-426614174000",
            "societyId": "789e0123-e89b-12d3-a456-426614174000",
            "unitId": "456e7890-e89b-12d3-a456-426614174000",
            "maintenanceSettingId": "321e6543-e89b-12d3-a456-426614174000",
            "amount": 2500.00,
            "lateFeeAmount": null,
            "totalAmount": 2500.00,
            "dueDate": "2024-02-05T00:00:00Z",
            "lateFeeApplicableDate": "2024-02-12T00:00:00Z",
            "status": "Pending",
            "billType": "Maintenance",
            "description": "Monthly Maintenance - Monthly bill for A-101",
            "billNumber": "BILL20240145",
            "generatedAt": "2024-01-15T09:00:00Z",
            "createdAt": "2024-01-15T09:00:00Z",
            "maintenanceSettingName": "Monthly Maintenance",
            "unitNumber": "A-101",
            "ownerName": "John Doe",
            "isOverdue": false,
            "isLateFeeApplicable": false,
            "daysOverdue": 0,
            "statusDisplay": "Pending"
        }
    ],
    "generatedAt": "2024-01-15T09:00:00Z"
}
```

---

## 2. Manual Bill Generation

Creates bills manually with specific parameters and unit selection.

### Request
```http
POST /api/bill-generation/manual
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "maintenanceSettingId": "321e6543-e89b-12d3-a456-426614174000",
    "unitIds": [
        "456e7890-e89b-12d3-a456-426614174000",
        "567e8901-e89b-12d3-a456-426614174000",
        "678e9012-e89b-12d3-a456-426614174000"
    ],
    "dueDate": "2024-02-15T00:00:00Z",
    "reason": "Emergency maintenance charges",
    "skipExistingChecks": false
}
```

### Response
```json
{
    "success": true,
    "message": "Successfully generated 3 bills",
    "generatedCount": 3,
    "skippedCount": 0,
    "failedCount": 0,
    "totalAmount": 7500.00,
    "bills": [
        {
            "billId": "789e0123-e89b-12d3-a456-426614174000",
            "unitId": "456e7890-e89b-12d3-a456-426614174000",
            "amount": 2500.00,
            "totalAmount": 2500.00,
            "dueDate": "2024-02-15T00:00:00Z",
            "status": "Pending",
            "billNumber": "BILL20240146",
            "unitNumber": "A-101",
            "ownerName": "John Doe"
        }
    ]
}
```

---

## 3. Get Bill Generation Statistics

Retrieves comprehensive statistics about bill generation activities.

### Request
```http
GET /api/bill-generation/statistics?societyId={societyId}
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Bill generation statistics retrieved successfully",
    "statistics": {
        "totalBills": 1250,
        "billsThisMonth": 180,
        "pendingBills": 45,
        "overdueBills": 12,
        "totalAmount": 3125000.00,
        "pendingAmount": 112500.00,
        "overdueAmount": 30000.00,
        "autoGenerationSettings": 8,
        "recentBills": [
            {
                "billId": "123e4567-e89b-12d3-a456-426614174000",
                "billNumber": "BILL20240145",
                "unitNumber": "A-101",
                "amount": 2500.00,
                "status": "Pending",
                "dueDate": "2024-02-05T00:00:00Z",
                "generatedAt": "2024-01-15T09:00:00Z"
            }
        ],
        "lastUpdated": "2024-01-15T10:30:00Z"
    }
}
```

---

## 4. Get Upcoming Bill Generation Schedule

Shows scheduled bill generation activities for the next 30 days.

### Request
```http
GET /api/bill-generation/schedule?societyId={societyId}&days=30
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Retrieved bill generation schedule for next 30 days",
    "schedule": [
        {
            "maintenanceSettingId": "321e6543-e89b-12d3-a456-426614174000",
            "settingName": "Monthly Maintenance",
            "societyId": "789e0123-e89b-12d3-a456-426614174000",
            "societyName": "Green Valley Society",
            "scheduledDate": "2024-02-01T00:00:00Z",
            "chargeFrequency": "Monthly",
            "estimatedBillCount": 45,
            "estimatedAmount": 112500.00,
            "daysUntilGeneration": 17,
            "timeUntilGeneration": "In 17 days"
        },
        {
            "maintenanceSettingId": "432e7654-e89b-12d3-a456-426614174000",
            "settingName": "Quarterly Maintenance",
            "societyId": "789e0123-e89b-12d3-a456-426614174000",
            "societyName": "Green Valley Society",
            "scheduledDate": "2024-04-01T00:00:00Z",
            "chargeFrequency": "Quarterly",
            "estimatedBillCount": 50,
            "estimatedAmount": 375000.00,
            "daysUntilGeneration": 77,
            "timeUntilGeneration": "In 77 days"
        }
    ],
    "totalScheduled": 2
}
```

---

## 5. Send Notification Reminders

Manually trigger due date reminder notifications.

### Request
```http
POST /api/bill-generation/notifications/due-reminders?societyId={societyId}
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Due reminder notifications sent successfully"
}
```

---

## 6. Check Generation Requirement

Checks if bills should be generated for a maintenance setting on a specific date.

### Request
```http
GET /api/bill-generation/maintenance-settings/{settingId}/should-generate?checkDate=2024-02-01
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "maintenanceSettingId": "321e6543-e89b-12d3-a456-426614174000",
    "checkDate": "2024-02-01T00:00:00Z",
    "shouldGenerate": true,
    "message": "Bills should be generated"
}
```

---

## Background Services Configuration

### AutoBillGenerationService Configuration
```json
{
    "BillGeneration": {
        "CheckIntervalMinutes": 60,
        "ScheduledHour": 9,
        "EnableNotifications": true,
        "RetryAttempts": 3,
        "RetryDelayMinutes": 15
    }
}
```

### Service Schedule
- **Bill Generation**: Daily at 9 AM UTC
- **Due Reminders**: Daily at 10 AM UTC  
- **Overdue Notices**: Daily at 2 PM UTC
- **Event Processing**: Hourly
- **Cleanup**: Daily at 2 AM UTC

---

## Business Logic

### Bill Generation Rules

#### **1. Scheduling Logic**
```csharp
// Monthly: Generate on BillGenerationDay each month
if (currentDate.Day == setting.BillGenerationDay)

// Quarterly: Generate on BillGenerationDay in quarter start months (Jan, Apr, Jul, Oct)
if (currentDate.Day == setting.BillGenerationDay && (currentDate.Month - 1) % 3 == 0)

// Yearly: Generate on BillGenerationDay in January
if (currentDate.Day == setting.BillGenerationDay && currentDate.Month == 1)
```

#### **2. Unit Eligibility**
```csharp
// Based on ApplicableToUnits setting:
"All"      => All active units in society
"Occupied" => Units with OccupancyStatus == "Occupied"  
"Owner"    => Units with PrimaryOwnerId != null
```

#### **3. Duplicate Prevention**
- Checks for existing bills in the same billing period
- Prevents multiple bill generation for same period
- Configurable override for manual generation

#### **4. Amount Calculation**
```csharp
// Fixed Amount
calculatedAmount = setting.BaseAmount

// Per Square Feet
calculatedAmount = setting.RatePerSqFt * unit.CarpetArea

// Per Unit (same as Fixed)
calculatedAmount = setting.BaseAmount
```

### Due Date Calculation

#### **Monthly Bills**
```csharp
var dueDate = new DateTime(nextMonth.Year, nextMonth.Month, setting.DueDay);
```

#### **Quarterly Bills** 
```csharp
var quarterStartMonth = nextQuarter * 3 + 1;
var dueDate = new DateTime(year, quarterStartMonth, setting.DueDay);
```

#### **Yearly Bills**
```csharp
var dueDate = new DateTime(nextYear, 1, setting.DueDay);
```

---

## Event System

### Bill Generation Events

#### **Event Types**
- `BillsGenerated`: Successful bill generation completed
- `BillGenerationFailed`: Bill generation process failed
- `NotificationSent`: Notification successfully sent
- `NotificationFailed`: Notification sending failed

#### **Event Processing**
```json
{
    "eventId": "123e4567-e89b-12d3-a456-426614174000",
    "eventType": "BillsGenerated", 
    "societyId": "789e0123-e89b-12d3-a456-426614174000",
    "maintenanceSettingId": "321e6543-e89b-12d3-a456-426614174000",
    "generatedCount": 45,
    "totalAmount": 112500.00,
    "generationDate": "2024-01-15T09:00:00Z",
    "billIds": ["bill-id-1", "bill-id-2", "..."],
    "metadata": {
        "triggeredBy": "AutoScheduled",
        "processingTime": "00:00:15.234"
    }
}
```

---

## Notification System

### Notification Types

#### **1. Bill Generated Notification**
```
Subject: New Maintenance Bill Generated - BILL20240145

Dear John Doe,

A new maintenance bill has been generated for your unit A-101.

Bill Details:
- Bill Number: BILL20240145
- Amount: ₹2,500.00
- Due Date: 05 Feb 2024
- Description: Monthly Maintenance - Monthly bill for A-101

Please make the payment before the due date to avoid late fees.

Thank you,
Green Valley Society
```

#### **2. Due Reminder Notification**
```
Subject: Payment Reminder - Bill Due in 3 Days

Dear John Doe,

This is a friendly reminder that your maintenance bill is due in 3 days.

Bill Details:
- Bill Number: BILL20240145
- Amount: ₹2,500.00
- Due Date: 05 Feb 2024

Please make the payment before the due date to avoid late fees.

Thank you,
Green Valley Society
```

#### **3. Overdue Notification**
```
Subject: Overdue Payment Notice - 5 Days Overdue

Dear John Doe,

Your maintenance bill payment is overdue by 5 day(s).

Bill Details:
- Bill Number: BILL20240145
- Amount: ₹2,500.00
- Due Date: 05 Feb 2024

Please make the payment immediately to avoid further penalties.

Thank you,
Green Valley Society
```

### SMS Notifications
```
Payment due in 3 days. Amount: ₹2,500. Pay now to avoid late fees.

Payment overdue! Bill: BILL20240145. Pay immediately to avoid penalties.
```

---

## Error Handling

### Common Error Scenarios

#### **1. Invalid Maintenance Setting**
```json
{
    "success": false,
    "message": "Maintenance setting not found or auto bill generation is disabled"
}
```

#### **2. No Eligible Units**
```json
{
    "success": true,
    "message": "No eligible units found for billing",
    "generatedCount": 0
}
```

#### **3. Bills Already Generated**
```json
{
    "success": true,
    "message": "Bills already generated for this period",
    "generatedCount": 0,
    "skippedCount": 45
}
```

#### **4. Partial Success**
```json
{
    "success": true,
    "message": "Partial bill generation completed",
    "generatedCount": 40,
    "failedCount": 5,
    "errors": [
        "Unit A-105: Missing unit area for PerSqFt calculation",
        "Unit B-203: Invalid maintenance setting configuration"
    ]
}
```

---

## Monitoring and Logging

### Log Categories
- **Info**: Successful operations, statistics
- **Warning**: Partial failures, configuration issues  
- **Error**: Generation failures, notification failures
- **Debug**: Detailed processing information

### Key Metrics to Monitor
- Bills generated per day/month
- Generation success/failure rates
- Notification delivery rates
- Processing time per society
- Event queue length
- Duplicate prevention effectiveness

---

## Integration Notes

### Database Dependencies
- Requires MaintenanceSetting with AutoGenerateBills enabled
- Unit eligibility based on OccupancyStatus and PrimaryOwnerId
- Bill entity with enhanced structure for tracking
- BillGenerationEvent entity for event processing

### External Service Integration
- Email service for bill notifications
- SMS service for urgent notifications  
- Payment gateway integration (future)
- Society management dashboard integration

### Performance Considerations
- Batch processing for large societies
- Event queue management for high volume
- Database indexing for bill queries
- Retry logic for failed operations

This Auto Bill Generation Job system provides complete automation of recurring billing processes while maintaining flexibility for manual interventions and comprehensive monitoring capabilities.