# Income vs Expense Report API (P&L View)

## Overview

Comprehensive financial reporting system providing Profit & Loss (P&L) view with aggregated financials by period, cash flow analysis, period comparison, and export capabilities.

## Base URL

```
/api/societies/{societyId}/financial-reports
```

## Endpoints

### 1. Get Income vs Expense Report

Get complete P&L report with all metrics and breakdowns.

**Endpoint:** `GET /income-expense`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date for report period |
| toDate | DateTime | Yes | End date for report period |
| groupBy | string | No | Period grouping: Daily, Weekly, Monthly, Quarterly, Yearly (default: Monthly) |
| buildingId | Guid | No | Filter income by building |
| expenseCategoryId | Guid | No | Filter expenses by category |
| vendorId | Guid | No | Filter expenses by vendor |
| includeIncomeBreakdown | bool | No | Include income breakdown (default: true) |
| includeExpenseBreakdown | bool | No | Include expense breakdown (default: true) |
| includeCashFlow | bool | No | Include cash flow analysis (default: true) |
| includeComparison | bool | No | Include period comparison (default: true) |
| includeBuildingBreakdown | bool | No | Include building-wise breakdown (default: false) |

**Response:**

```json
{
  "success": true,
  "message": "Income vs Expense report generated successfully",
  "report": {
    "societyId": "guid",
    "societyName": "Green Valley Society",
    "fromDate": "2024-01-01",
    "toDate": "2024-03-31",
    "reportPeriod": "Jan 01, 2024 - Mar 31, 2024",
    "groupBy": "Monthly",
    "generatedAt": "2024-03-31T12:00:00Z",
    "summary": {
      "totalIncome": 2500000.00,
      "maintenanceIncome": 2200000.00,
      "penaltyIncome": 150000.00,
      "lateFeeIncome": 50000.00,
      "otherIncome": 100000.00,
      "totalExpenses": 1800000.00,
      "approvedExpenses": 1700000.00,
      "pendingExpenses": 100000.00,
      "paidExpenses": 1600000.00,
      "netIncome": 900000.00,
      "operatingMargin": 36.00,
      "totalPaymentsReceived": 450,
      "totalExpenseTransactions": 85,
      "averageIncomePerDay": 27778.00,
      "averageExpensePerDay": 17778.00,
      "totalBilled": 2600000.00,
      "totalCollected": 2500000.00,
      "collectionEfficiency": 96.15
    },
    "incomeBreakdown": {
      "byType": [
        { "type": "Maintenance", "amount": 2200000.00, "transactionCount": 400, "percentage": 88.00 },
        { "type": "Penalty", "amount": 150000.00, "transactionCount": 30, "percentage": 6.00 },
        { "type": "Other", "amount": 150000.00, "transactionCount": 20, "percentage": 6.00 }
      ],
      "byPaymentMethod": [
        { "paymentMethod": "UPI", "amount": 1500000.00, "transactionCount": 280, "percentage": 60.00 },
        { "paymentMethod": "NetBanking", "amount": 700000.00, "transactionCount": 120, "percentage": 28.00 },
        { "paymentMethod": "Card", "amount": 300000.00, "transactionCount": 50, "percentage": 12.00 }
      ],
      "monthlyTrend": [
        { "period": "Jan 2024", "date": "2024-01-01", "amount": 800000.00, "growthRate": null },
        { "period": "Feb 2024", "date": "2024-02-01", "amount": 850000.00, "growthRate": 6.25 },
        { "period": "Mar 2024", "date": "2024-03-01", "amount": 850000.00, "growthRate": 0.00 }
      ]
    },
    "expenseBreakdown": {
      "byCategory": [
        { "categoryId": "guid", "categoryName": "Housekeeping", "categoryType": "Maintenance", "amount": 500000.00, "transactionCount": 30, "percentage": 27.78 },
        { "categoryId": "guid", "categoryName": "Security", "categoryType": "Administrative", "amount": 400000.00, "transactionCount": 12, "percentage": 22.22 },
        { "categoryId": "guid", "categoryName": "Electricity", "categoryType": "Utility", "amount": 300000.00, "transactionCount": 3, "percentage": 16.67 }
      ],
      "byVendor": [
        { "vendorId": "guid", "vendorName": "ABC Services", "amount": 300000.00, "transactionCount": 15, "percentage": 16.67 },
        { "vendorId": "guid", "vendorName": "XYZ Security", "amount": 250000.00, "transactionCount": 3, "percentage": 13.89 }
      ],
      "byStatus": [
        { "status": "Paid", "amount": 1600000.00, "count": 75, "percentage": 88.89 },
        { "status": "Approved", "amount": 100000.00, "count": 5, "percentage": 5.56 },
        { "status": "Pending", "amount": 100000.00, "count": 5, "percentage": 5.56 }
      ],
      "monthlyTrend": [
        { "period": "Jan 2024", "date": "2024-01-01", "amount": 550000.00, "growthRate": null },
        { "period": "Feb 2024", "date": "2024-02-01", "amount": 600000.00, "growthRate": 9.09 },
        { "period": "Mar 2024", "date": "2024-03-01", "amount": 650000.00, "growthRate": 8.33 }
      ]
    },
    "periodData": [
      {
        "period": "Jan 2024",
        "startDate": "2024-01-01",
        "endDate": "2024-01-31",
        "totalIncome": 800000.00,
        "maintenanceIncome": 700000.00,
        "penaltyIncome": 50000.00,
        "lateFeeIncome": 20000.00,
        "otherIncome": 30000.00,
        "incomeTransactions": 150,
        "totalExpenses": 550000.00,
        "expenseTransactions": 25,
        "netIncome": 250000.00,
        "operatingMargin": 31.25,
        "incomeGrowth": null,
        "expenseGrowth": null,
        "netIncomeGrowth": null
      }
    ],
    "cashFlow": {
      "openingBalance": 0,
      "totalCashInflow": 2500000.00,
      "totalCashOutflow": 1600000.00,
      "netCashFlow": 900000.00,
      "closingBalance": 900000.00,
      "inflows": [
        { "category": "Maintenance", "amount": 2200000.00, "percentage": 88.00 },
        { "category": "Penalty", "amount": 150000.00, "percentage": 6.00 }
      ],
      "outflows": [
        { "category": "Housekeeping", "amount": 450000.00, "percentage": 28.13 },
        { "category": "Security", "amount": 380000.00, "percentage": 23.75 }
      ],
      "periodWise": [
        { "period": "Jan 2024", "date": "2024-01-01", "inflow": 800000.00, "outflow": 500000.00, "netFlow": 300000.00, "runningBalance": 300000.00 },
        { "period": "Feb 2024", "date": "2024-02-01", "inflow": 850000.00, "outflow": 550000.00, "netFlow": 300000.00, "runningBalance": 600000.00 },
        { "period": "Mar 2024", "date": "2024-03-01", "inflow": 850000.00, "outflow": 550000.00, "netFlow": 300000.00, "runningBalance": 900000.00 }
      ]
    },
    "comparison": {
      "currentPeriod": "Jan 01 - Mar 31, 2024",
      "previousPeriod": "Oct 01 - Dec 31, 2023",
      "currentIncome": 2500000.00,
      "currentExpenses": 1600000.00,
      "currentNetIncome": 900000.00,
      "previousIncome": 2300000.00,
      "previousExpenses": 1500000.00,
      "previousNetIncome": 800000.00,
      "incomeChange": 200000.00,
      "incomeChangePercent": 8.70,
      "expenseChange": 100000.00,
      "expenseChangePercent": 6.67,
      "netIncomeChange": 100000.00,
      "netIncomeChangePercent": 12.50,
      "incomeTrend": "Up",
      "expenseTrend": "Up",
      "netIncomeTrend": "Up"
    },
    "ratios": {
      "operatingMargin": 36.00,
      "expenseToIncomeRatio": 64.00,
      "collectionEfficiency": 96.15,
      "averageRevenuePerUnit": 25000.00,
      "averageExpensePerUnit": 16000.00,
      "maintenanceToTotalIncomeRatio": 88.00,
      "lateFeeToMaintenanceRatio": 2.27
    },
    "alerts": [
      {
        "alertType": "Info",
        "title": "Expense Increase",
        "description": "Expenses have increased by 6.67% compared to previous period",
        "metric": "Expense Change",
        "value": 6.67
      }
    ]
  }
}
```

### 2. Get P&L Summary

Get summary only without detailed breakdowns.

**Endpoint:** `GET /income-expense/summary`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |

### 3. Get Income Breakdown

**Endpoint:** `GET /income-breakdown`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| buildingId | Guid | No | Filter by building |

### 4. Get Expense Breakdown

**Endpoint:** `GET /expense-breakdown`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| categoryId | Guid | No | Filter by expense category |
| vendorId | Guid | No | Filter by vendor |

### 5. Get Cash Flow Analysis

**Endpoint:** `GET /cash-flow`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| groupBy | string | No | Daily, Weekly, Monthly (default: Monthly) |

### 6. Get Period-wise Data

**Endpoint:** `GET /period-data`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| groupBy | string | No | Daily, Weekly, Monthly, Quarterly, Yearly |

### 7. Get Period Comparison

**Endpoint:** `GET /comparison`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date of current period |
| toDate | DateTime | Yes | End date of current period |

### 8. Get Income Details

Detailed income transactions with pagination.

**Endpoint:** `GET /income-details`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| incomeType | string | No | Filter: Maintenance, Penalty, Other |
| paymentMethod | string | No | Filter: UPI, NetBanking, Card |
| buildingId | Guid | No | Filter by building |
| page | int | No | Page number (default: 1) |
| pageSize | int | No | Page size (default: 50) |
| sortBy | string | No | Date, Amount |
| sortDirection | string | No | asc, desc |

### 9. Get Expense Details

Detailed expense transactions with pagination.

**Endpoint:** `GET /expense-details`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| categoryId | Guid | No | Filter by category |
| vendorId | Guid | No | Filter by vendor |
| status | string | No | Filter: Pending, Approved, Rejected, Paid |
| page | int | No | Page number |
| pageSize | int | No | Page size |
| sortBy | string | No | Date, Amount |
| sortDirection | string | No | asc, desc |

### 10. Get Financial Ratios

**Endpoint:** `GET /ratios`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |

### 11. Get Financial Alerts

**Endpoint:** `GET /alerts`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | No | Start date (default: 1 month ago) |
| toDate | DateTime | No | End date (default: today) |

### 12. Export Report

**Endpoint:** `POST /export`

**Request Body:**

```json
{
  "fromDate": "2024-01-01",
  "toDate": "2024-03-31",
  "groupBy": "Monthly",
  "format": "xlsx",
  "includeSummary": true,
  "includeCharts": true,
  "includeIncomeDetails": true,
  "includeExpenseDetails": true,
  "includeCashFlow": true
}
```

**Response:**

```json
{
  "success": true,
  "message": "Report exported successfully",
  "fileName": "income_expense_report_20240331_120000.xlsx",
  "fileUrl": "https://storage.blob.core.windows.net/financial-reports/...",
  "contentType": "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
  "fileSizeBytes": 345678,
  "generatedAt": "2024-03-31T12:00:00Z",
  "expiresAt": "2024-04-07T12:00:00Z"
}
```

### 13. Download Report

**Endpoint:** `GET /download`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |
| format | string | No | xlsx, pdf, csv (default: xlsx) |
| groupBy | string | No | Period grouping |
| includeSummary | bool | No | Include summary section |
| includeIncomeDetails | bool | No | Include income breakdown |
| includeExpenseDetails | bool | No | Include expense breakdown |
| includeCashFlow | bool | No | Include cash flow |

### 14. Get Yearly Trends

**Endpoint:** `GET /yearly-trends`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| year | int | No | Target year (default: current year) |

### 15. Get Quarterly Report

**Endpoint:** `GET /quarterly`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| year | int | No | Target year (default: current year) |

## Financial Metrics

### Key Ratios

| Ratio | Description | Healthy Range |
|-------|-------------|---------------|
| Operating Margin | (Income - Expenses) / Income × 100 | > 20% |
| Expense to Income Ratio | Expenses / Income × 100 | < 80% |
| Collection Efficiency | Collected / Billed × 100 | > 90% |
| Maintenance to Income Ratio | Maintenance Income / Total Income | > 80% |

### Alert Types

| Alert Type | Severity | Trigger |
|------------|----------|---------|
| Low Operating Margin | Critical/Warning | Margin < 10% / 20% |
| High Expense Ratio | Warning | Expense/Income > 80% |
| Negative Net Income | Critical | Net Income < 0 |
| Income Decline | Warning | Income change < -10% |
| Expense Increase | Info | Expense change > 20% |

## Export Formats

| Format | Content Type | Description |
|--------|--------------|-------------|
| xlsx | application/vnd.openxmlformats-officedocument.spreadsheetml.sheet | Excel spreadsheet |
| pdf | application/pdf | PDF document |
| csv | text/csv | CSV for data import |

## Use Cases

### Monthly P&L Review
- Generate monthly income vs expense report
- Review operating margin and collection efficiency
- Identify expense categories with highest spend

### Quarterly Financial Review
- Use quarterly grouping for board meetings
- Compare with previous quarter
- Track trends in income and expenses

### Annual Financial Planning
- Get yearly trends for budget planning
- Analyze seasonal variations
- Project future income and expenses

### Cash Flow Management
- Monitor cash inflows and outflows
- Track running balance
- Identify periods of tight cash flow

## Authorization

All endpoints require `SocietyAdmin` policy.

## Error Handling

| Status Code | Description |
|-------------|-------------|
| 200 | Success |
| 400 | Invalid request parameters |
| 404 | Society not found |
| 500 | Internal server error |
