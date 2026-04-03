# Defaulter Report API

## Overview

Comprehensive defaulter report system for collections focus with units having overdue bills, aging buckets, risk categorization, and communication capabilities.

## Base URL

```
/api/societies/{societyId}/defaulter-reports
```

## Endpoints

### 1. Get Defaulter Report

Get comprehensive defaulter report with aging analysis.

**Endpoint:** `GET /`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| buildingId | Guid | No | Filter by building |
| wingId | Guid | No | Filter by wing |
| floor | int | No | Filter by floor |
| minOutstandingAmount | decimal | No | Minimum outstanding amount |
| minDaysOverdue | int | No | Minimum days overdue |
| agingBucket | string | No | Filter by bucket: current, 1-30, 31-60, 61-90, 91-180, over180 |
| chronicDefaultersOnly | bool | No | Only chronic defaulters (3+ bills) |
| includeContactDetails | bool | No | Include contact info (default: true) |
| includeBillDetails | bool | No | Include bill details (default: true) |
| includePaymentHistory | bool | No | Include payment history (default: false) |
| sortBy | string | No | Sort: OutstandingAmount, DaysOverdue, UnitNumber, BillCount |
| sortDirection | string | No | asc, desc (default: desc) |
| page | int | No | Page number (default: 1) |
| pageSize | int | No | Page size (default: 50) |

**Response:**

```json
{
  "success": true,
  "message": "Defaulter report generated successfully",
  "report": {
    "societyId": "guid",
    "societyName": "Green Valley Society",
    "generatedAt": "2024-01-31T12:00:00Z",
    "reportTitle": "Defaulter Report - Collections Focus",
    "summary": {
      "totalDefaulters": 25,
      "totalUnitsInSociety": 200,
      "defaulterPercentage": 12.5,
      "totalOutstandingAmount": 450000.00,
      "totalPrincipalOutstanding": 400000.00,
      "totalLateFeeOutstanding": 50000.00,
      "totalOverdueBills": 45,
      "averageOutstandingPerDefaulter": 18000.00,
      "averageDaysOverdue": 42.5,
      "highRiskDefaulters": 5,
      "mediumRiskDefaulters": 10,
      "lowRiskDefaulters": 10
    },
    "agingAnalysis": {
      "current": { "bucketName": "Current (Not Due)", "minDays": 0, "maxDays": 0, "unitCount": 5, "billCount": 5, "amount": 25000.00, "percentage": 5.56, "riskLevel": "Low" },
      "days1To30": { "bucketName": "1-30 Days", "minDays": 1, "maxDays": 30, "unitCount": 8, "billCount": 10, "amount": 80000.00, "percentage": 17.78, "riskLevel": "Low" },
      "days31To60": { "bucketName": "31-60 Days", "minDays": 31, "maxDays": 60, "unitCount": 5, "billCount": 8, "amount": 75000.00, "percentage": 16.67, "riskLevel": "Medium" },
      "days61To90": { "bucketName": "61-90 Days", "minDays": 61, "maxDays": 90, "unitCount": 4, "billCount": 8, "amount": 100000.00, "percentage": 22.22, "riskLevel": "Medium" },
      "days91To180": { "bucketName": "91-180 Days", "minDays": 91, "maxDays": 180, "unitCount": 2, "billCount": 10, "amount": 120000.00, "percentage": 26.67, "riskLevel": "High" },
      "over180Days": { "bucketName": "Over 180 Days", "minDays": 181, "maxDays": 999, "unitCount": 1, "billCount": 4, "amount": 50000.00, "percentage": 11.11, "riskLevel": "Critical" },
      "totalOutstanding": 450000.00,
      "weightedAverageDaysOverdue": 42.5
    },
    "buildingBreakdown": [
      {
        "buildingId": "guid",
        "buildingName": "Tower A",
        "totalUnits": 100,
        "defaulterUnits": 15,
        "defaulterPercentage": 15.00,
        "totalOutstanding": 270000.00,
        "overdueBillCount": 28,
        "averageDaysOverdue": 45.2,
        "wings": [
          { "wingId": "guid", "wingName": "Wing 1", "totalUnits": 50, "defaulterUnits": 8, "totalOutstanding": 150000.00 }
        ]
      }
    ],
    "defaulters": [
      {
        "unitId": "guid",
        "unitNumber": "A-101",
        "buildingName": "Tower A",
        "wingName": "Wing 1",
        "floor": 1,
        "unitType": "2BHK",
        "ownerId": "guid",
        "ownerName": "John Doe",
        "ownerPhone": "9876543210",
        "ownerEmail": "john@example.com",
        "tenantName": null,
        "tenantPhone": null,
        "overdueBillCount": 3,
        "principalOutstanding": 15000.00,
        "lateFeeOutstanding": 2000.00,
        "totalOutstanding": 17000.00,
        "oldestDueDate": "2023-11-15",
        "maxDaysOverdue": 75,
        "agingCategory": "61-90 days",
        "riskLevel": "Medium",
        "lastPaymentDate": null,
        "lastPaymentAmount": null,
        "monthsSinceLastPayment": 0,
        "isChronicDefaulter": true,
        "overdueBills": [
          {
            "billId": "guid",
            "billNumber": "BILL-2023-350",
            "billType": "Maintenance",
            "description": "Monthly maintenance Nov 2023",
            "amount": 5000.00,
            "lateFee": 750.00,
            "totalAmount": 5750.00,
            "generatedDate": "2023-11-01",
            "dueDate": "2023-11-15",
            "daysOverdue": 75,
            "status": "Overdue"
          }
        ],
        "tags": ["Chronic Defaulter"]
      }
    ],
    "chronicDefaulters": [
      {
        "unitId": "guid",
        "unitNumber": "A-101",
        "buildingName": "Tower A",
        "ownerName": "John Doe",
        "ownerPhone": "9876543210",
        "totalDefaultInstances": 3,
        "consecutiveDefaultMonths": 3,
        "totalOutstanding": 17000.00,
        "defaultPattern": "Regular",
        "recommendedAction": "Personal Visit"
      }
    ],
    "collectionPriorities": [
      {
        "priority": 1,
        "category": "Quick Wins",
        "description": "High value, recently overdue - most likely to pay with gentle reminder",
        "unitCount": 5,
        "totalAmount": 125000.00,
        "recommendedAction": "Send friendly reminder via SMS/Email",
        "expectedRecoveryRate": "80-90%"
      },
      {
        "priority": 2,
        "category": "Follow-up Required",
        "description": "31-60 days overdue - needs active follow-up",
        "unitCount": 5,
        "totalAmount": 75000.00,
        "recommendedAction": "Phone call and formal notice",
        "expectedRecoveryRate": "60-70%"
      },
      {
        "priority": 3,
        "category": "Escalation Required",
        "description": "61-90 days overdue - needs escalation and personal visit",
        "unitCount": 4,
        "totalAmount": 100000.00,
        "recommendedAction": "Personal visit by committee member",
        "expectedRecoveryRate": "40-50%"
      },
      {
        "priority": 4,
        "category": "Legal Action Consideration",
        "description": "Over 90 days - consider legal notice or facility restriction",
        "unitCount": 3,
        "totalAmount": 170000.00,
        "recommendedAction": "Issue legal notice, restrict common facilities",
        "expectedRecoveryRate": "20-30%"
      }
    ],
    "pagination": {
      "currentPage": 1,
      "pageSize": 50,
      "totalItems": 25,
      "totalPages": 1,
      "hasPreviousPage": false,
      "hasNextPage": false
    }
  }
}
```

### 2. Get Defaulter Summary

Get quick summary statistics.

**Endpoint:** `GET /summary`

### 3. Get Aging Analysis

Get aging analysis for outstanding amounts.

**Endpoint:** `GET /aging`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| buildingId | Guid | No | Filter by building |

### 4. Get Defaulters by Aging Bucket

**Endpoint:** `GET /by-aging/{bucket}`

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| bucket | string | Aging bucket: current, 1-30, 31-60, 61-90, 91-180, over180 |

### 5. Get High Risk Defaulters

Get defaulters with high risk (>90 days or >₹50,000).

**Endpoint:** `GET /high-risk`

### 6. Get Chronic Defaulters

Get defaulters with 3+ overdue bills.

**Endpoint:** `GET /chronic`

### 7. Get Defaulters by Building

**Endpoint:** `GET /by-building/{buildingId}`

### 8. Get Collection Priorities

Get prioritized collection recommendations.

**Endpoint:** `GET /collection-priorities`

**Response:**

```json
{
  "success": true,
  "message": "Collection priorities retrieved successfully",
  "societyId": "guid",
  "generatedAt": "2024-01-31T12:00:00Z",
  "totalOutstanding": 450000.00,
  "totalDefaulters": 25,
  "priorities": [
    {
      "priority": 1,
      "category": "Quick Wins",
      "description": "High value, recently overdue - most likely to pay",
      "unitCount": 5,
      "totalAmount": 125000.00,
      "recommendedAction": "Send friendly reminder via SMS/Email",
      "expectedRecoveryRate": "80-90%"
    }
  ]
}
```

### 9. Export Report

**Endpoint:** `POST /export`

**Request Body:**

```json
{
  "buildingId": null,
  "wingId": null,
  "minOutstandingAmount": null,
  "minDaysOverdue": null,
  "agingBucket": null,
  "format": "xlsx",
  "includeSummary": true,
  "includeAgingAnalysis": true,
  "includeContactDetails": true,
  "includeBillDetails": false
}
```

### 10. Download Report

**Endpoint:** `GET /download`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| format | string | No | xlsx, pdf, csv (default: xlsx) |
| buildingId | Guid | No | Filter by building |
| minAmount | decimal | No | Minimum outstanding |
| minDaysOverdue | int | No | Minimum days overdue |
| agingBucket | string | No | Filter by bucket |
| includeSummary | bool | No | Include summary (default: true) |
| includeAgingAnalysis | bool | No | Include aging (default: true) |
| includeContactDetails | bool | No | Include contacts (default: true) |
| includeBillDetails | bool | No | Include bills (default: false) |

### 11. Send Payment Reminders

Send reminders to specific defaulters.

**Endpoint:** `POST /send-reminders`

**Request Body:**

```json
{
  "unitIds": ["guid1", "guid2"],
  "minOutstandingAmount": null,
  "minDaysOverdue": null,
  "channel": "Both",
  "customMessage": null,
  "includePaymentLink": true
}
```

**Response:**

```json
{
  "success": true,
  "message": "Reminders sent: 10 emails, 8 SMS",
  "totalTargeted": 10,
  "emailsSent": 10,
  "smsSent": 8,
  "failed": 0,
  "results": [
    { "unitId": "guid", "unitNumber": "A-101", "emailSent": true, "smsSent": true, "error": null }
  ]
}
```

### 12. Send Bulk Reminders

Send reminders to all defaulters matching criteria.

**Endpoint:** `POST /send-bulk-reminders`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| channel | string | No | Email, SMS, Both (default: Both) |
| minDaysOverdue | int | No | Minimum days overdue |
| minAmount | decimal | No | Minimum outstanding amount |

### 13. Get Unit Defaulter Details

Get defaulter details for specific unit.

**Endpoint:** `GET /unit/{unitId}`

### 14. Get Building Breakdown

Get building-wise defaulter breakdown.

**Endpoint:** `GET /building-breakdown`

## Aging Buckets

| Bucket | Days Overdue | Risk Level |
|--------|--------------|------------|
| Current | Not yet due | Low |
| 1-30 Days | 1-30 | Low |
| 31-60 Days | 31-60 | Medium |
| 61-90 Days | 61-90 | Medium |
| 91-180 Days | 91-180 | High |
| Over 180 Days | 181+ | Critical |

## Risk Classification

| Risk Level | Criteria |
|------------|----------|
| High | >90 days overdue OR >₹50,000 outstanding |
| Medium | 31-90 days overdue OR ₹10,000-50,000 outstanding |
| Low | <30 days overdue AND <₹10,000 outstanding |

## Collection Priority Framework

| Priority | Category | Criteria | Expected Recovery |
|----------|----------|----------|-------------------|
| 1 | Quick Wins | High value, <30 days overdue | 80-90% |
| 2 | Follow-up Required | 31-60 days overdue | 60-70% |
| 3 | Escalation Required | 61-90 days overdue | 40-50% |
| 4 | Legal Action | >90 days overdue | 20-30% |

## Export Formats

| Format | Content Type | Description |
|--------|--------------|-------------|
| xlsx | application/vnd.openxmlformats-officedocument.spreadsheetml.sheet | Excel spreadsheet |
| pdf | application/pdf | PDF document |
| csv | text/csv | CSV for data import |

## Use Cases

### Daily Collections
- Review high-risk defaulters
- Prioritize follow-ups
- Send targeted reminders

### Monthly Review
- Generate full report for committee
- Analyze aging trends
- Track chronic defaulters

### Communication
- Bulk reminder campaigns
- Individual follow-up
- Escalation notices

## Authorization

| Endpoint | Required Policy |
|----------|----------------|
| Most endpoints | SocietyAdmin |
| Unit details | SocietyUser |

## Error Handling

| Status Code | Description |
|-------------|-------------|
| 200 | Success |
| 400 | Invalid request |
| 404 | Society/Resource not found |
| 500 | Internal server error |
