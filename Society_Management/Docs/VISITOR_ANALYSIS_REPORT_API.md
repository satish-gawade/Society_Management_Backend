# Visitor Analysis Report API Documentation

## Overview

The Visitor Analysis Report API provides comprehensive visitor traffic analysis for security planning. It includes traffic analysis by date, unit, and vehicle type, peak time identification, security insights, and trend monitoring.

## Base URL

```
/api/societies/{societyId}/reports/visitor-analysis
```

## Authentication

All endpoints require JWT Bearer token authentication with appropriate society access.

---

## Endpoints

### 1. Get Comprehensive Visitor Analysis Report

Retrieves a complete visitor analysis report with traffic data, peak times, and security insights.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis`

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| StartDate | DateTime | No | Report period start date |
| EndDate | DateTime | No | Report period end date |
| UnitId | Guid | No | Filter by specific unit |
| BuildingId | Guid | No | Filter by building |
| Purpose | string | No | Filter by visit purpose (Guest, Delivery, Service, Vendor, Meeting) |
| VehicleType | string | No | Filter by vehicle type (Car, Bike, Scooter, Auto) |
| HasVehicle | bool | No | Filter visitors with/without vehicles |
| Status | string | No | Filter by status (CheckedIn, CheckedOut, Denied, Cancelled) |
| EntryGate | string | No | Filter by entry gate |
| IsPreApproved | bool | No | Filter pre-approved visits |
| IsFrequentVisitor | bool | No | Filter frequent visitors |
| CompanyName | string | No | Filter by company/organization name |
| SortBy | string | No | Sort field (EntryTime, Name, Purpose, Unit) |
| SortOrder | string | No | Sort order (Asc, Desc) |
| PageNumber | int | No | Page number (default: 1) |
| PageSize | int | No | Page size (default: 20, max: 100) |

**Response:**
```json
{
  "success": true,
  "data": {
    "summary": {
      "totalVisitors": 450,
      "totalVisits": 450,
      "uniqueVisitors": 320,
      "totalPersonCount": 580,
      "currentlyInside": 12,
      "checkedOutCount": 430,
      "deniedCount": 8,
      "cancelledCount": 0,
      "visitorsWithVehicles": 185,
      "preApprovedVisits": 120,
      "frequentVisitors": 45,
      "blacklistedAttempts": 2,
      "averageVisitDurationMinutes": 45.5,
      "averageVisitorsPerDay": 15.0,
      "averageVisitorsPerUnit": 4.5,
      "peakDay": "Saturday, Dec 14",
      "peakHour": "10:00 - 11:00",
      "mostCommonPurpose": "Guest",
      "unitsWithVisitors": 100,
      "reportPeriod": "2024-12-01 to 2024-12-31"
    },
    "dailyTraffic": [
      {
        "date": "2024-12-01",
        "dayName": "Sunday",
        "totalVisitors": 18,
        "totalPersonCount": 25,
        "checkedIn": 0,
        "checkedOut": 18,
        "denied": 0,
        "withVehicles": 8,
        "preApproved": 5,
        "peakHour": "11:00",
        "peakHourCount": 5,
        "changeFromPreviousDay": 0
      }
    ],
    "hourlyTraffic": [
      {
        "hour": 10,
        "timeSlot": "10:00 - 11:00",
        "totalVisitors": 65,
        "averageVisitors": 2,
        "peakDayCount": 8,
        "percentageOfTotal": 14.4,
        "trafficLevel": "High",
        "isPeakHour": true
      }
    ],
    "peakTimeAnalysis": {
      "peakHours": [
        {
          "period": "10",
          "displayName": "10:00 - 11:00",
          "visitorCount": 65,
          "percentageOfTotal": 14.4,
          "trafficLevel": "High"
        }
      ],
      "peakDays": [
        {
          "period": "6",
          "displayName": "Saturday",
          "visitorCount": 85,
          "percentageOfTotal": 18.9,
          "trafficLevel": "High"
        }
      ],
      "busiestDayOfWeek": "Saturday",
      "quietestDayOfWeek": "Monday",
      "busiestTimeSlot": "10:00 - 11:00",
      "quietestTimeSlot": "02:00 - 03:00",
      "morningRushCount": 95,
      "eveningRushCount": 78,
      "weekdayAverage": 12.5,
      "weekendAverage": 22.3,
      "recommendations": [
        {
          "category": "Staffing",
          "priority": "High",
          "title": "Peak Hour Staffing",
          "description": "High traffic concentration during 10:00 - 11:00",
          "actionRequired": "Ensure additional security personnel during peak hours",
          "impact": "Improved visitor processing and reduced wait times"
        }
      ]
    },
    "topVisitedUnits": [
      {
        "unitId": "guid",
        "unitNumber": "A-301",
        "buildingName": "Tower A",
        "wingName": "North",
        "floorNumber": "3",
        "ownerName": "John Doe",
        "totalVisits": 25,
        "totalPersonCount": 35,
        "uniqueVisitors": 20,
        "frequentVisitors": 5,
        "visitsWithVehicles": 12,
        "deniedVisits": 1,
        "mostCommonPurpose": "Guest",
        "averageVisitsPerDay": 0.83,
        "averageVisitDurationMinutes": 52.5,
        "lastVisit": "2024-12-18T15:30:00Z",
        "rank": 1
      }
    ],
    "purposeBreakdown": [
      {
        "purpose": "Guest",
        "visitCount": 200,
        "totalPersonCount": 280,
        "percentage": 44.4,
        "averageDurationMinutes": 65.0,
        "withVehicles": 85,
        "peakTime": "11:00",
        "topCompanies": []
      },
      {
        "purpose": "Delivery",
        "visitCount": 120,
        "totalPersonCount": 120,
        "percentage": 26.7,
        "averageDurationMinutes": 8.5,
        "withVehicles": 60,
        "peakTime": "14:00",
        "topCompanies": ["Amazon", "Swiggy", "Zomato"]
      }
    ],
    "vehicleAnalysis": {
      "totalVehicleVisits": 185,
      "vehiclePercentage": 41.1,
      "byVehicleType": [
        {
          "vehicleType": "Car",
          "count": 95,
          "percentage": 51.4,
          "uniqueVehicles": 80,
          "peakTime": "11:00"
        },
        {
          "vehicleType": "Bike",
          "count": 60,
          "percentage": 32.4,
          "uniqueVehicles": 55,
          "peakTime": "13:00"
        }
      ],
      "parkingSlotsUsed": 145,
      "peakVehicleHour": "11:00 - 12:00",
      "peakVehicleHourCount": 25,
      "mostCommonVehicleType": "Car",
      "repeatVehicles": 35
    },
    "gateTraffic": [
      {
        "gateName": "Main Gate",
        "totalEntries": 380,
        "totalExits": 375,
        "totalTraffic": 755,
        "percentageOfTotal": 84.4,
        "peakHour": "10:00",
        "vehicleEntries": 165,
        "averageProcessingTimeSeconds": 30
      }
    ],
    "topCompanies": [
      {
        "companyName": "Amazon",
        "visitCount": 45,
        "primaryPurpose": "Delivery",
        "uniqueVisitors": 12,
        "unitsVisited": 40,
        "averageDurationMinutes": 5.5,
        "lastVisit": "2024-12-18T16:00:00Z",
        "rank": 1
      }
    ],
    "securityInsights": {
      "totalDeniedEntries": 8,
      "denialReasons": [
        {
          "reason": "Resident not available",
          "count": 4,
          "percentage": 50.0
        },
        {
          "reason": "No valid ID",
          "count": 2,
          "percentage": 25.0
        }
      ],
      "blacklistedAttempts": 2,
      "unverifiedOtpEntries": 15,
      "lateNightVisits": 5,
      "earlyMorningVisits": 8,
      "longDurationVisits": 12,
      "quickInOutVisits": 45,
      "highTemperatureFlags": 0,
      "noIdProofEntries": 35,
      "groupVisits": 28,
      "carryingItemsCount": 120,
      "alerts": [
        {
          "alertType": "LateNightActivity",
          "severity": "Low",
          "message": "5 late night/early morning visits detected",
          "affectedCount": 5,
          "suggestedAction": "Review late-night visitor patterns"
        }
      ],
      "recommendations": [
        {
          "category": "Verification",
          "priority": "Medium",
          "title": "ID Verification Compliance",
          "description": "35 visitors entered without ID proof",
          "actionRequired": "Enforce mandatory ID verification",
          "impact": "Enhanced security and accountability"
        }
      ]
    },
    "recentVisitors": [
      {
        "visitorId": "guid",
        "passNumber": "VP-001234",
        "name": "John Smith",
        "mobile": "9876543210",
        "purpose": "Guest",
        "companyName": null,
        "unitNumber": "A-301",
        "buildingName": "Tower A",
        "entryTime": "2024-12-18T10:30:00Z",
        "exitTime": "2024-12-18T12:00:00Z",
        "status": "CheckedOut",
        "hasVehicle": true,
        "vehicleType": "Car",
        "vehicleNumber": "MH-01-AB-1234",
        "numberOfVisitors": 2,
        "isPreApproved": true,
        "isFrequentVisitor": false,
        "entryGate": "Main Gate",
        "exitGate": "Main Gate",
        "durationMinutes": 90,
        "checkedInByName": "Security Guard 1"
      }
    ],
    "totalCount": 450,
    "pageNumber": 1,
    "pageSize": 20,
    "totalPages": 23,
    "generatedAt": "2024-12-18T18:00:00Z"
  }
}
```

---

### 2. Get Visitor Summary

Retrieves a high-level summary of visitor metrics.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/summary`

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| startDate | DateTime | No | Start date (default: last 30 days) |
| endDate | DateTime | No | End date (default: today) |

**Response:**
```json
{
  "success": true,
  "data": {
    "totalVisitors": 450,
    "totalVisits": 450,
    "uniqueVisitors": 320,
    "totalPersonCount": 580,
    "currentlyInside": 12,
    "checkedOutCount": 430,
    "deniedCount": 8,
    "visitorsWithVehicles": 185,
    "preApprovedVisits": 120,
    "frequentVisitors": 45,
    "averageVisitDurationMinutes": 45.5,
    "averageVisitorsPerDay": 15.0,
    "peakDay": "Saturday, Dec 14",
    "peakHour": "10:00 - 11:00",
    "mostCommonPurpose": "Guest"
  }
}
```

---

### 3. Get Peak Time Analysis

Retrieves peak hours and days for security staffing planning.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/peak-times`

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| startDate | DateTime | No | Start date |
| endDate | DateTime | No | End date |

**Response:**
```json
{
  "success": true,
  "data": {
    "peakHours": [
      {
        "period": "10",
        "displayName": "10:00 - 11:00",
        "visitorCount": 65,
        "percentageOfTotal": 14.4,
        "trafficLevel": "High"
      }
    ],
    "peakDays": [
      {
        "period": "6",
        "displayName": "Saturday",
        "visitorCount": 85,
        "percentageOfTotal": 18.9,
        "trafficLevel": "High"
      }
    ],
    "lowTrafficHours": [
      {
        "period": "3",
        "displayName": "03:00 - 04:00",
        "visitorCount": 0,
        "percentageOfTotal": 0,
        "trafficLevel": "Low"
      }
    ],
    "busiestDayOfWeek": "Saturday",
    "quietestDayOfWeek": "Monday",
    "busiestTimeSlot": "10:00 - 11:00",
    "quietestTimeSlot": "02:00 - 03:00",
    "morningRushCount": 95,
    "eveningRushCount": 78,
    "weekdayAverage": 12.5,
    "weekendAverage": 22.3,
    "recommendations": [...]
  }
}
```

---

### 4. Get Vehicle Traffic Analysis

Retrieves vehicle-related visitor statistics.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/vehicles`

**Response:**
```json
{
  "success": true,
  "data": {
    "totalVehicleVisits": 185,
    "vehiclePercentage": 41.1,
    "byVehicleType": [
      {
        "vehicleType": "Car",
        "count": 95,
        "percentage": 51.4,
        "uniqueVehicles": 80,
        "peakTime": "11:00"
      }
    ],
    "parkingSlotsUsed": 145,
    "peakVehicleHour": "11:00 - 12:00",
    "peakVehicleHourCount": 25,
    "hourlyVehicleTraffic": [...],
    "mostCommonVehicleType": "Car",
    "repeatVehicles": 35
  }
}
```

---

### 5. Get Unit-Wise Visitor Statistics

Retrieves visitor statistics per unit (flat).

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/by-unit`

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| topCount | int | No | Number of top units to return (default: 20) |
| startDate | DateTime | No | Start date |
| endDate | DateTime | No | End date |

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "unitId": "guid",
      "unitNumber": "A-301",
      "buildingName": "Tower A",
      "wingName": "North",
      "floorNumber": "3",
      "ownerName": "John Doe",
      "totalVisits": 25,
      "uniqueVisitors": 20,
      "frequentVisitors": 5,
      "mostCommonPurpose": "Guest",
      "averageVisitsPerDay": 0.83,
      "rank": 1
    }
  ]
}
```

---

### 6. Get Visitor Trends

Retrieves monthly visitor trends over time.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/trends`

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| months | int | No | Number of months (default: 12) |

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "period": "2024-01",
      "periodLabel": "Jan 2024",
      "totalVisitors": 420,
      "totalPersonCount": 550,
      "uniqueVisitors": 300,
      "withVehicles": 170,
      "denied": 5,
      "averageDurationMinutes": 48.5,
      "peakHour": "10:00",
      "changeFromPrevious": 5.2,
      "trend": "Increasing"
    }
  ]
}
```

---

### 7. Get Visitor Heatmap Data

Retrieves heatmap data (day/hour matrix) for visualization.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/heatmap`

**Response:**
```json
{
  "success": true,
  "data": {
    "data": [
      {
        "dayOfWeek": 0,
        "dayName": "Sunday",
        "hour": 10,
        "timeSlot": "10:00",
        "visitorCount": 15,
        "intensity": "High"
      }
    ],
    "maxValue": 25,
    "minValue": 0,
    "averageValue": 6.5
  }
}
```

---

### 8. Get Frequent Visitor Analysis

Retrieves statistics on frequent/repeat visitors.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/frequent-visitors`

**Response:**
```json
{
  "success": true,
  "data": {
    "totalFrequentVisitors": 45,
    "newFrequentVisitors": 8,
    "topFrequentVisitors": [
      {
        "name": "John Delivery",
        "mobile": "9876543210",
        "companyName": "Amazon",
        "visitCount": 25,
        "unitsVisited": ["A-301", "B-402", "C-501"],
        "primaryPurpose": "Delivery",
        "firstVisit": "2024-01-15T10:00:00Z",
        "lastVisit": "2024-12-18T14:00:00Z",
        "averageVisitDurationMinutes": 5.5
      }
    ],
    "frequentVisitorPercentage": 10.0,
    "averageVisitsPerFrequent": 12.5
  }
}
```

---

### 9. Get Security Insights

Retrieves security-related metrics and recommendations.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/security-insights`

**Response:**
```json
{
  "success": true,
  "data": {
    "totalDeniedEntries": 8,
    "denialReasons": [
      {
        "reason": "Resident not available",
        "count": 4,
        "percentage": 50.0
      }
    ],
    "blacklistedAttempts": 2,
    "unverifiedOtpEntries": 15,
    "lateNightVisits": 5,
    "earlyMorningVisits": 8,
    "longDurationVisits": 12,
    "quickInOutVisits": 45,
    "highTemperatureFlags": 0,
    "noIdProofEntries": 35,
    "groupVisits": 28,
    "carryingItemsCount": 120,
    "alerts": [...],
    "recommendations": [...]
  }
}
```

---

### 10. Get Daily Traffic

Retrieves daily traffic breakdown.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/daily-traffic`

---

### 11. Get Hourly Traffic

Retrieves hourly traffic pattern.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/hourly-traffic`

---

### 12. Get Purpose Breakdown

Retrieves visit statistics by purpose.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/by-purpose`

---

### 13. Get Gate Traffic

Retrieves traffic statistics per gate.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/by-gate`

---

### 14. Get Top Companies

Retrieves most frequent visiting companies/organizations.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/top-companies`

---

### 15. Export Visitor Analysis Report

Exports report to various formats.

**Endpoint:** `POST /api/societies/{societyId}/reports/visitor-analysis/export`

**Request Body:**
```json
{
  "format": "XLSX",
  "startDate": "2024-12-01",
  "endDate": "2024-12-31",
  "includeCharts": true,
  "includeDetailedLog": true,
  "includePeakTimeAnalysis": true,
  "includeVehicleAnalysis": true,
  "sections": ["Summary", "Traffic", "PeakTimes", "Vehicles", "Units"]
}
```

**Supported Formats:**
- `CSV` - Comma-separated values
- `XLSX` - Excel spreadsheet
- `PDF` - Formatted PDF report

**Response:**
```json
{
  "success": true,
  "data": {
    "exportId": "guid",
    "fileName": "VisitorAnalysis_2024-12-18.xlsx",
    "format": "XLSX",
    "fileUrl": "https://storage.blob.core.windows.net/visitor-reports/...",
    "fileSizeBytes": 125678,
    "generatedAt": "2024-12-18T18:00:00Z",
    "expiresAt": "2024-12-25T18:00:00Z",
    "totalVisitors": 450,
    "reportPeriod": "2024-12-01 to 2024-12-31"
  }
}
```

---

### 16. Download Report

Downloads report file directly.

**Endpoint:** `GET /api/societies/{societyId}/reports/visitor-analysis/download`

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| format | string | Yes | Export format (CSV, XLSX, PDF) |
| startDate | DateTime | No | Start date |
| endDate | DateTime | No | End date |

**Response:** Binary file download

---

## Security Planning Use Cases

### 1. Staffing Optimization
Use peak time analysis to:
- Identify busiest hours for optimal security deployment
- Plan shift schedules around morning/evening rush
- Allocate extra resources on weekends vs weekdays

### 2. Gate Management
Use gate traffic data to:
- Balance traffic across multiple gates
- Identify underutilized gates for redirection
- Plan vehicle vs pedestrian entry management

### 3. Risk Assessment
Use security insights for:
- Monitoring denied entry patterns
- Tracking blacklisted visitor attempts
- Identifying late-night activity anomalies
- Ensuring ID verification compliance

### 4. Parking Planning
Use vehicle analysis to:
- Estimate parking space requirements
- Plan peak vehicle hours management
- Track repeat visitor vehicles

---

## Error Responses

| Status Code | Error | Description |
|-------------|-------|-------------|
| 400 | Bad Request | Invalid query parameters |
| 401 | Unauthorized | Missing or invalid authentication |
| 403 | Forbidden | Insufficient permissions |
| 404 | Not Found | Society not found |
| 500 | Internal Server Error | Server error |

---

## Change Log

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | 2024-12-18 | Initial release with comprehensive visitor analysis |
