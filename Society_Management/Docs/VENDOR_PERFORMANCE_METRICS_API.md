# Vendor Performance Metrics API

## Overview

Comprehensive vendor performance evaluation system that computes completion time, ratings, complaints handled, and provides performance scoring, trend analysis, vendor comparisons, leaderboards, and alerts.

## Base URL

```
/api/societies/{societyId}/vendors
```

## Endpoints

### 1. Get Vendor Performance Metrics

Get comprehensive performance metrics for a specific vendor.

**Endpoint:** `GET /{vendorId}/performance`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date for metrics calculation |
| toDate | DateTime | No | End date for metrics calculation |
| period | string | No | Predefined period: Last7Days, Last30Days, LastQuarter, LastYear, ThisMonth, ThisQuarter, ThisYear |
| includeComparison | bool | No | Include comparison with previous period (default: true) |
| includeTrends | bool | No | Include trend data (default: true) |
| includeBreakdown | bool | No | Include score breakdown (default: true) |

**Response:** `VendorPerformanceMetricsDto`

```json
{
  "vendorId": "guid",
  "vendorName": "ABC Plumbing Services",
  "vendorCode": "VND2401001",
  "category": "Plumbing",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "generatedAt": "2024-01-31T12:00:00Z",
  "overallScore": 85.5,
  "performanceGrade": "A-",
  "performanceRating": "Excellent",
  "workOrderMetrics": {
    "totalWorkOrders": 45,
    "completedOnTime": 38,
    "completedLate": 5,
    "pendingWorkOrders": 2,
    "cancelledWorkOrders": 0,
    "rejectedWorkOrders": 0,
    "reworkRequired": 1,
    "completionRate": 95.6,
    "onTimeCompletionRate": 88.4,
    "reworkRate": 2.3,
    "cancellationRate": 0,
    "firstTimeFixCount": 42,
    "firstTimeFixRate": 97.7,
    "byPriority": {
      "High": 15,
      "Medium": 20,
      "Low": 10
    },
    "byWorkType": {
      "Repair": 25,
      "Maintenance": 15,
      "Installation": 5
    },
    "byStatus": {
      "Completed": 38,
      "Verified": 5,
      "InProgress": 2
    }
  },
  "ratingMetrics": {
    "averageOverallRating": 4.6,
    "averageQualityRating": 4.7,
    "averageTimelinessRating": 4.4,
    "averageCommunicationRating": 4.5,
    "averageProfessionalismRating": 4.6,
    "averageValueRating": 4.3,
    "totalRatings": 32,
    "fiveStarCount": 20,
    "fourStarCount": 10,
    "threeStarCount": 2,
    "twoStarCount": 0,
    "oneStarCount": 0,
    "fiveStarPercentage": 62.5,
    "negativeRatingPercentage": 0,
    "wouldRecommendCount": 30,
    "recommendationRate": 93.8,
    "ratingTrend": 0.2,
    "trendDirection": "Improving",
    "monthlyDistribution": [
      {
        "year": 2024,
        "month": 1,
        "monthName": "Jan 2024",
        "averageRating": 4.6,
        "ratingCount": 32
      }
    ]
  },
  "timeMetrics": {
    "averageResponseTimeHours": 2.5,
    "minResponseTimeHours": 0.5,
    "maxResponseTimeHours": 8.0,
    "medianResponseTimeHours": 2.0,
    "averageCompletionTimeHours": 6.5,
    "minCompletionTimeHours": 1.0,
    "maxCompletionTimeHours": 24.0,
    "medianCompletionTimeHours": 5.0,
    "averageTurnaroundTimeHours": 9.0,
    "totalSlaTrackedOrders": 40,
    "slaMetCount": 36,
    "slaBreachedCount": 4,
    "slaComplianceRate": 90.0,
    "avgCompletionTimeByPriority": {
      "High": 4.0,
      "Medium": 6.0,
      "Low": 12.0
    },
    "avgResponseTimeByPriority": {
      "High": 1.0,
      "Medium": 2.5,
      "Low": 4.0
    }
  },
  "complaintMetrics": {
    "totalComplaintsHandled": 30,
    "complaintsResolved": 28,
    "complaintsPending": 2,
    "complaintsEscalated": 1,
    "complaintsReopened": 0,
    "resolutionRate": 93.3,
    "escalationRate": 3.3,
    "reopenRate": 0,
    "averageResolutionTimeHours": 8.5,
    "firstContactResolutionRate": 85.0
  },
  "financialMetrics": {
    "totalContractValue": 120000,
    "totalWorkOrderValue": 85000,
    "totalEarnings": 82500,
    "totalEstimatedCost": 80000,
    "totalActualCost": 82500,
    "costVariance": 2500,
    "costVariancePercentage": 3.1,
    "totalMaterialCost": 25000,
    "totalLaborCost": 45000,
    "averageWorkOrderValue": 1916.67,
    "costOverrunCount": 3,
    "costUnderrunCount": 5,
    "costAccuracyRate": 88.9
  },
  "contractMetrics": {
    "totalContracts": 3,
    "activeContracts": 2,
    "completedContracts": 1,
    "terminatedContracts": 0,
    "renewedContracts": 1,
    "contractRenewalRate": 33.3,
    "contractTerminationRate": 0,
    "averageContractDurationMonths": 12,
    "contractComplianceRate": 100,
    "contractsExpiringSoon": 1,
    "documentsExpiringSoon": 0
  },
  "scoreBreakdown": {
    "workOrderScore": 92.0,
    "ratingScore": 88.5,
    "timelinessScore": 78.0,
    "complaintScore": 93.3,
    "financialScore": 88.9,
    "contractScore": 66.7,
    "workOrderWeight": 25,
    "ratingWeight": 25,
    "timelinessWeight": 20,
    "complaintWeight": 15,
    "financialWeight": 10,
    "contractWeight": 5,
    "workOrderContribution": 23.0,
    "ratingContribution": 22.1,
    "timelinessContribution": 15.6,
    "complaintContribution": 14.0,
    "financialContribution": 8.9,
    "contractContribution": 3.3
  }
}
```

### 2. Get Performance Report

Get detailed performance report with comparison and trends.

**Endpoint:** `GET /{vendorId}/performance/report`

**Query Parameters:** Same as Get Performance Metrics

**Response:** `VendorPerformanceReportDto`

```json
{
  "vendorId": "guid",
  "vendorName": "ABC Plumbing Services",
  "vendorCode": "VND2401001",
  "category": "Plumbing",
  "reportDate": "2024-01-31T12:00:00Z",
  "reportPeriod": "Last 30 Days",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "currentPeriod": { /* VendorPerformanceMetricsDto */ },
  "previousPeriod": { /* VendorPerformanceMetricsDto for previous 30 days */ },
  "performanceTrends": [
    {
      "date": "2024-01-07",
      "period": "Week of Jan 01",
      "overallScore": 82.0,
      "workOrderCompletionRate": 90.0,
      "averageRating": 4.5,
      "avgCompletionTimeHours": 7.0,
      "workOrderCount": 10,
      "complaintsHandled": 8
    }
  ],
  "periodComparison": {
    "overallScoreChange": 5.5,
    "completionRateChange": 3.2,
    "ratingChange": 0.2,
    "responseTimeChange": -1.5,
    "completionTimeChange": -2.0,
    "workOrderCountChange": 8,
    "earningsChange": 15000,
    "overallTrend": "Improving",
    "improvementAreas": ["Response Time", "Completion Speed"],
    "declineAreas": []
  },
  "strengths": [
    "High work order completion rate (95.6%)",
    "Outstanding customer ratings (4.6/5)",
    "Quick response time (2.5 hours avg)"
  ],
  "areasForImprovement": [
    "Contract renewal rate could be improved"
  ],
  "alerts": [
    "📋 1 contract(s) expiring within 30 days"
  ],
  "recommendations": [
    "Schedule contract renewal discussions for expiring contracts"
  ]
}
```

### 3. Get Performance Trends

Get historical performance trends over time.

**Endpoint:** `GET /{vendorId}/performance/trends`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date (default: 90 days ago) |
| toDate | DateTime | No | End date (default: today) |
| granularity | string | No | Daily, Weekly, Monthly (default: Weekly) |

**Response:** `PerformanceTrendsDto`

```json
{
  "vendorId": "guid",
  "vendorName": "ABC Plumbing Services",
  "fromDate": "2024-01-01",
  "toDate": "2024-03-31",
  "trendGranularity": "Weekly",
  "dataPoints": [
    {
      "date": "2024-01-01",
      "period": "Week of Jan 01",
      "overallScore": 80.0,
      "workOrderCompletionRate": 85.0,
      "averageRating": 4.3,
      "avgCompletionTimeHours": 8.0,
      "workOrderCount": 10,
      "complaintsHandled": 6
    }
  ],
  "overallScoreTrend": {
    "metricName": "Overall Score",
    "startValue": 80.0,
    "endValue": 88.0,
    "changeAmount": 8.0,
    "changePercentage": 10.0,
    "direction": "Up",
    "significance": "Moderate",
    "averageValue": 84.0,
    "maxValue": 90.0,
    "minValue": 78.0
  },
  "completionRateTrend": { /* TrendAnalysisDto */ },
  "ratingTrend": { /* TrendAnalysisDto */ },
  "responseTimeTrend": { /* TrendAnalysisDto */ },
  "predictedNextPeriodScore": 90.5,
  "performanceOutlook": "Improving"
}
```

### 4. Compare Vendors

Compare performance across multiple vendors.

**Endpoint:** `GET /performance/compare`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| vendorIds | List<Guid> | No | Specific vendors to compare (all if not specified) |
| category | string | No | Filter by vendor category |
| fromDate | DateTime | No | Start date |
| toDate | DateTime | No | End date |

**Response:** `VendorComparisonDto`

```json
{
  "societyId": "guid",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "category": "Plumbing",
  "generatedAt": "2024-01-31T12:00:00Z",
  "totalVendorsCompared": 5,
  "vendors": [
    {
      "vendorId": "guid",
      "vendorName": "ABC Plumbing",
      "vendorCode": "VND2401001",
      "category": "Plumbing",
      "overallScore": 88.5,
      "grade": "A-",
      "rank": 1,
      "rankChange": 0,
      "totalWorkOrders": 45,
      "completedWorkOrders": 43,
      "completionRate": 95.6,
      "onTimeRate": 88.4,
      "averageRating": 4.6,
      "totalRatings": 32,
      "avgResponseTimeHours": 2.5,
      "avgCompletionTimeHours": 6.5,
      "complaintsHandled": 30,
      "complaintResolutionRate": 93.3,
      "totalEarnings": 82500,
      "badges": ["🏆 Top Performer", "⭐ Highly Rated", "⚡ Quick Response"]
    }
  ],
  "summary": {
    "averageScore": 75.2,
    "highestScore": 88.5,
    "lowestScore": 62.0,
    "medianScore": 76.0,
    "topPerformers": 2,
    "averagePerformers": 2,
    "belowAveragePerformers": 1,
    "topScoringVendorId": "guid",
    "topScoringVendorName": "ABC Plumbing",
    "mostImprovedVendorId": "guid",
    "mostImprovedVendorName": "XYZ Services"
  },
  "rankings": [
    {
      "category": "Overall",
      "vendorId": "guid",
      "vendorName": "ABC Plumbing",
      "rank": 1,
      "score": 88.5,
      "metric": "Overall Score"
    },
    {
      "category": "Quality",
      "vendorId": "guid",
      "vendorName": "DEF Electric",
      "rank": 1,
      "score": 4.8,
      "metric": "Average Rating"
    }
  ]
}
```

### 5. Get Leaderboard

Get vendor performance leaderboard.

**Endpoint:** `GET /performance/leaderboard`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date (default: 30 days ago) |
| toDate | DateTime | No | End date (default: today) |
| topN | int | No | Number of top vendors to show (default: 10) |

**Response:** `VendorLeaderboardDto`

```json
{
  "societyId": "guid",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "period": "Jan 01 - Jan 31, 2024",
  "generatedAt": "2024-01-31T12:00:00Z",
  "overallLeaderboard": [
    {
      "rank": 1,
      "previousRank": 1,
      "rankChange": 0,
      "rankChangeIcon": "→",
      "vendorId": "guid",
      "vendorName": "ABC Plumbing",
      "vendorCode": "VND2401001",
      "category": "Plumbing",
      "score": 88.5,
      "grade": "A-",
      "workOrdersCompleted": 43,
      "averageRating": 4.6,
      "avgCompletionHours": 6.5,
      "badges": ["🏆 Top Performer"]
    }
  ],
  "qualityLeaderboard": [ /* Top vendors by rating */ ],
  "speedLeaderboard": [ /* Fastest vendors */ ],
  "ratingLeaderboard": [ /* Highest rated */ ],
  "volumeLeaderboard": [ /* Most work orders completed */ ],
  "byCategory": {
    "Plumbing": [ /* Leaderboard entries */ ],
    "Electrical": [ /* Leaderboard entries */ ]
  }
}
```

### 6. Get Performance Alerts

Get performance alerts and warnings for all vendors.

**Endpoint:** `GET /performance/alerts`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| severity | string | No | Filter by severity: Critical, High, Medium, Low |
| unacknowledgedOnly | bool | No | Show only unacknowledged alerts (default: false) |

**Response:** `PerformanceAlertsResponseDto`

```json
{
  "societyId": "guid",
  "alerts": [
    {
      "alertId": "guid",
      "vendorId": "guid",
      "vendorName": "XYZ Services",
      "alertType": "LowScore",
      "severity": "High",
      "title": "Low Performance Warning",
      "description": "Overall performance score (55) is below target",
      "metricName": "Overall Score",
      "currentValue": 55.0,
      "thresholdValue": 60.0,
      "detectedAt": "2024-01-31T10:00:00Z",
      "isAcknowledged": false,
      "actionTaken": null
    },
    {
      "alertId": "guid",
      "vendorId": "guid",
      "vendorName": "ABC Plumbing",
      "alertType": "SlowResponse",
      "severity": "Medium",
      "title": "Slow Response Time",
      "description": "Average response time (52 hours) exceeds SLA",
      "metricName": "Response Time",
      "currentValue": 52.0,
      "thresholdValue": 48.0,
      "detectedAt": "2024-01-31T09:00:00Z",
      "isAcknowledged": false,
      "actionTaken": null
    }
  ],
  "totalAlerts": 5,
  "criticalCount": 0,
  "highCount": 2,
  "mediumCount": 2,
  "lowCount": 1,
  "unacknowledgedCount": 4
}
```

### 7. Export Performance Report

Export performance data as PDF, Excel, or CSV.

**Endpoint:** `POST /performance/export`

**Request Body:**

```json
{
  "vendorId": "guid",          // Optional - specific vendor, or all if null
  "category": "Plumbing",       // Optional - filter by category
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "format": "pdf",              // Required: pdf, xlsx, csv
  "includeCharts": true,
  "includeDetailedMetrics": true,
  "includeComparison": true,
  "includeTrends": true,
  "includeRecommendations": true
}
```

**Response:** `PerformanceReportExportResponseDto`

```json
{
  "success": true,
  "message": "Report generated successfully",
  "fileName": "vendor_performance_VND2401001_20240131_120000.pdf",
  "fileUrl": "https://storage.blob.core.windows.net/vendor-reports/...",
  "contentType": "application/pdf",
  "fileSizeBytes": 245678,
  "generatedAt": "2024-01-31T12:00:00Z",
  "expiresAt": "2024-02-01T12:00:00Z"
}
```

## Performance Scoring System

### Overall Score Calculation (0-100)

The overall performance score is calculated using weighted components:

| Component | Weight | Description |
|-----------|--------|-------------|
| Work Order Score | 25% | Completion rate, on-time rate, first-time fix rate |
| Rating Score | 25% | Average rating, 5-star percentage, recommendation rate |
| Timeliness Score | 20% | Response time and completion time performance |
| Complaint Score | 15% | Complaint resolution rate |
| Financial Score | 10% | Cost estimation accuracy |
| Contract Score | 5% | Contract renewal and compliance |

### Performance Grades

| Score Range | Grade | Rating |
|-------------|-------|--------|
| 90-100 | A+ | Excellent |
| 85-89 | A | Excellent |
| 80-84 | A- | Excellent |
| 75-79 | B+ | Good |
| 70-74 | B | Good |
| 65-69 | B- | Good |
| 60-64 | C+ | Average |
| 55-59 | C | Average |
| 50-54 | C- | Average |
| 45-49 | D+ | Below Average |
| 40-44 | D | Below Average |
| 0-39 | F | Poor |

### Badges

Vendors can earn badges based on performance:

| Badge | Criteria |
|-------|----------|
| 🏆 Top Performer | Overall score >= 90 |
| ⭐ Highly Rated | Average rating >= 4.8 |
| ⚡ Quick Response | Response time <= 2 hours |
| 🎯 First-Time Fix Champion | First-time fix rate >= 95% |
| 👍 Most Recommended | Recommendation rate >= 95% |
| 📦 High Volume Handler | 50+ work orders completed |

## Alert Types

| Alert Type | Severity | Trigger |
|------------|----------|---------|
| LowScore | Critical/High | Overall score < 50/60 |
| LowRating | High | Average rating < 3.0 with 5+ ratings |
| HighCancellation | Medium | Cancellation rate > 20% |
| SlowResponse | Medium | Average response time > 48 hours |

## Best Practices

1. **Regular Monitoring**: Check performance metrics weekly or monthly
2. **Set Thresholds**: Define acceptable performance thresholds for your society
3. **Act on Alerts**: Address critical and high-severity alerts promptly
4. **Compare Fairly**: Use category filters when comparing vendors
5. **Track Trends**: Monitor long-term trends, not just snapshots
6. **Export Reports**: Generate monthly reports for committee meetings

## Error Handling

| Status Code | Description |
|-------------|-------------|
| 200 | Success |
| 400 | Invalid request (bad format, invalid parameters) |
| 404 | Vendor not found |
| 500 | Internal server error |
