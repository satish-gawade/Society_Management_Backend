# Monthly Billing Report API

## Overview

Comprehensive billing report system for finance tracking with filters, summary metrics, aging analysis, and export capabilities (XLSX, PDF, CSV).

## Base URL

```
/api/societies/{societyId}/billing-reports
```

## Endpoints

### 1. Get Monthly Billing Report

Get comprehensive billing report with all metrics, breakdowns, and line items.

**Endpoint:** `GET /`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date for report period |
| toDate | DateTime | Yes | End date for report period |
| buildingId | Guid | No | Filter by specific building |
| wingId | Guid | No | Filter by specific wing |
| unitId | Guid | No | Filter by specific unit |
| status | string | No | Filter by status: Pending, Paid, Overdue, Cancelled |
| billType | string | No | Filter by type: Maintenance, Penalty, Other |
| floor | int | No | Filter by floor number |
| unitType | string | No | Filter by unit type (1BHK, 2BHK, etc.) |
| overdueOnly | bool | No | Show only overdue bills |
| includeLineItems | bool | No | Include detailed line items (default: true) |
| includeBuildingBreakdown | bool | No | Include building breakdown (default: true) |
| includeTrends | bool | No | Include monthly trends (default: true) |
| page | int | No | Page number (default: 1) |
| pageSize | int | No | Page size (default: 50) |
| sortBy | string | No | Sort field: BillNumber, UnitNumber, Amount, DueDate, Status, GeneratedAt |
| sortDirection | string | No | Sort direction: asc, desc |

**Response:**

```json
{
  "success": true,
  "message": "Billing report generated successfully",
  "report": {
    "societyId": "guid",
    "societyName": "Green Valley Society",
    "fromDate": "2024-01-01",
    "toDate": "2024-01-31",
    "reportPeriod": "Jan 01, 2024 - Jan 31, 2024",
    "generatedAt": "2024-01-31T12:00:00Z",
    "summary": {
      "totalBills": 450,
      "paidBills": 380,
      "pendingBills": 45,
      "overdueBills": 20,
      "cancelledBills": 5,
      "totalBilledAmount": 2250000.00,
      "totalCollectedAmount": 1900000.00,
      "totalOutstandingAmount": 325000.00,
      "totalLateFeeAmount": 15000.00,
      "totalCancelledAmount": 25000.00,
      "collectionRate": 84.44,
      "outstandingRate": 14.44,
      "overdueRate": 4.44,
      "averageBillAmount": 5000.00,
      "averageCollectionPerUnit": 19000.00,
      "totalUnitsWithBills": 100,
      "unitsFullyPaid": 80,
      "unitsPartiallyPaid": 10,
      "unitsNotPaid": 10,
      "previousPeriodCollected": 1800000.00,
      "collectionGrowthRate": 5.56
    },
    "statusBreakdown": {
      "paid": { "status": "Paid", "count": 380, "amount": 1900000.00, "percentage": 84.44 },
      "pending": { "status": "Pending", "count": 45, "amount": 225000.00, "percentage": 10.00 },
      "overdue": { "status": "Overdue", "count": 20, "amount": 100000.00, "percentage": 4.44 },
      "cancelled": { "status": "Cancelled", "count": 5, "amount": 25000.00, "percentage": 1.11 }
    },
    "typeBreakdown": {
      "items": [
        { "billType": "Maintenance", "count": 400, "totalAmount": 2000000.00, "collectedAmount": 1700000.00, "outstandingAmount": 275000.00, "percentage": 88.89 },
        { "billType": "Penalty", "count": 40, "totalAmount": 200000.00, "collectedAmount": 160000.00, "outstandingAmount": 40000.00, "percentage": 8.89 },
        { "billType": "Other", "count": 10, "totalAmount": 50000.00, "collectedAmount": 40000.00, "outstandingAmount": 10000.00, "percentage": 2.22 }
      ]
    },
    "buildingBreakdown": [
      {
        "buildingId": "guid",
        "buildingName": "Tower A",
        "totalUnits": 50,
        "unitsWithBills": 50,
        "totalBills": 150,
        "paidBills": 130,
        "pendingBills": 15,
        "overdueBills": 5,
        "totalBilledAmount": 750000.00,
        "collectedAmount": 650000.00,
        "outstandingAmount": 75000.00,
        "lateFeeAmount": 5000.00,
        "collectionRate": 86.67,
        "wings": [
          { "wingId": "guid", "wingName": "Wing 1", "totalUnits": 25, "totalBills": 75, "paidBills": 65, "totalBilledAmount": 375000.00, "collectedAmount": 325000.00, "outstandingAmount": 37500.00, "collectionRate": 86.67 }
        ]
      }
    ],
    "monthlyTrends": [
      {
        "year": 2024,
        "month": 1,
        "monthName": "Jan",
        "period": "Jan 2024",
        "billsGenerated": 450,
        "billsPaid": 380,
        "billsOverdue": 20,
        "billedAmount": 2250000.00,
        "collectedAmount": 1900000.00,
        "outstandingAmount": 325000.00,
        "lateFeeAmount": 15000.00,
        "collectionRate": 84.44,
        "growthFromPreviousMonth": 5.56
      }
    ],
    "agingAnalysis": {
      "current": { "label": "Current (0-30 days)", "minDays": 0, "maxDays": 30, "billCount": 45, "amount": 225000.00, "percentage": 69.23 },
      "days30To60": { "label": "31-60 days", "minDays": 31, "maxDays": 60, "billCount": 10, "amount": 50000.00, "percentage": 15.38 },
      "days60To90": { "label": "61-90 days", "minDays": 61, "maxDays": 90, "billCount": 5, "amount": 25000.00, "percentage": 7.69 },
      "days90To180": { "label": "91-180 days", "minDays": 91, "maxDays": 180, "billCount": 3, "amount": 15000.00, "percentage": 4.62 },
      "over180Days": { "label": "Over 180 days", "minDays": 181, "maxDays": 999, "billCount": 2, "amount": 10000.00, "percentage": 3.08 },
      "totalOutstanding": 325000.00,
      "totalBillsOutstanding": 65,
      "averageAgeDays": 28.5
    },
    "topDefaulters": [
      {
        "unitId": "guid",
        "unitNumber": "A-101",
        "buildingName": "Tower A",
        "wingName": "Wing 1",
        "floor": 1,
        "ownerName": "John Doe",
        "ownerPhone": "9876543210",
        "ownerEmail": "john@example.com",
        "outstandingBillCount": 3,
        "totalOutstandingAmount": 15000.00,
        "lateFeeAmount": 1500.00,
        "maxOverdueDays": 45,
        "oldestDueDate": "2023-12-15",
        "agingCategory": "31-60 days"
      }
    ],
    "lineItems": [
      {
        "billId": "guid",
        "billNumber": "BILL-2024-001",
        "unitId": "guid",
        "unitNumber": "A-101",
        "buildingName": "Tower A",
        "wingName": "Wing 1",
        "floor": 1,
        "unitType": "2BHK",
        "ownerName": "John Doe",
        "ownerPhone": "9876543210",
        "billType": "Maintenance",
        "status": "Paid",
        "amount": 5000.00,
        "lateFeeAmount": 0,
        "totalAmount": 5000.00,
        "generatedAt": "2024-01-01",
        "dueDate": "2024-01-15",
        "paidAt": "2024-01-10",
        "paidAmount": 5000.00,
        "outstandingAmount": 0,
        "daysOverdue": null,
        "paymentMethod": "UPI",
        "description": "Monthly maintenance for Jan 2024"
      }
    ],
    "pagination": {
      "currentPage": 1,
      "pageSize": 50,
      "totalItems": 450,
      "totalPages": 9,
      "hasPreviousPage": false,
      "hasNextPage": true
    }
  }
}
```

### 2. Get Billing Summary

Get billing summary without line items.

**Endpoint:** `GET /summary`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| buildingId | Guid | No | Filter by building |

### 3. Get Collection Summary

Get collection summary with payment method breakdown.

**Endpoint:** `GET /collection-summary`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| groupBy | string | No | Group by: Day, Week, Month (default: Month) |

**Response:**

```json
{
  "success": true,
  "message": "Collection summary generated successfully",
  "summary": {
    "societyId": "guid",
    "societyName": "Green Valley Society",
    "fromDate": "2024-01-01",
    "toDate": "2024-01-31",
    "totalBilled": 2250000.00,
    "totalCollected": 1900000.00,
    "totalOutstanding": 325000.00,
    "totalLateFees": 15000.00,
    "collectionEfficiency": 84.44,
    "periods": [
      { "period": "Week of Jan 01", "startDate": "2024-01-01", "endDate": "2024-01-07", "billedAmount": 500000.00, "collectedAmount": 450000.00, "collectionRate": 90.00, "paymentCount": 95 }
    ],
    "paymentMethods": [
      { "paymentMethod": "UPI", "count": 250, "amount": 1000000.00, "percentage": 52.63 },
      { "paymentMethod": "NetBanking", "count": 100, "amount": 600000.00, "percentage": 31.58 },
      { "paymentMethod": "Card", "count": 50, "amount": 300000.00, "percentage": 15.79 }
    ]
  }
}
```

### 4. Get Outstanding Report

Get outstanding report with aging analysis.

**Endpoint:** `GET /outstanding`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| buildingId | Guid | No | Filter by building |
| wingId | Guid | No | Filter by wing |
| minDaysOverdue | int | No | Minimum days overdue |
| minAmount | decimal | No | Minimum outstanding amount |
| sortBy | string | No | Sort by: Amount, DaysOverdue, UnitNumber (default: Amount) |
| sortDirection | string | No | asc or desc (default: desc) |
| page | int | No | Page number (default: 1) |
| pageSize | int | No | Page size (default: 50) |

**Response:**

```json
{
  "success": true,
  "message": "Outstanding report generated successfully",
  "report": {
    "societyId": "guid",
    "societyName": "Green Valley Society",
    "generatedAt": "2024-01-31T12:00:00Z",
    "totalOutstanding": 325000.00,
    "totalUnitsWithOutstanding": 20,
    "averageOutstandingPerUnit": 16250.00,
    "agingAnalysis": { /* Same as in main report */ },
    "lineItems": [
      {
        "unitId": "guid",
        "unitNumber": "A-101",
        "buildingName": "Tower A",
        "wingName": "Wing 1",
        "floor": 1,
        "ownerName": "John Doe",
        "ownerPhone": "9876543210",
        "ownerEmail": "john@example.com",
        "outstandingBillCount": 3,
        "principalOutstanding": 14000.00,
        "lateFeeOutstanding": 1000.00,
        "totalOutstanding": 15000.00,
        "oldestDueDate": "2023-12-15",
        "maxDaysOverdue": 45,
        "agingCategory": "31-60 days",
        "bills": [
          { "billId": "guid", "billNumber": "BILL-2023-350", "billType": "Maintenance", "amount": 5000.00, "lateFee": 500.00, "totalAmount": 5500.00, "dueDate": "2023-12-15", "daysOverdue": 45 }
        ]
      }
    ],
    "pagination": { /* Same structure */ }
  }
}
```

### 5. Get Building-wise Breakdown

**Endpoint:** `GET /by-building`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |

### 6. Get Billing Trends

**Endpoint:** `GET /trends`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date (default: 12 months ago) |
| toDate | DateTime | No | End date (default: today) |

**Response:**

```json
{
  "success": true,
  "message": "Billing trends retrieved successfully",
  "societyId": "guid",
  "fromDate": "2023-02-01",
  "toDate": "2024-01-31",
  "trends": [
    { "year": 2023, "month": 2, "monthName": "Feb", "period": "Feb 2023", "billsGenerated": 100, "billsPaid": 90, "billsOverdue": 5, "billedAmount": 500000.00, "collectedAmount": 450000.00, "outstandingAmount": 25000.00, "lateFeeAmount": 2500.00, "collectionRate": 90.00, "growthFromPreviousMonth": null },
    { "year": 2023, "month": 3, "monthName": "Mar", "period": "Mar 2023", "billsGenerated": 105, "billsPaid": 95, "billsOverdue": 4, "billedAmount": 525000.00, "collectedAmount": 475000.00, "outstandingAmount": 21000.00, "lateFeeAmount": 2000.00, "collectionRate": 90.48, "growthFromPreviousMonth": 5.56 }
  ]
}
```

### 7. Get Aging Analysis

**Endpoint:** `GET /aging`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| buildingId | Guid | No | Filter by building |

### 8. Get Top Defaulters

**Endpoint:** `GET /defaulters`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| top | int | No | Number of defaulters to return (default: 20) |

**Response:**

```json
{
  "success": true,
  "message": "Defaulters list retrieved successfully",
  "societyId": "guid",
  "generatedAt": "2024-01-31T12:00:00Z",
  "totalDefaulters": 20,
  "totalOutstanding": 325000.00,
  "defaulters": [ /* Same structure as topDefaulters in main report */ ]
}
```

### 9. Export Report

Export billing report to XLSX, PDF, or CSV.

**Endpoint:** `POST /export`

**Request Body:**

```json
{
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "buildingId": "guid",
  "wingId": null,
  "unitId": null,
  "status": null,
  "billType": null,
  "format": "xlsx",
  "includeSummary": true,
  "includeCharts": true,
  "includeBuildingBreakdown": true,
  "includeLineItems": true,
  "includeAgingAnalysis": true
}
```

**Response:**

```json
{
  "success": true,
  "message": "Report exported successfully",
  "fileName": "billing_report_20240131_120000.xlsx",
  "fileUrl": "https://storage.blob.core.windows.net/billing-reports/...",
  "contentType": "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
  "fileSizeBytes": 245678,
  "generatedAt": "2024-01-31T12:00:00Z",
  "expiresAt": "2024-02-07T12:00:00Z"
}
```

### 10. Download Report

Download billing report directly as file.

**Endpoint:** `GET /download`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| format | string | No | Export format: xlsx, pdf, csv (default: xlsx) |
| buildingId | Guid | No | Filter by building |
| status | string | No | Filter by status |
| billType | string | No | Filter by bill type |
| includeSummary | bool | No | Include summary (default: true) |
| includeBuildingBreakdown | bool | No | Include building breakdown (default: true) |
| includeAgingAnalysis | bool | No | Include aging analysis (default: true) |
| includeLineItems | bool | No | Include line items (default: true) |

**Response:** File download (binary)

### 11. Get Unit Billing Report

Get billing report for a specific unit.

**Endpoint:** `GET /unit/{unitId}`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date (default: 12 months ago) |
| toDate | DateTime | No | End date (default: today) |

### 12. Get Building Billing Report

Get billing report for a specific building.

**Endpoint:** `GET /building/{buildingId}`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date (default: 3 months ago) |
| toDate | DateTime | No | End date (default: today) |

### 13. Get Overdue Bills Report

Get report of overdue bills only.

**Endpoint:** `GET /overdue`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| buildingId | Guid | No | Filter by building |
| minDaysOverdue | int | No | Minimum days overdue |
| page | int | No | Page number |
| pageSize | int | No | Page size |

### 14. Get Status-wise Breakdown

**Endpoint:** `GET /by-status`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |

## Export Formats

| Format | Content Type | Description |
|--------|--------------|-------------|
| xlsx | application/vnd.openxmlformats-officedocument.spreadsheetml.sheet | Excel spreadsheet with multiple sheets |
| pdf | application/pdf | PDF document with formatted report |
| csv | text/csv | CSV file for data import |

## Aging Categories

| Category | Days Overdue | Risk Level |
|----------|--------------|------------|
| Current | 0-30 days | Low |
| 31-60 days | 31-60 days | Medium |
| 61-90 days | 61-90 days | High |
| 91-180 days | 91-180 days | Critical |
| Over 180 days | 181+ days | Severe |

## Use Cases

### Finance Tracking
- Generate monthly billing reports for committee meetings
- Track collection efficiency over time
- Monitor outstanding amounts and aging

### Defaulter Management
- Identify top defaulters for follow-up
- Export defaulter lists for communication
- Track aging of outstanding amounts

### Building/Wing Analysis
- Compare collection rates across buildings
- Identify underperforming buildings/wings
- Plan targeted collection drives

### Trend Analysis
- Analyze collection trends over months
- Compare current period with previous
- Forecast future collections

## Authorization

| Endpoint | Required Policy |
|----------|----------------|
| Most endpoints | SocietyAdmin |
| Unit billing report | SocietyUser |

## Error Handling

| Status Code | Description |
|-------------|-------------|
| 200 | Success |
| 400 | Invalid request parameters |
| 404 | Society/Resource not found |
| 500 | Internal server error |
