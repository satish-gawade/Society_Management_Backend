# Admin Dashboard KPIs API

## Overview

The Admin Dashboard API provides comprehensive real-time KPIs for society management, including collection, outstanding dues, complaint summary, visitor counts, and amenity usage statistics.

## Base URL

```
/api/societies/{societyId}/dashboard
```

## Endpoints

### 1. Get Complete Dashboard

Get comprehensive admin dashboard with all KPIs.

**Endpoint:** `GET /`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date for metrics |
| toDate | DateTime | No | End date for metrics |
| period | string | No | Predefined period: Today, ThisWeek, ThisMonth, ThisQuarter, ThisYear, Last30Days, Last90Days |
| buildingId | Guid | No | Filter by building |
| includeCollectionKpis | bool | No | Include collection metrics (default: true) |
| includeOutstandingKpis | bool | No | Include outstanding metrics (default: true) |
| includeComplaintKpis | bool | No | Include complaint metrics (default: true) |
| includeVisitorKpis | bool | No | Include visitor metrics (default: true) |
| includeAmenityKpis | bool | No | Include amenity metrics (default: true) |
| includePropertyKpis | bool | No | Include property metrics (default: true) |
| includeTrends | bool | No | Include trends (default: true) |
| includeRecentActivity | bool | No | Include recent activity (default: true) |
| includeAlerts | bool | No | Include alerts (default: true) |
| recentActivityLimit | int | No | Number of recent activities (default: 10) |
| topDefaultersLimit | int | No | Number of top defaulters (default: 10) |

**Response:**

```json
{
  "success": true,
  "message": "Dashboard loaded successfully",
  "dashboard": {
    "societyId": "guid",
    "societyName": "Green Valley Apartments",
    "generatedAt": "2024-01-15T10:30:00Z",
    "period": "This Month",
    "periodStart": "2024-01-01",
    "periodEnd": "2024-01-15",
    "collection": {
      "totalCollected": 2500000,
      "totalCollectedThisMonth": 450000,
      "totalCollectedThisYear": 2500000,
      "totalCollectedToday": 25000,
      "paymentsThisMonth": 85,
      "paymentsThisYear": 400,
      "paymentsToday": 5,
      "collectionRateThisMonth": 92.5,
      "collectionRateOverall": 88.3,
      "collectionByMethod": {
        "UPI": 200000,
        "NetBanking": 150000,
        "Card": 100000
      },
      "countByMethod": {
        "UPI": 45,
        "NetBanking": 25,
        "Card": 15
      },
      "averagePaymentAmount": 5294.12,
      "lateFeeCollectedThisMonth": 12500,
      "lateFeeCollectedThisYear": 75000,
      "changeFromLastMonth": 50000,
      "changePercentage": 12.5,
      "changeDirection": "Up",
      "monthlyTrend": [
        {
          "year": 2024,
          "month": 1,
          "monthName": "Jan 2024",
          "amountCollected": 450000,
          "paymentCount": 85,
          "collectionRate": 92.5
        }
      ]
    },
    "outstanding": {
      "totalOutstanding": 350000,
      "outstandingBillCount": 45,
      "unitsWithDues": 32,
      "averageOutstandingPerUnit": 10937.5,
      "current": 150000,
      "thirtyToSixty": 100000,
      "sixtyToNinety": 50000,
      "overNinety": 50000,
      "currentCount": 20,
      "thirtyToSixtyCount": 10,
      "sixtyToNinetyCount": 8,
      "overNinetyCount": 7,
      "agingDistribution": [
        {
          "bucket": "0-30 Days",
          "daysMin": 0,
          "daysMax": 30,
          "amount": 150000,
          "count": 20,
          "percentage": 42.9
        }
      ],
      "topDefaulters": [
        {
          "unitId": "guid",
          "unitNumber": "A-101",
          "buildingName": "Tower A",
          "wingName": "North",
          "ownerName": "John Doe",
          "mobile": "+91-9876543210",
          "totalOutstanding": 45000,
          "overdueDays": 75,
          "pendingBillCount": 3,
          "lastPaymentDate": "2023-11-15",
          "lastPaymentAmount": 5000
        }
      ],
      "byBuilding": [
        {
          "buildingId": "guid",
          "buildingName": "Tower A",
          "totalOutstanding": 180000,
          "unitsWithDues": 18,
          "totalUnits": 100,
          "collectionRate": 82
        }
      ],
      "changeFromLastMonth": -20000,
      "changePercentage": -5.4,
      "changeDirection": "Down"
    },
    "complaints": {
      "totalComplaints": 150,
      "openComplaints": 12,
      "inProgressComplaints": 8,
      "resolvedComplaints": 120,
      "closedComplaints": 115,
      "escalatedComplaints": 5,
      "reopenedComplaints": 2,
      "complaintsThisMonth": 25,
      "complaintsThisWeek": 6,
      "complaintsToday": 1,
      "resolvedThisMonth": 22,
      "resolutionRateThisMonth": 88,
      "resolutionRateOverall": 80,
      "averageResolutionTimeHours": 48.5,
      "averageFirstResponseTimeHours": 4.2,
      "slaComplianceRate": 92,
      "slaBreachedCount": 3,
      "slaAtRiskCount": 2,
      "byStatus": {
        "Open": 12,
        "InProgress": 8,
        "Resolved": 120,
        "Closed": 115
      },
      "byCategory": {
        "Plumbing": 35,
        "Electrical": 28,
        "Civil": 22,
        "Housekeeping": 40,
        "Other": 25
      },
      "byUrgency": {
        "Low": 50,
        "Medium": 70,
        "High": 25,
        "Critical": 5
      },
      "monthlyTrend": [
        {
          "year": 2024,
          "month": 1,
          "monthName": "Jan 2024",
          "total": 25,
          "resolved": 22,
          "resolutionRate": 88,
          "avgResolutionHours": 42.5
        }
      ],
      "recentComplaints": [
        {
          "complaintId": "guid",
          "complaintNumber": "CMP-2024-0125",
          "subject": "Water leakage in bathroom",
          "category": "Plumbing",
          "status": "Open",
          "urgency": "High",
          "unitNumber": "B-205",
          "raisedBy": "Jane Smith",
          "raisedAt": "2024-01-15T08:30:00Z",
          "ageInDays": 0,
          "isEscalated": false,
          "slaAtRisk": false
        }
      ]
    },
    "visitors": {
      "totalVisitorsToday": 45,
      "totalVisitorsThisWeek": 280,
      "totalVisitorsThisMonth": 1200,
      "currentlyInside": 12,
      "checkedIn": 45,
      "checkedOut": 33,
      "preApproved": 8,
      "rejected": 2,
      "expired": 0,
      "byPurpose": {
        "Guest": 500,
        "Delivery": 400,
        "Service": 200,
        "Vendor": 100
      },
      "vehiclesParkedToday": 25,
      "twoWheelers": 15,
      "fourWheelers": 10,
      "averageVisitDurationMinutes": 45.5,
      "hourlyDistribution": [
        {
          "hour": 10,
          "timeRange": "10:00 - 10:59",
          "count": 8,
          "percentage": 17.8
        }
      ],
      "peakHour": 10,
      "peakHourRange": "10:00 - 10:59",
      "changeFromLastWeek": 12.5,
      "changeDirection": "Up",
      "topVisitedUnits": [
        {
          "unitId": "guid",
          "unitNumber": "A-101",
          "buildingName": "Tower A",
          "visitorCount": 25
        }
      ]
    },
    "amenities": {
      "totalAmenities": 8,
      "activeAmenities": 8,
      "totalBookingsThisMonth": 120,
      "totalBookingsToday": 5,
      "pendingBookings": 10,
      "completedBookings": 100,
      "cancelledBookings": 10,
      "revenueThisMonth": 25000,
      "revenueThisYear": 150000,
      "averageBookingValue": 250,
      "popularAmenities": [
        {
          "amenityId": "guid",
          "amenityName": "Swimming Pool",
          "bookingCount": 50,
          "revenue": 10000,
          "utilizationRate": 75
        }
      ],
      "overallUtilizationRate": 68,
      "monthlyTrend": [
        {
          "year": 2024,
          "month": 1,
          "monthName": "Jan 2024",
          "bookingCount": 120,
          "revenue": 25000
        }
      ]
    },
    "property": {
      "totalUnits": 500,
      "occupiedUnits": 450,
      "vacantUnits": 50,
      "occupancyRate": 90,
      "unitsByType": {
        "1BHK": 100,
        "2BHK": 250,
        "3BHK": 150
      },
      "unitsByStatus": {
        "Occupied": 450,
        "Vacant": 40,
        "UnderMaintenance": 10
      },
      "totalBuildings": 5,
      "totalWings": 10,
      "totalFloors": 75,
      "totalResidents": 1500,
      "totalOwners": 450,
      "totalTenants": 50,
      "totalFamilyMembers": 1000
    },
    "quickStats": {
      "pendingApprovals": 5,
      "upcomingEvents": 3,
      "expiringDocuments": 2,
      "expiringContracts": 1,
      "unassignedComplaints": 4,
      "overdueWorkOrders": 2,
      "pendingDeliveries": 8,
      "storedParcels": 15
    },
    "trends": {
      "collectionGrowth": 12.5,
      "occupancyGrowth": 2.0,
      "complaintReductionRate": 8.5,
      "visitorGrowth": 5.3,
      "overallHealthScore": "Good",
      "healthScoreValue": 78
    },
    "recentActivity": [
      {
        "activityType": "Payment",
        "title": "Payment Received",
        "description": "₹5,000 from Unit A-101",
        "timestamp": "2024-01-15T10:25:00Z",
        "timeAgo": "5m ago",
        "icon": "payment",
        "entityId": "guid",
        "entityType": "Payment"
      }
    ],
    "alerts": [
      {
        "alertType": "OverdueBills",
        "severity": "Warning",
        "title": "Overdue Bills",
        "message": "45 bills are overdue and need attention",
        "count": 45,
        "actionUrl": "/billing/overdue",
        "createdAt": "2024-01-15T10:30:00Z"
      }
    ]
  }
}
```

### 2. Get Collection KPIs

Get payment collection statistics only.

**Endpoint:** `GET /collection`

**Query Parameters:** Same as main dashboard

**Response:** `CollectionKpiResponseDto`

### 3. Get Outstanding KPIs

Get outstanding dues statistics only.

**Endpoint:** `GET /outstanding`

**Query Parameters:** Same as main dashboard

**Response:** `OutstandingKpiResponseDto`

### 4. Get Complaint KPIs

Get complaint/helpdesk statistics only.

**Endpoint:** `GET /complaints`

**Query Parameters:** Same as main dashboard

**Response:** `ComplaintKpiResponseDto`

### 5. Get Visitor KPIs

Get visitor statistics only.

**Endpoint:** `GET /visitors`

**Query Parameters:** Same as main dashboard

**Response:** `VisitorKpiResponseDto`

### 6. Get Amenity KPIs

Get amenity booking statistics only.

**Endpoint:** `GET /amenities`

**Query Parameters:** Same as main dashboard

**Response:** `AmenityKpiResponseDto`

### 7. Get Property KPIs

Get property (units, buildings, occupancy) statistics.

**Endpoint:** `GET /property`

**Response:** `PropertyKpiDto`

### 8. Get Defaulters List

Get detailed list of units with outstanding dues.

**Endpoint:** `GET /defaulters`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| minAgeDays | int | No | Minimum overdue days |
| maxAgeDays | int | No | Maximum overdue days |
| minAmount | decimal | No | Minimum outstanding amount |
| buildingId | Guid | No | Filter by building |
| sortBy | string | No | Sort by: Amount, Unit, Days (default: Amount) |
| sortDescending | bool | No | Sort descending (default: true) |
| page | int | No | Page number (default: 1) |
| pageSize | int | No | Page size (default: 20) |

**Response:**

```json
{
  "success": true,
  "message": "Found 32 units with outstanding dues",
  "defaulters": [
    {
      "unitId": "guid",
      "unitNumber": "A-101",
      "buildingName": "Tower A",
      "wingName": "North",
      "ownerName": "John Doe",
      "mobile": "+91-9876543210",
      "totalOutstanding": 45000,
      "overdueDays": 75,
      "pendingBillCount": 3,
      "lastPaymentDate": "2023-11-15",
      "lastPaymentAmount": 5000
    }
  ],
  "totalCount": 32,
  "totalOutstanding": 350000,
  "page": 1,
  "pageSize": 20,
  "totalPages": 2
}
```

### 9. Get Health Score

Get society health score with breakdown.

**Endpoint:** `GET /health-score`

**Response:**

```json
{
  "success": true,
  "message": "Health score calculated successfully",
  "score": 78,
  "rating": "Good",
  "breakdown": {
    "collectionScore": 85,
    "occupancyScore": 90,
    "complaintScore": 72,
    "maintenanceScore": 68,
    "complianceScore": 75,
    "collectionWeight": 30,
    "occupancyWeight": 20,
    "complaintWeight": 20,
    "maintenanceWeight": 15,
    "complianceWeight": 15
  },
  "recommendations": [
    "Complaint resolution rate needs improvement. Review SLA compliance.",
    "Some documents or contracts are expiring soon. Review compliance status."
  ]
}
```

### 10. Get Mini KPI Cards

Get compact KPI cards for quick overview.

**Endpoint:** `GET /mini-cards`

**Response:**

```json
[
  {
    "title": "Collection This Month",
    "value": "₹4,50,000",
    "subtitle": "Total payments received",
    "changeValue": 12.5,
    "changeText": "12.5% vs last month",
    "changeDirection": "Up",
    "icon": "currency_rupee",
    "color": "#22c55e"
  },
  {
    "title": "Total Outstanding",
    "value": "₹3,50,000",
    "subtitle": "Pending dues",
    "icon": "account_balance_wallet",
    "color": "#ef4444"
  },
  {
    "title": "Open Complaints",
    "value": "12",
    "subtitle": "Pending resolution",
    "icon": "support_agent",
    "color": "#f59e0b"
  },
  {
    "title": "Visitors Today",
    "value": "45",
    "subtitle": "Check-ins",
    "icon": "person",
    "color": "#3b82f6"
  }
]
```

### 11. Export Dashboard

Export dashboard data as PDF, Excel, or CSV.

**Endpoint:** `POST /export`

**Request Body:**

```json
{
  "format": "pdf",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "includeCollectionReport": true,
  "includeOutstandingReport": true,
  "includeComplaintReport": true,
  "includeVisitorReport": true,
  "includeAmenityReport": true,
  "includeCharts": true
}
```

**Response:**

```json
{
  "success": true,
  "message": "Dashboard exported successfully",
  "fileName": "dashboard_report_20240115_103000.pdf",
  "fileUrl": "https://storage.blob.core.windows.net/...",
  "contentType": "application/pdf",
  "fileSizeBytes": 245678,
  "generatedAt": "2024-01-15T10:30:00Z",
  "expiresAt": "2024-01-16T10:30:00Z"
}
```

## Period Options

| Period | Description |
|--------|-------------|
| Today | Current day only |
| ThisWeek | Current week (Sunday to today) |
| ThisMonth | Current month (1st to today) |
| ThisQuarter | Current quarter |
| ThisYear | Current year (Jan 1 to today) |
| Last30Days | Past 30 days |
| Last90Days | Past 90 days |
| Custom | Use fromDate and toDate |

## Health Score Calculation

The health score (0-100) is calculated using weighted components:

| Component | Weight | Description |
|-----------|--------|-------------|
| Collection | 30% | Based on collection rate |
| Occupancy | 20% | Based on occupancy rate |
| Complaint | 20% | Based on resolution rate and SLA compliance |
| Maintenance | 15% | Based on work order completion |
| Compliance | 15% | Based on document/contract validity |

### Health Score Ratings

| Score Range | Rating |
|-------------|--------|
| 85-100 | Excellent |
| 70-84 | Good |
| 55-69 | Fair |
| 0-54 | Poor |

## Alert Severities

| Severity | Description |
|----------|-------------|
| Critical | Requires immediate attention |
| Warning | Needs attention soon |
| Info | Informational |

## Error Handling

| Status Code | Description |
|-------------|-------------|
| 200 | Success |
| 400 | Invalid request |
| 404 | Society not found |
| 500 | Internal server error |

## Best Practices

1. **Caching**: Cache dashboard data for 5-15 minutes for better performance
2. **Selective Loading**: Use include flags to load only needed KPIs
3. **Pagination**: Use pagination for defaulters and other lists
4. **Periodic Refresh**: Set up auto-refresh every 5-10 minutes on frontend
5. **Mobile Optimization**: Use mini-cards endpoint for mobile dashboards
